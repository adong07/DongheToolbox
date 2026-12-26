using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace Donghe {
using Map=Dictionary<string,object>;

class PartRow {
    public string lun="0",name="",start="",sectors="",sizeText="",file="",block="";
    public int index;
    public long sizeBytes;
    public bool critical,boot,huge;
}

class PackModel {
    public string id="",type="",brand="",series="",name="",storage="",auth="",loader="",da1="",da2="",preloader="",desc="";
    internal string zipPath="";
}

static class DeepExtract {
    static readonly HashSet<string> CriticalNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
        "modemst1","modemst2","fsg","fsc","persist","persistbak","efs","sec_efs","nvram","nvdata","nvcfg",
        "protect1","protect2","proinfo","misc","metadata","frp","devinfo","param","cdt","ddr","board_id",
        "ocdt","oplusreserve1","oplusreserve2","oplusreserve3","reserve","modem_a","modem_b","modem",
        "bluetooth","bluetooth_a","bluetooth_b","dsp","dsp_a","dsp_b","efs_a","efs_b","qcn","seccfg"
    };
    static readonly HashSet<string> BootNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
        "boot","boot_a","boot_b","init_boot","init_boot_a","init_boot_b","vendor_boot","vendor_boot_a","vendor_boot_b",
        "recovery","recovery_a","recovery_b","dtbo","dtbo_a","dtbo_b","vbmeta","vbmeta_a","vbmeta_b",
        "vbmeta_system","vbmeta_system_a","vbmeta_system_b","vbmeta_vendor","vbmeta_vendor_a","vbmeta_vendor_b"
    };
    static readonly HashSet<string> HugeNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
        "userdata","super","cache","system","system_a","system_b","vendor","vendor_a","vendor_b",
        "product","product_a","product_b","odm","odm_a","odm_b","my_bigball","my_product","system_ext"
    };

    public static bool IsCritical(string name){
        if(String.IsNullOrEmpty(name))return false;
        if(CriticalNames.Contains(name))return true;
        return Regex.IsMatch(name,@"^(modemst|fsg|fsc|persist|nvram|nvdata|nvcfg|protect\d|proinfo|efs|oplusreserve|reserve)",RegexOptions.IgnoreCase);
    }
    public static bool IsBoot(string name){ return !String.IsNullOrEmpty(name) && BootNames.Contains(name); }
    public static bool IsHuge(string name,long bytes){ return HugeNames.Contains(name??"") || bytes>=1024L*1024*1024; }
    public static bool ValidPart(string name){ return Regex.IsMatch(name??"",@"^[A-Za-z0-9][A-Za-z0-9_.-]{0,63}\z"); }
    public static string FormatSize(long bytes){
        if(bytes<=0)return "—";
        if(bytes>=1073741824L)return (bytes/1073741824.0).ToString("0.00",CultureInfo.InvariantCulture)+" GiB";
        if(bytes>=1048576L)return (bytes/1048576.0).ToString("0.00",CultureInfo.InvariantCulture)+" MiB";
        if(bytes>=1024L)return (bytes/1024.0).ToString("0.0",CultureInfo.InvariantCulture)+" KiB";
        return bytes+" B";
    }
    static long ParseHumanSize(string text){
        var m=Regex.Match(text??"",@"^(\d+(?:\.\d+)?)\s*([KMGT]?i?B)\z",RegexOptions.IgnoreCase);
        if(!m.Success)return 0;
        double v;if(!double.TryParse(m.Groups[1].Value,NumberStyles.Float,CultureInfo.InvariantCulture,out v))return 0;
        string u=m.Groups[2].Value.ToUpperInvariant();
        if(u.StartsWith("T"))return (long)(v*1099511627776.0);
        if(u.StartsWith("G"))return (long)(v*1073741824.0);
        if(u.StartsWith("M"))return (long)(v*1048576.0);
        if(u.StartsWith("K"))return (long)(v*1024.0);
        return (long)v;
    }

    public static PartRow[] ParseRawProgramXml(string xmlPath){
        Util.Check(!String.IsNullOrEmpty(xmlPath) && File.Exists(xmlPath),"请选择有效的 rawprogram XML 文件。");
        var doc=new XmlDocument{XmlResolver=null};
        using(var sr=new StreamReader(xmlPath,Encoding.UTF8))
        using(var xr=XmlReader.Create(sr,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(xr);
        var rows=new List<PartRow>();
        int idx=0;
        var nodes=doc.SelectNodes("//program");
        if(nodes!=null){
            foreach(XmlNode n in nodes){
                if(n.Attributes==null)continue;
                Func<string,string> attr=k=>n.Attributes[k]!=null?n.Attributes[k].Value.Trim():"";
                string label=attr("label");if(label=="")label=attr("filename");if(label=="")continue;
                long secSize=4096,numSec=0;
                long.TryParse(attr("SECTOR_SIZE_IN_BYTES"),out secSize);if(secSize<=0)secSize=4096;
                long.TryParse(attr("num_partition_sectors"),out numSec);
                long bytes=numSec>0?numSec*secSize:0;
                rows.Add(new PartRow{
                    lun=attr("physical_partition_number")==""?"0":attr("physical_partition_number"),
                    index=++idx,name=label,start=attr("start_sector"),sectors=numSec>0?numSec.ToString():"",
                    sizeBytes=bytes,sizeText=FormatSize(bytes),file=attr("filename"),
                    critical=IsCritical(label),boot=IsBoot(label),huge=IsHuge(label,bytes)
                });
            }
        }
        Util.Check(rows.Count>0,"XML 文件中未找到 <program> 分区记录。");
        return rows.ToArray();
    }

    public static PartRow[] ParseEdlGpt(string raw){
        var rows=new List<PartRow>();
        string currentLun="0";
        long sectorSize=4096;
        int idx=0;
        string pendingName="";
        foreach(var rawLine in (raw??"").Split('\n')){
            string line=Regex.Replace(rawLine.Trim(),@"\x1B\[[0-9;]*[A-Za-z]","");
            if(line=="")continue;
            // Strip optional bare timestamp and/or bracketed log-level prefixes e.g. "14:55:06.298 [INFO] "
            string clean=Regex.Replace(line,@"^(?:\d{2}:\d{2}:\d{2}(?:\.\d+)?\s+)?(?:\[[^\]]*\]\s*)+","").Trim();
            var lunM=Regex.Match(clean,@"(?:LUN|Physical\s+Partition)\s*[:#]?\s*(\d+)",RegexOptions.IgnoreCase);
            if(lunM.Success && !clean.Contains("|") && !clean.StartsWith("Name:",StringComparison.OrdinalIgnoreCase)){
                currentLun=lunM.Groups[1].Value;
            }
            var ssM=Regex.Match(clean,@"sector\s*size\s*[:=]\s*(\d+)",RegexOptions.IgnoreCase);
            if(ssM.Success){long s;if(long.TryParse(ssM.Groups[1].Value,out s)&&s>=512)sectorSize=s;}
            // Exact edl-ng PrintGptCommand multi-line format:
            //   Name: boot_a
            //     Type: ...
            //     UID:  ...
            //     LBA:  12345-36920 (Size: 96.00 MiB)
            var nameOnly=Regex.Match(clean,@"^Name:\s*([A-Za-z0-9_.-]{1,64})\s*$",RegexOptions.IgnoreCase);
            if(nameOnly.Success){
                pendingName=nameOnly.Groups[1].Value;
                continue;
            }
            if(pendingName!=""){
                var lbaM=Regex.Match(clean,@"^LBA:\s*(0x[0-9a-fA-F]+|\d+)\s*-\s*(0x[0-9a-fA-F]+|\d+)(?:\s*\(\s*Size:\s*([^)]+)\))?",RegexOptions.IgnoreCase);
                if(lbaM.Success){
                    long first=0,last=0;
                    TryHexOrDec(lbaM.Groups[1].Value,out first);
                    TryHexOrDec(lbaM.Groups[2].Value,out last);
                    long sectors=last>=first?(last-first+1):0;
                    long bytes=lbaM.Groups[3].Success?ParseHumanSize(lbaM.Groups[3].Value.Trim()):0;
                    if(bytes==0 && sectors>0)bytes=sectors*sectorSize;
                    rows.Add(new PartRow{lun=currentLun,index=++idx,name=pendingName,start=first.ToString(),sectors=sectors.ToString(),
                        sizeBytes=bytes,sizeText=FormatSize(bytes),critical=IsCritical(pendingName),boot=IsBoot(pendingName),huge=IsHuge(pendingName,bytes)});
                    pendingName="";
                    continue;
                }
            }
            // Table row format: | 0 | name | start | end | sectors | size |
            var pipeM=Regex.Match(clean,@"^\|\s*(?:\d+\s*\|\s*)?([A-Za-z0-9_.-]{1,64})\s*\|\s*(0x[0-9a-fA-F]+|\d+)\s*\|\s*(?:0x[0-9a-fA-F]+|\d+)\s*\|\s*(\d+)\s*(?:\|\s*([^|]+))?");
            if(pipeM.Success){
                string name=pipeM.Groups[1].Value;
                if(Regex.IsMatch(name,@"^(name|label|partition|---)",RegexOptions.IgnoreCase))continue;
                long sectors=0;long.TryParse(pipeM.Groups[3].Value,out sectors);
                long bytes=pipeM.Groups[4].Success?ParseHumanSize(pipeM.Groups[4].Value.Trim()):0;
                if(bytes==0 && sectors>0)bytes=sectors*sectorSize;
                rows.Add(new PartRow{lun=currentLun,index=++idx,name=name,start=pipeM.Groups[2].Value,sectors=sectors.ToString(),
                    sizeBytes=bytes,sizeText=FormatSize(bytes),critical=IsCritical(name),boot=IsBoot(name),huge=IsHuge(name,bytes)});
                continue;
            }
            // Key=value / single-line format
            var kvM=Regex.Match(clean,@"(?:Name|Partition\s+\d+)\s*[:=]\s*([A-Za-z0-9_.-]{1,64}).*?(?:Start|FirstLBA|Addr)\s*[:=]\s*(0x[0-9a-fA-F]+|\d+).*?(?:Sectors|Length|Count|Size)\s*[:=]\s*([0-9.xXa-fA-F]+\s*[KMGT]?i?B?)",RegexOptions.IgnoreCase);
            if(kvM.Success){
                string name=kvM.Groups[1].Value;
                string sizeStr=kvM.Groups[3].Value.Trim();
                long bytes=ParseHumanSize(sizeStr);
                long sectors=0;if(bytes==0 && TryHexOrDec(sizeStr,out sectors))bytes=sizeStr.StartsWith("0x",StringComparison.OrdinalIgnoreCase)?sectors:sectors*sectorSize;
                rows.Add(new PartRow{lun=currentLun,index=++idx,name=name,start=kvM.Groups[2].Value,sectors=sectors>0?sectors.ToString():"",
                    sizeBytes=bytes,sizeText=FormatSize(bytes),critical=IsCritical(name),boot=IsBoot(name),huge=IsHuge(name,bytes)});
                continue;
            }
            // Whitespace table: boot_a   0x1000   0x2000   4096   16.00 MiB
            var wsM=Regex.Match(clean,@"^(?:\d+\s+)?([A-Za-z][A-Za-z0-9_.-]{0,63})\s+(0x[0-9a-fA-F]+|\d+)\s+(?:0x[0-9a-fA-F]+|\d+)\s+(\d+)(?:\s+(\d+(?:\.\d+)?\s*[KMGT]?i?B))?");
            if(wsM.Success && !Regex.IsMatch(wsM.Groups[1].Value,@"^(LUN|Total|Sector|Start|Name|Partition|Primary|Backup|Header|INFO|WARN|ERROR|DEBUG)$",RegexOptions.IgnoreCase)){
                string name=wsM.Groups[1].Value;
                long sectors=0;long.TryParse(wsM.Groups[3].Value,out sectors);
                long bytes=wsM.Groups[4].Success?ParseHumanSize(wsM.Groups[4].Value.Trim()):sectors*sectorSize;
                rows.Add(new PartRow{lun=currentLun,index=++idx,name=name,start=wsM.Groups[2].Value,sectors=sectors.ToString(),
                    sizeBytes=bytes,sizeText=FormatSize(bytes),critical=IsCritical(name),boot=IsBoot(name),huge=IsHuge(name,bytes)});
            }
        }
        return rows.ToArray();
    }

    public static PartRow[] ParseMtkGpt(string raw){
        var rows=new List<PartRow>();
        int idx=0;
        foreach(var rawLine in (raw??"").Split('\n')){
            string line=Regex.Replace(rawLine.Trim(),@"\x1B\[[0-9;]*[A-Za-z]","");
            if(line=="" || line.StartsWith("+") || line.StartsWith("─") || line.StartsWith("="))continue;
            // Exact Antumbra pgpt format:
            // Antumbra ✦ Name: preloader Addr: 0x0000000000000000 Size: 0x0000000000400000 (4 MiB) Section: UFS-LUA0
            var antM=Regex.Match(line,@"Name:\s*([A-Za-z0-9_.-]{1,64})\s+Addr:\s*(0x[0-9a-fA-F]+|\d+)\s+Size:\s*(0x[0-9a-fA-F]+|\d+)(?:\s*\(([^)]+)\))?(?:\s+Section:\s*([A-Za-z0-9_.-]+))?",RegexOptions.IgnoreCase);
            if(antM.Success){
                string name=antM.Groups[1].Value;
                long bytes=0;
                if(!TryHexOrDec(antM.Groups[3].Value,out bytes) || bytes<=0)
                    bytes=antM.Groups[4].Success?ParseHumanSize(antM.Groups[4].Value.Trim()):0;
                string sec=antM.Groups[5].Success?antM.Groups[5].Value:"0";
                rows.Add(new PartRow{lun=sec,index=++idx,name=name,start=antM.Groups[2].Value,sectors="",
                    sizeBytes=bytes,sizeText=FormatSize(bytes),critical=IsCritical(name),boot=IsBoot(name),huge=IsHuge(name,bytes)});
                continue;
            }
            // Pipe / Unicode box table
            var cols=line.Split(new[]{'|','│'},StringSplitOptions.RemoveEmptyEntries).Select(c=>c.Trim()).ToArray();
            if(cols.Length>=3){
                string name=cols[0];
                if(Regex.IsMatch(name,@"^\d+$") && cols.Length>=4){name=cols[1];cols=cols.Skip(1).ToArray();}
                if(!ValidPart(name) || Regex.IsMatch(name,@"^(Name|Partition|Label|Part)$",RegexOptions.IgnoreCase))continue;
                string start=cols.Length>1?cols[1]:"";
                string endOrSize=cols.Length>2?cols[2]:"";
                long bytes=0;
                foreach(var c in cols.Skip(1)){long h=ParseHumanSize(c);if(h>0){bytes=h;break;}}
                if(bytes==0){
                    long n1,n2;
                    if(TryHexOrDec(start,out n1) && TryHexOrDec(endOrSize,out n2)){
                        bytes=n2>n1?(n2-n1+1)*512:n2*512;
                    }
                }
                rows.Add(new PartRow{lun="0",index=++idx,name=name,start=start,sectors=cols.Length>3?cols[3]:"",
                    sizeBytes=bytes,sizeText=FormatSize(bytes),critical=IsCritical(name),boot=IsBoot(name),huge=IsHuge(name,bytes)});
            }
        }
        if(rows.Count==0)return ParseEdlGpt(raw);
        return rows.ToArray();
    }

    // --- Resource Pack Loader (GeekFlashPacket Config.xml inside QC / MTK zip packs) ---
    static readonly Dictionary<string,PackModel> PackIndex=new Dictionary<string,PackModel>(StringComparer.OrdinalIgnoreCase);

    static string[] FindPackZips(){
        var list=new List<string>();
        foreach(string dir in new[]{Path.Combine(Util.Home,"resources"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"resources")}){
            if(!Directory.Exists(dir))continue;
            foreach(string f in Directory.GetFiles(dir,"*.zip"))list.Add(f);
        }
        return list.ToArray();
    }

    public static List<PackModel> ParsePackZip(string zipPath){
        var models=new List<PackModel>();
        if(!File.Exists(zipPath))return models;
        using(var z=ZipFile.OpenRead(zipPath)){
            var cfg=z.Entries.FirstOrDefault(e=>String.Equals(e.Name,"Config.xml",StringComparison.OrdinalIgnoreCase));
            if(cfg==null)return models;
            var doc=new XmlDocument{XmlResolver=null};
            using(var sr=new StreamReader(cfg.Open(),Encoding.UTF8))
            using(var xr=XmlReader.Create(sr,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))doc.Load(xr);
            var info=doc.SelectSingleNode("/GeekFlashPacket/PacketInfo");
            string type=info!=null && info.Attributes["Type"]!=null?info.Attributes["Type"].Value.Trim().ToUpperInvariant():"QC";
            int seq=0;
            var brands=doc.SelectNodes("/GeekFlashPacket/Brand");
            if(brands==null)return models;
            foreach(XmlNode b in brands){
                string bName=b.Attributes!=null && b.Attributes["Name"]!=null?b.Attributes["Name"].Value.Trim():"通用";
                foreach(XmlNode s in b.SelectNodes("Series")){
                    string sName=s.Attributes!=null && s.Attributes["Name"]!=null?s.Attributes["Name"].Value.Trim():"通用";
                    foreach(XmlNode m in s.SelectNodes("Model")){
                        if(m.Attributes==null)continue;
                        Func<string,string> a=k=>m.Attributes[k]!=null?m.Attributes[k].Value.Trim():"";
                        string mName=a("Name");if(mName=="")continue;
                        string id=type+"_"+(++seq)+"_"+Path.GetFileNameWithoutExtension(zipPath);
                        models.Add(new PackModel{
                            id=id,type=type,brand=bName,series=sName,name=mName,
                            storage=a("Storage"),auth=a("Auth"),loader=a("Loader"),
                            da1=a("DA1"),da2=a("DA2"),preloader=a("Preloader"),desc=a("Description"),
                            zipPath=zipPath
                        });
                    }
                }
            }
        }
        return models;
    }

    public static object LoadResourcePacks(){
        lock(PackIndex){
            PackIndex.Clear();
            var qc=new List<PackModel>();
            var mtk=new List<PackModel>();
            var loadedTypes=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string zip in FindPackZips()){
                try{
                    var items=ParsePackZip(zip);
                    if(items.Count==0)continue;
                    string t=items[0].type;
                    if(loadedTypes.Contains(t))continue;
                    loadedTypes.Add(t);
                    foreach(var item in items){
                        PackIndex[item.id]=item;
                        if(t=="MTK")mtk.Add(item);else qc.Add(item);
                    }
                }catch{}
            }
            return new{qc=qc.ToArray(),mtk=mtk.ToArray()};
        }
    }

    public static object ImportResourcePack(string zipPath){
        Util.Check(!String.IsNullOrEmpty(zipPath) && File.Exists(zipPath) && zipPath.EndsWith(".zip",StringComparison.OrdinalIgnoreCase),"请选择高通或联发科 .zip 资源包。");
        var items=ParsePackZip(zipPath);
        Util.Check(items.Count>0,"所选压缩包中未找到有效的 Config.xml（GeekFlashPacket 格式）。");
        string t=items[0].type=="MTK"?"mtk_edl.zip":"qc_edl.zip";
        string dstDir=Path.Combine(Util.Home,"resources");Directory.CreateDirectory(dstDir);
        File.Copy(zipPath,Path.Combine(dstDir,t),true);
        return LoadResourcePacks();
    }

    public static string ExtractPackEntry(string modelId,string field){
        if(String.IsNullOrEmpty(modelId))return "";
        PackModel m;
        lock(PackIndex){
            if(PackIndex.Count==0)LoadResourcePacks();
            if(!PackIndex.TryGetValue(modelId,out m))return "";
        }
        string rel=field=="loader"?m.loader:field=="da1"?m.da1:field=="da2"?m.da2:field=="preloader"?m.preloader:"";
        if(String.IsNullOrEmpty(rel))return "";
        string norm=rel.Replace('\\','/').TrimStart('/');
        Util.Check(!norm.Contains("..") && !norm.Contains(":"),"资源包内路径异常。");
        using(var z=ZipFile.OpenRead(m.zipPath)){
            var entry=z.Entries.FirstOrDefault(e=>{
                string fn=e.FullName.Replace('\\','/');
                return fn.Equals(norm,StringComparison.OrdinalIgnoreCase) || fn.EndsWith("/"+norm,StringComparison.OrdinalIgnoreCase);
            });
            Util.Check(entry!=null && entry.Length>0,"资源包中未找到文件："+rel);
            string cacheDir=Path.Combine(Util.Home,"cache","loaders");Directory.CreateDirectory(cacheDir);
            string safeName=Regex.Replace(m.type+"_"+Path.GetFileName(entry.FullName),@"[^A-Za-z0-9_.-]","_");
            string dst=Path.Combine(cacheDir,safeName);
            if(!File.Exists(dst) || new FileInfo(dst).Length!=entry.Length){
                using(var src=entry.Open())
                using(var fs=new FileStream(dst,FileMode.Create,FileAccess.Write,FileShare.None))src.CopyTo(fs);
            }
            return dst;
        }
    }

    static bool TryHexOrDec(string s,out long val){
        val=0;if(String.IsNullOrEmpty(s))return false;
        if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase))return long.TryParse(s.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out val);
        return long.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out val);
    }

    static string ClipTail(string s,int max){
        if(String.IsNullOrEmpty(s)||s.Length<=max)return s??"";
        return "…（已省略前文）\n"+s.Substring(s.Length-max);
    }

    static string RunToolRaw(string exe,string args,string workDir,Action<string> progress,Func<bool> cancelled,int timeoutSec,out int exitCode){
        var start=new ProcessStartInfo(exe,args){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=workDir
        };
        using(var p=Process.Start(start)){
            var sb=new StringBuilder();
            DataReceivedEventHandler onLine=(s,e)=>{
                if(e.Data==null)return;
                string clean=Regex.Replace(e.Data,@"\x1B\[[0-9;]*[A-Za-z]","").Trim();
                if(clean=="")return;
                lock(sb){if(sb.Length<180000)sb.AppendLine(clean);}
                if(progress!=null)progress(Util.Clip(clean,140));
            };
            p.OutputDataReceived+=onLine;p.ErrorDataReceived+=onLine;
            p.BeginOutputReadLine();p.BeginErrorReadLine();
            var deadline=timeoutSec>0?DateTime.UtcNow.AddSeconds(timeoutSec):DateTime.MaxValue;
            while(!p.WaitForExit(350)){
                if(cancelled()){try{p.Kill();}catch{}throw new InvalidOperationException("已取消操作。");}
                if(DateTime.UtcNow>deadline){try{p.Kill();}catch{}throw new InvalidOperationException("底层通信超时，请确认设备处于 9008 / MTK 模式并安装了对应驱动。");}
            }
            p.WaitForExit();
            exitCode=p.ExitCode;
            return sb.ToString().Trim();
        }
    }

    static string RunTool(string exe,string args,string workDir,Action<string> progress,Func<bool> cancelled,int timeoutSec=0){
        int code;
        string log=RunToolRaw(exe,args,workDir,progress,cancelled,timeoutSec,out code);
        Util.Check(code==0,"底层工具返回错误（退出码 "+code+"）：\n"+ClipTail(log,2200));
        return log;
    }

    static string NormalizeEdlMem(string memory){
        string mem=(memory??"").Trim();
        if(mem=="" || mem.Equals("AUTO",StringComparison.OrdinalIgnoreCase))return "AUTO";
        if(mem.Equals("EMMC",StringComparison.OrdinalIgnoreCase)||mem.Equals("SDCC",StringComparison.OrdinalIgnoreCase))return "Sdcc";
        if(mem.Equals("UFS",StringComparison.OrdinalIgnoreCase))return "Ufs";
        if(mem.Equals("SPINOR",StringComparison.OrdinalIgnoreCase))return "Spinor";
        if(mem.Equals("NAND",StringComparison.OrdinalIgnoreCase))return "Nand";
        if(mem.Equals("NVME",StringComparison.OrdinalIgnoreCase))return "Nvme";
        throw new InvalidOperationException("不支持的存储类型："+mem);
    }

    static string EdlBaseArgs(string loader,string memory,string logLevel="Info"){
        var list=new List<string>{"--loglevel "+logLevel};
        if(!String.IsNullOrEmpty(loader)){
            Util.Check(File.Exists(loader),"所选 Firehose 引导文件不存在。");
            list.Add("--loader "+Bridge.Arg(loader));
        }
        string mem=NormalizeEdlMem(memory);
        if(mem!="AUTO")list.Add("--memory "+mem);
        return String.Join(" ",list);
    }

    static string StageEdl(Action<string> progress,Func<bool> cancelled){
        return Bundle.Pick("edlng").Stage(new Map{{"yes","yes"}},progress,cancelled);
    }
    static string StageMtk(Action<string> progress,Func<bool> cancelled){
        return Bundle.Pick("antumbra").Stage(new Map{{"yes","yes"}},progress,cancelled);
    }

    public static object EdlInfo(string loader,string memory,Action<string> progress,Func<bool> cancelled){
        string exe=StageEdl(progress,cancelled);
        string workDir=Path.GetDirectoryName(exe);
        int code;
        string log;
        if(!String.IsNullOrEmpty(loader)){
            log=RunToolRaw(exe,EdlBaseArgs(loader,memory,"Debug")+" upload-loader",workDir,progress,cancelled,90,out code);
            if(code==0)return new{log=Util.Clip(log,16000)};
            // If already in Firehose mode, fall through to printgpt --lun 0 to inspect storage info
            if(!log.Contains("Firehose"))throw new InvalidOperationException("上传引导失败（退出码 "+code+"）：\n"+ClipTail(log,2200));
        }
        string mem=NormalizeEdlMem(memory);
        string tryMem=mem=="AUTO"?"Ufs":mem;
        log=RunToolRaw(exe,EdlBaseArgs(loader,tryMem,"Debug")+" printgpt --lun 0",workDir,progress,cancelled,90,out code);
        if(code!=0 && mem=="AUTO" && !cancelled()){
            log=RunToolRaw(exe,EdlBaseArgs(loader,"Sdcc","Debug")+" printgpt --lun 0",workDir,progress,cancelled,90,out code);
        }
        Util.Check(code==0 || ParseEdlGpt(log).Length>0,"读取设备信息失败（退出码 "+code+"）：\n"+ClipTail(log,2200));
        return new{log=Util.Clip(log,16000)};
    }

    public static object EdlGpt(string loader,string memory,string lun,Action<string> progress,Func<bool> cancelled){
        string exe=StageEdl(progress,cancelled);
        string workDir=Path.GetDirectoryName(exe);
        string extra=Regex.IsMatch(lun??"",@"^[0-7]\z")?" --lun "+lun:"";
        string mem=NormalizeEdlMem(memory);
        var attempts=mem=="AUTO"?new[]{"Ufs","Sdcc"}:new[]{mem};
        string lastLog="";
        int lastCode=1;
        foreach(string m in attempts){
            Util.Check(!cancelled(),"已取消操作。");
            progress("正在以 "+m+" 模式扫描 9008 GPT 分区表…");
            int code;
            string log=RunToolRaw(exe,EdlBaseArgs(loader,m,"Info")+" printgpt"+extra,workDir,progress,cancelled,120,out code);
            var parts=ParseEdlGpt(log);
            lastLog=log;lastCode=code;
            // IMPORTANT: On 6-LUN UFS phones (LUN 0..5), edl-ng scans LUN 6/7 which fail and return exitCode 1
            // even though LUN 0..5 succeeded! Always accept parsed partitions when parts.Length > 0.
            if(parts.Length>0){
                var lunSummary=parts.GroupBy(x=>x.lun).Select(g=>new{lun=g.Key,count=g.Count()}).ToArray();
                return new{partitions=parts,memoryUsed=m,luns=lunSummary,log=Util.Clip(log,32000)};
            }
            if(code==0 && mem!="AUTO")return new{partitions=parts,memoryUsed=m,luns=new object[0],log=Util.Clip(log,32000)};
        }
        throw new InvalidOperationException("未能从 9008 设备读取到 GPT 分区表（退出码 "+lastCode+"）。请核对存储类型、引导文件是否匹配机型，或查看下方日志：\n"+ClipTail(lastLog,2200));
    }

    public static object EdlReadParts(string loader,string memory,string[] parts,string lun,string outDir,Action<string> progress,Func<bool> cancelled,Func<string,object> register){
        Util.Check(parts!=null && parts.Length>0 && parts.Length<=64 && parts.All(ValidPart),"请先勾选至少一个合法分区。");
        string exe=StageEdl(progress,cancelled);
        Directory.CreateDirectory(outDir);
        string lunArg=Regex.IsMatch(lun??"",@"^[0-7]\z")?" --lun "+lun:"";
        var logs=new StringBuilder();
        var items=new List<object>();
        var manifest=new List<string>{"# donghe 9008 分区回读清单 · "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),""};
        for(int i=0;i<parts.Length;i++){
            Util.Check(!cancelled(),"已取消回读。");
            string part=parts[i];
            string dst=Path.Combine(outDir,part+".img");
            progress("9008 回读 ("+(i+1)+"/"+parts.Length+") · "+part);
            string log=RunTool(exe,EdlBaseArgs(loader,memory)+" read-part "+Bridge.Arg(part)+" "+Bridge.Arg(dst)+lunArg,Path.GetDirectoryName(exe),progress,cancelled,0);
            logs.AppendLine("["+part+"] "+Util.Clip(log,600));
            if(File.Exists(dst)){
                using(var fs=File.OpenRead(dst))manifest.Add(Artifact.Sha(fs)+"  "+part+".img  ("+FormatSize(fs.Length)+")");
                items.Add(register(dst));
            }
        }
        File.WriteAllLines(Path.Combine(outDir,"backup-manifest.txt"),manifest,new UTF8Encoding(false));
        return new{dir=outDir,images=items.ToArray(),log=Util.Clip(logs.ToString(),24000)};
    }

    public static object EdlBackup(string loader,string memory,string lun,string skip,bool xmlOnly,string outDir,Action<string> progress,Func<bool> cancelled){
        string exe=StageEdl(progress,cancelled);
        Directory.CreateDirectory(outDir);
        string lunVal=Regex.IsMatch(lun??"",@"^[0-7]\z")?lun:"0";
        var args=new StringBuilder(EdlBaseArgs(loader,memory));
        args.Append(" dump-rawprogram ").Append(Bridge.Arg(outDir)).Append(" --lun ").Append(lunVal);
        if(xmlOnly)args.Append(" --gen-xml-only");
        var skips=(skip??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(ValidPart).ToArray();
        if(skips.Length>0)args.Append(" --skip ").Append(String.Join(",",skips));
        string log=RunTool(exe,args.ToString(),Path.GetDirectoryName(exe),progress,cancelled,0);
        var files=Directory.GetFiles(outDir).Select(Path.GetFileName).OrderBy(x=>x).ToArray();
        return new{dir=outDir,files=files,log=Util.Clip(log,24000)};
    }

    public static object EdlReadSector(string loader,string memory,string lun,string startSector,string sectors,string outDir,Action<string> progress,Func<bool> cancelled,Func<string,object> register){
        Util.Check(Regex.IsMatch(startSector??"",@"^(?:0x[0-9a-fA-F]+|\d+)\z") && Regex.IsMatch(sectors??"",@"^\d+\z"),"请输入合法的起始扇区与扇区数量。");
        string exe=StageEdl(progress,cancelled);
        Directory.CreateDirectory(outDir);
        string lunVal=Regex.IsMatch(lun??"",@"^[0-7]\z")?lun:"0";
        string dst=Path.Combine(outDir,"sector_lun"+lunVal+"_"+startSector+"_"+sectors+".bin");
        string log=RunTool(exe,EdlBaseArgs(loader,memory)+" read-sector "+startSector+" "+sectors+" "+Bridge.Arg(dst)+" --lun "+lunVal,Path.GetDirectoryName(exe),progress,cancelled,0);
        return new{dir=outDir,file=File.Exists(dst)?register(dst):null,log=Util.Clip(log,12000)};
    }

    public static object EdlWritePart(string loader,string memory,string part,string imgPath,string lun,Action<string> progress,Func<bool> cancelled){
        Util.Check(ValidPart(part) && !String.IsNullOrEmpty(imgPath) && File.Exists(imgPath),"请核对分区名和待刷入的本地镜像文件。");
        string exe=StageEdl(progress,cancelled);
        string lunArg=Regex.IsMatch(lun??"",@"^[0-7]\z")?" --lun "+lun:"";
        string log=RunTool(exe,EdlBaseArgs(loader,memory)+" write-part "+Bridge.Arg(part)+" "+Bridge.Arg(imgPath)+lunArg,Path.GetDirectoryName(exe),progress,cancelled,0);
        return new{log=Util.Clip(log,16000)};
    }

    public static object EdlRawProgram(string loader,string memory,string xmlPath,Action<string> progress,Func<bool> cancelled){
        Util.Check(!String.IsNullOrEmpty(xmlPath) && File.Exists(xmlPath),"请选择有效的 rawprogram XML 文件。");
        string exe=StageEdl(progress,cancelled);
        string log=RunTool(exe,EdlBaseArgs(loader,memory)+" rawprogram "+Bridge.Arg(xmlPath),Path.GetDirectoryName(xmlPath),progress,cancelled,0);
        return new{log=Util.Clip(log,24000)};
    }

    public static object EdlReset(string loader,string memory,string mode,Action<string> progress,Func<bool> cancelled){
        string m=mode=="Off"?"Off":mode=="Edl"?"Edl":"Reset";
        string exe=StageEdl(progress,cancelled);
        string log=RunTool(exe,EdlBaseArgs(loader,memory)+" reset --mode "+m,Path.GetDirectoryName(exe),progress,cancelled,60);
        return new{log=Util.Clip(log,8000)};
    }

    static string MtkBaseArgs(string backend,string da,string pl,string auth){
        var list=new List<string>();
        string b=new[]{"auto","usb","libusb","serial"}.Contains(backend)?backend:"auto";
        list.Add("-b "+b);
        if(!String.IsNullOrEmpty(da)){Util.Check(File.Exists(da),"指定的 DA 文件不存在。");list.Add("--da "+Bridge.Arg(da));}
        if(!String.IsNullOrEmpty(pl)){Util.Check(File.Exists(pl),"指定的 Preloader 文件不存在。");list.Add("--pl "+Bridge.Arg(pl));}
        if(!String.IsNullOrEmpty(auth)){Util.Check(File.Exists(auth),"指定的 Auth 文件不存在。");list.Add("--auth "+Bridge.Arg(auth));}
        return String.Join(" ",list);
    }

    public static object MtkInfo(string backend,string da,string pl,string auth,Action<string> progress,Func<bool> cancelled){
        string exe=StageMtk(progress,cancelled);
        string log=RunTool(exe,"storage-info "+MtkBaseArgs(backend,da,pl,auth),Path.GetDirectoryName(exe),progress,cancelled,120);
        return new{log=Util.Clip(log,16000)};
    }

    public static object MtkGpt(string backend,string da,string pl,string auth,Action<string> progress,Func<bool> cancelled){
        string exe=StageMtk(progress,cancelled);
        int code;
        string log=RunToolRaw(exe,"pgpt "+MtkBaseArgs(backend,da,pl,auth),Path.GetDirectoryName(exe),progress,cancelled,120,out code);
        var parts=ParseMtkGpt(log);
        Util.Check(parts.Length>0 || code==0,"MTK 读取分区表失败（退出码 "+code+"）：\n"+ClipTail(log,2200));
        return new{partitions=parts,log=Util.Clip(log,32000)};
    }

    public static object MtkReadParts(string backend,string da,string pl,string auth,string[] parts,string outDir,Action<string> progress,Func<bool> cancelled,Func<string,object> register){
        Util.Check(parts!=null && parts.Length>0 && parts.Length<=64 && parts.All(ValidPart),"请先勾选至少一个合法分区。");
        string exe=StageMtk(progress,cancelled);
        Directory.CreateDirectory(outDir);
        string opts=MtkBaseArgs(backend,da,pl,auth);
        var logs=new StringBuilder();
        var items=new List<object>();
        var manifest=new List<string>{"# donghe MTK 分区回读清单 · "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),""};
        for(int i=0;i<parts.Length;i++){
            Util.Check(!cancelled(),"已取消回读。");
            string part=parts[i];
            string dst=Path.Combine(outDir,part+".img");
            progress("MTK 回读 ("+(i+1)+"/"+parts.Length+") · "+part);
            string log=RunTool(exe,"upload "+opts+" "+Bridge.Arg(part)+" "+Bridge.Arg(dst),Path.GetDirectoryName(exe),progress,cancelled,0);
            logs.AppendLine("["+part+"] "+Util.Clip(log,600));
            if(File.Exists(dst)){
                using(var fs=File.OpenRead(dst))manifest.Add(Artifact.Sha(fs)+"  "+part+".img  ("+FormatSize(fs.Length)+")");
                items.Add(register(dst));
            }
        }
        File.WriteAllLines(Path.Combine(outDir,"backup-manifest.txt"),manifest,new UTF8Encoding(false));
        return new{dir=outDir,images=items.ToArray(),log=Util.Clip(logs.ToString(),24000)};
    }

    public static object MtkBackup(string backend,string da,string pl,string auth,string skip,string outDir,Action<string> progress,Func<bool> cancelled){
        string exe=StageMtk(progress,cancelled);
        Directory.CreateDirectory(outDir);
        var skips=(skip??"").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Where(ValidPart).ToArray();
        string skipArg=skips.Length>0?" --skip "+String.Join(",",skips):"";
        string log=RunTool(exe,"read-all "+MtkBaseArgs(backend,da,pl,auth)+skipArg+" "+Bridge.Arg(outDir),Path.GetDirectoryName(exe),progress,cancelled,0);
        var files=Directory.GetFiles(outDir).Select(Path.GetFileName).OrderBy(x=>x).ToArray();
        return new{dir=outDir,files=files,log=Util.Clip(log,24000)};
    }

    public static object MtkReadOffset(string backend,string da,string pl,string auth,string address,string length,string outDir,Action<string> progress,Func<bool> cancelled,Func<string,object> register){
        Util.Check(Regex.IsMatch(address??"",@"^(?:0x[0-9a-fA-F]+|\d+)\z") && Regex.IsMatch(length??"",@"^(?:0x[0-9a-fA-F]+|\d+)\z"),"请输入合法的起始地址和读取长度（字节）。");
        string exe=StageMtk(progress,cancelled);
        Directory.CreateDirectory(outDir);
        string dst=Path.Combine(outDir,"mtk_offset_"+address+"_"+length+".bin");
        string log=RunTool(exe,"read-offset "+MtkBaseArgs(backend,da,pl,auth)+" "+address+" "+length+" "+Bridge.Arg(dst),Path.GetDirectoryName(exe),progress,cancelled,0);
        return new{dir=outDir,file=File.Exists(dst)?register(dst):null,log=Util.Clip(log,12000)};
    }

    public static object MtkWritePart(string backend,string da,string pl,string auth,string part,string imgPath,Action<string> progress,Func<bool> cancelled){
        Util.Check(ValidPart(part) && !String.IsNullOrEmpty(imgPath) && File.Exists(imgPath),"请核对分区名和待刷入的本地镜像文件。");
        string exe=StageMtk(progress,cancelled);
        string log=RunTool(exe,"download "+MtkBaseArgs(backend,da,pl,auth)+" "+Bridge.Arg(part)+" "+Bridge.Arg(imgPath),Path.GetDirectoryName(exe),progress,cancelled,0);
        return new{log=Util.Clip(log,16000)};
    }

    public static object MtkScatter(string backend,string da,string pl,string auth,string scatterPath,Action<string> progress,Func<bool> cancelled){
        Util.Check(!String.IsNullOrEmpty(scatterPath) && File.Exists(scatterPath),"请选择有效的 MTK Scatter 文件。");
        string exe=StageMtk(progress,cancelled);
        string log=RunTool(exe,"scatter "+MtkBaseArgs(backend,da,pl,auth)+" "+Bridge.Arg(scatterPath),Path.GetDirectoryName(scatterPath),progress,cancelled,0);
        return new{log=Util.Clip(log,24000)};
    }

    public static object MtkReboot(string backend,string da,string pl,string auth,string mode,Action<string> progress,Func<bool> cancelled){
        string exe=StageMtk(progress,cancelled);
        string cmd=mode=="shutdown"?"shutdown "+MtkBaseArgs(backend,da,pl,auth):"reboot "+MtkBaseArgs(backend,da,pl,auth)+" "+(mode=="fastboot"?"fastboot":"normal");
        string log=RunTool(exe,cmd,Path.GetDirectoryName(exe),progress,cancelled,90);
        return new{log=Util.Clip(log,8000)};
    }

    // --- ADB Shell Partition Enumeration & Direct Streaming Dump ---
    // IMPORTANT: Never include double quotes (") in args passed to Bridge.Arg().
    internal static string DetectRootMode(Android phone,Device d){
        var direct=phone.Cmd(d,8,"shell","id");
        if(direct.code==0 && direct.output.Contains("uid=0"))return "direct";
        var suC=phone.Cmd(d,10,"shell","su","-c","id");
        if(suC.code==0 && suC.output.Contains("uid=0"))return "su_c";
        var su0=phone.Cmd(d,10,"shell","su","0","id");
        if(su0.code==0 && su0.output.Contains("uid=0"))return "su_0";
        return "";
    }

    internal static Result RunRootShell(Android phone,Device d,string rootMode,int timeout,string script){
        if(rootMode=="direct")return phone.Cmd(d,timeout,"shell",script);
        if(rootMode=="su_0")return phone.Cmd(d,timeout,"shell","su","0","sh","-c",script);
        return phone.Cmd(d,timeout,"shell","su","-c",script);
    }

    internal static string BuildAdbDdCmd(string rootMode,string blk){
        if(rootMode=="direct")return "dd if="+blk+" bs=1048576 2>/dev/null";
        if(rootMode=="su_0")return "su 0 dd if="+blk+" bs=1048576 2>/dev/null";
        return "su -c 'dd if="+blk+" bs=1048576 2>/dev/null'";
    }

    public static PartRow[] ParseAdbShellPartitions(string lsRaw,string procPartsRaw){
        var sizes=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in (procPartsRaw??"").Split('\n')){
            var m=Regex.Match(line.Trim(),@"^\d+\s+\d+\s+(\d+)\s+([A-Za-z0-9_.-]+)$");
            if(m.Success){
                long kb;if(long.TryParse(m.Groups[1].Value,out kb))sizes[m.Groups[2].Value]=kb*1024L;
            }
        }
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rows=new List<PartRow>();
        int idx=0;
        foreach(var line in (lsRaw??"").Split('\n')){
            // Format: name -> /dev/block/sda12  OR  lrwxrwxrwx ... name -> /dev/block/mmcblk0p20
            var m=Regex.Match(line.Trim(),@"([A-Za-z0-9_.-]{1,64})\s*->\s*(/dev/block/[A-Za-z0-9_./-]+)");
            if(!m.Success)continue;
            string name=m.Groups[1].Value, target=m.Groups[2].Value;
            if(!ValidPart(name) || !seen.Add(name))continue;
            string devLeaf=Path.GetFileName(target);
            long bytes;sizes.TryGetValue(devLeaf,out bytes);
            rows.Add(new PartRow{
                lun="ADB",index=++idx,name=name,block=target,sizeBytes=bytes,sizeText=FormatSize(bytes),
                critical=IsCritical(name),boot=IsBoot(name),huge=IsHuge(name,bytes)
            });
        }
        return rows.OrderByDescending(r=>r.boot).ThenByDescending(r=>r.critical).ThenBy(r=>r.name,StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public static object AdbShellScan(Android phone,string serial){
        var d=phone.Target(serial,true,false);
        Util.Check(d.mode=="device"||d.mode=="recovery","ADB Shell 分区提取需要已授权的系统（已 Root）或 TWRP / OrangeFox Recovery。");
        string rootMode=DetectRootMode(phone,d);
        Util.Check(rootMode!="","未检测到 Root / TWRP Shell 权限。请在手机上授予 Shell Root 权限（如 Magisk / KernelSU 授权 com.android.shell），或重启到 TWRP / OrangeFox Recovery 后重试。");
        string script="for p in /dev/block/by-name /dev/block/bootdevice/by-name /dev/block/platform/*/by-name /dev/block/platform/*/*/by-name; do if [ -d $p ]; then ls -la $p; break; fi; done";
        var ls=RunRootShell(phone,d,rootMode,15,script);
        var proc=RunRootShell(phone,d,rootMode,10,"cat /proc/partitions");
        var rows=ParseAdbShellPartitions(ls.output,proc.output);
        Util.Check(rows.Length>0,"未能列出 /dev/block/.../by-name 分区目录。请确认设备已获取完整 Root 权限或在第三方 Recovery 下连接。");
        return new{rootMode=rootMode,serial=d.serial,partitions=rows};
    }

    public static object AdbShellDump(Android phone,Bridge bridge,string serial,string[] parts,string outDir,Action<string> progress,Func<bool> cancelled,Func<string,object> register){
        Util.Check(parts!=null && parts.Length>0 && parts.Length<=64 && parts.All(ValidPart),"请先勾选至少一个合法分区。");
        var d=phone.Target(serial,true,false);
        Util.Check(d.mode=="device"||d.mode=="recovery","设备连接模式已变化，请重新扫描。");
        string rootMode=DetectRootMode(phone,d);
        Util.Check(rootMode!="","未获取到 Root / Recovery Shell 权限。");
        string findScript="for p in /dev/block/by-name /dev/block/bootdevice/by-name /dev/block/platform/*/by-name /dev/block/platform/*/*/by-name; do if [ -d $p ]; then ls -la $p; break; fi; done";
        var ls=RunRootShell(phone,d,rootMode,15,findScript);
        var map=ParseAdbShellPartitions(ls.output,"").ToDictionary(x=>x.name,x=>x.block,StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(outDir);
        var items=new List<object>();
        var manifest=new List<string>{"# donghe ADB Shell 分区提取 / 字库备份清单 · "+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),"# 设备序列号: "+d.serial,""};
        for(int i=0;i<parts.Length;i++){
            Util.Check(!cancelled(),"已取消提取。");
            string part=parts[i];
            string blk;
            Util.Check(map.TryGetValue(part,out blk) && Regex.IsMatch(blk,@"^/dev/block/[A-Za-z0-9_./-]+\z"),"设备上未找到分区 "+part);
            string dst=Path.Combine(outDir,part+".img");
            string ddCmd=BuildAdbDdCmd(rootMode,blk);
            string adbExe=Path.Combine(bridge.folder,"adb.exe");
            var start=new ProcessStartInfo(adbExe,"-s "+Bridge.Arg(d.serial)+" exec-out "+Bridge.Arg(ddCmd)){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=bridge.folder
            };
            start.EnvironmentVariables.Remove("ADB_SERVER_SOCKET");
            start.EnvironmentVariables.Remove("ANDROID_ADB_SERVER_ADDRESS");
            start.EnvironmentVariables.Remove("ANDROID_ADB_SERVER_PORT");
            progress("ADB 流式提取 ("+(i+1)+"/"+parts.Length+") · "+part);
            long written=0,lastMb=-1;
            using(var p=Process.Start(start))
            using(var fs=new FileStream(dst,FileMode.Create,FileAccess.Write,FileShare.None)){
                var buf=new byte[262144];
                int n;
                while((n=p.StandardOutput.BaseStream.Read(buf,0,buf.Length))>0){
                    if(cancelled()){try{p.Kill();}catch{}throw new InvalidOperationException("已取消提取。");}
                    fs.Write(buf,0,n);written+=n;
                    long mb=written/1048576;
                    if(mb!=lastMb){lastMb=mb;progress("ADB 提取 ("+(i+1)+"/"+parts.Length+") · "+part+" · "+FormatSize(written));}
                }
                p.WaitForExit(15000);
                Util.Check(p.ExitCode==0 && written>0,"提取分区 "+part+" 失败（读取到 "+written+" 字节）。请检查 Root 授权或 USB 连接。");
            }
            using(var fs=File.OpenRead(dst))manifest.Add(Artifact.Sha(fs)+"  "+part+".img  ("+FormatSize(fs.Length)+")  <- "+blk);
            items.Add(register(dst));
        }
        File.WriteAllLines(Path.Combine(outDir,"backup-manifest.txt"),manifest,new UTF8Encoding(false));
        return new{dir=outDir,images=items.ToArray()};
    }
}
}
