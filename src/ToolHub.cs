using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Diagnostics;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Management;
namespace Donghe {
using Map=Dictionary<string,object>;

class Bundle {
    public string id="",name="",kind="",v="",url="",sha="";
    public long size=0;
    public string FileName {get{return Path.GetFileName(new Uri(url).AbsolutePath);}}
    public string Source {get{return url.StartsWith("https://github.com/")?url.Split(new[]{"/releases/"},StringSplitOptions.None)[0]+"/releases":id=="miusb"?"https://www.miui.com/unlock/download.html":"https://developer.android.com/studio/run/win-usb";}}
    internal static readonly Bundle[] All=Util.Parse<Bundle[]>(Util.Resource("bundles.json"));
    public static Bundle Pick(string key){
        var x=All.SingleOrDefault(k=>k.id==key);
        Util.Check(x!=null && x.size>0 && x.size<150000000 && Regex.IsMatch(x.sha,"^[a-f0-9]{64}$"),"请选择内置的已验证工具版本。");
        return x;
    }
    internal void Verify(Stream f){
        Util.Check(f.Length==size && Artifact.Sha(f)==sha,"文件与内置的 SHA-256 或大小不符，请从原项目重新获取。");
        f.Position=0;
        if(kind!="apk")return;
        using(var z=new ZipArchive(f,ZipArchiveMode.Read,true)){
            Util.Check(z.Entries.Count(e=>e.FullName=="AndroidManifest.xml"&&e.Length>0)==1 &&
                z.Entries.Any(e=>e.FullName=="classes.dex"&&e.Length>0),"对应文件缺少 APK 必需结构。");
        }
    }
    internal static bool ReleaseHost(Uri u){
        return u!=null&&u.IsAbsoluteUri&&u.Scheme=="https"&&u.IsDefaultPort&&u.UserInfo==""&&u.Fragment==""&&
            (u.Host=="release-assets.githubusercontent.com"||u.Host=="objects.githubusercontent.com");
    }
    internal void Fetch(string tmp,Action<string> progress,Func<bool> cancelled){
        if(kind=="driver"){Firmware.DownloadTo(url,tmp,size,progress,cancelled);return;}
        var u=new Uri(url);
        Util.Check(u.Host=="github.com"&&u.Scheme=="https"&&u.AbsolutePath.Contains("/releases/download/"),"无效的项目来源。");
        for(int hop=0;hop<3;hop++){
            Util.Check(!cancelled(),"下载已取消。");
            var req=(HttpWebRequest)WebRequest.Create(u);
            req.UserAgent="donghe/1.3";req.AllowAutoRedirect=false;req.Timeout=35000;req.ReadWriteTimeout=60000;
            using(var timer=new System.Threading.Timer(o=>{if(cancelled())req.Abort();},null,500,500))
            using(var resp=(HttpWebResponse)req.GetResponse()){
                if(new[]{301,302,303,307,308}.Contains((int)resp.StatusCode)){
                    Uri next;
                    Util.Check(Uri.TryCreate(u,resp.Headers["Location"],out next)&&ReleaseHost(next),"项目下载跳转到未收录的服务器。");
                    u=next;continue;
                }
                Util.Check(resp.StatusCode==HttpStatusCode.OK && (resp.ContentLength<0 || resp.ContentLength==size),"发布文件大小变化，请核对原发布页。");
                using(var src=resp.GetResponseStream())using(var dst=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    byte[] buf=new byte[131072];int n;long previous=-1;
                    while((n=src.Read(buf,0,buf.Length))>0){
                        Util.Check(!cancelled() && dst.Position+n<=size,"下载已取消或文件大小异常。");
                        dst.Write(buf,0,n);
                        long pct=dst.Position*100/size;
                        if(previous!=pct){previous=pct;progress(name+" · "+pct+"%");}
                    }
                    Util.Check(dst.Position==size,"下载内容不完整。");
                }
                return;
            }
        }
        throw new InvalidOperationException("下载重定向过多。");
    }
    public string Acquire(Action<string> progress,Func<bool> cancelled){
        string dir=Path.Combine(Util.Home,"downloads");Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,FileName);
        if(!File.Exists(path)){
            string part=path+"."+Guid.NewGuid().ToString("N")+".part";
            try{
                progress("正在连接 "+new Uri(url).Host);
                Fetch(part,progress,cancelled);
                using(var f=File.OpenRead(part))Verify(f);
                Util.Check(!cancelled(),"已取消。");File.Move(part,path);
            }finally{if(File.Exists(part))File.Delete(part);}
        }
        progress("复核 "+name+" · SHA-256");
        using(var f=File.OpenRead(path))Verify(f);
        Util.Check(!cancelled(),"已取消。");
        return path;
    }
    public const string PayloadDumperExeSha="da8b387b0685cbbcd72979bcd17162edcdcde26508cf0025e86ee632cf6b1870";
    public const string EdlNgExeSha="41ada68410a434eaf157211b68aeec287c6bd0b648ca161c75badf84d8bf045e";
    public const string AntumbraExeSha="adc18d2a21a74a29946361da4896e414f5a6d1a2e0fe41e9c862962a666a13b2";
    internal static string ExtractTarGz(Stream file,string parent,string id,string[] targets){
        var dir=Path.Combine(parent,id+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        var found=new HashSet<string>(StringComparer.Ordinal);
        using(var gz=new GZipStream(file,CompressionMode.Decompress,true)){
            byte[] h=new byte[512],buf=new byte[131072];
            for(int count=0;count<512;count++){
                int got=0;while(got<512){int n=gz.Read(h,got,512-got);if(n==0)break;got+=n;}
                if(got<512 || h.All(x=>x==0))break;
                long check=0;for(int i=0;i<512;i++)check+=(i>=148&&i<156)?32:h[i];
                string chk=Encoding.ASCII.GetString(h,148,8).Trim('\0',' ');
                Util.Check(Regex.IsMatch(chk,@"^[0-7]{1,8}\z") && check==Convert.ToInt64(chk,8),"工具归档校验头异常。");
                string name=Encoding.ASCII.GetString(h,0,100).TrimEnd('\0',' ');
                if(name.StartsWith("./",StringComparison.Ordinal))name=name.Substring(2);
                string sz=Encoding.ASCII.GetString(h,124,12).Trim('\0',' ');
                Util.Check(Regex.IsMatch(sz,@"^[0-7]{1,12}\z"),"工具归档大小字段异常。");
                long len=Convert.ToInt64(sz,8);
                Util.Check(len>=0 && len<64000000,"工具归档条目大小异常。");
                bool keep=targets.Contains(name) && (h[156]==0 || h[156]=='0');
                long physical=(len+511)/512*512;
                string dst=keep?Path.Combine(dir,name):"";
                using(var outStream=keep?new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None):null){
                    for(long pos=0;pos<physical;){
                        int need=(int)Math.Min(buf.Length,physical-pos);
                        int r=0;while(r<need){int n=gz.Read(buf,r,need-r);Util.Check(n>0,"工具归档意外结束。");r+=n;}
                        if(outStream!=null){
                            int write=(int)Math.Min(need,Math.Max(0,len-pos));
                            if(write>0)outStream.Write(buf,0,write);
                        }
                        pos+=need;
                    }
                }
                if(keep)found.Add(name);
            }
        }
        foreach(var t in targets)Util.Check(found.Contains(t),"工具发布包缺少预期文件 "+t);
        return Path.Combine(dir,targets[0]);
    }
    internal string Extract(Stream file,string parent){
        Verify(file);
        if(id=="payloaddumper"){
            string exe=ExtractTarGz(file,parent,id,new[]{"payload-dumper-go.exe","LICENSE"});
            using(var fs=File.OpenRead(exe))Util.Check(Artifact.Sha(fs)==PayloadDumperExeSha,"payload-dumper-go 程序 SHA-256 校验失败。");
            return exe;
        }
        if(id=="antumbra"){
            var antDir=Path.Combine(parent,id+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(antDir);
            string exe=Path.Combine(antDir,"antumbra.exe");
            file.Position=0;
            using(var dst=new FileStream(exe,FileMode.CreateNew,FileAccess.Write,FileShare.None))file.CopyTo(dst);
            using(var fs=File.OpenRead(exe))Util.Check(Artifact.Sha(fs)==AntumbraExeSha,"antumbra 程序 SHA-256 校验失败。");
            return exe;
        }
        if(id=="edlng"){
            var edlDir=Path.Combine(parent,id+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(edlDir);
            var edlTargets=new[]{"edl-ng.exe","libusb-1.0.dll","LICENSE"};
            using(var archive=new ZipArchive(file,ZipArchiveMode.Read,true)){
                foreach(var name in edlTargets){
                    var entry=archive.Entries.SingleOrDefault(x=>x.FullName==name);
                    Util.Check(entry!=null && entry.Length>0 && entry.Length<64000000,"edl-ng 发布包缺少预期文件 "+name);
                    entry.ExtractToFile(Path.Combine(edlDir,name));
                }
            }
            string exe=Path.Combine(edlDir,"edl-ng.exe");
            using(var fs=File.OpenRead(exe))Util.Check(Artifact.Sha(fs)==EdlNgExeSha,"edl-ng 程序 SHA-256 校验失败。");
            return exe;
        }
        bool mi=id=="miusb";
        Util.Check(mi || id=="googleusb" || id=="scrcpy","只有内置驱动、投屏和底层工具支持解压。");
        bool mirror=id=="scrcpy";
        string prefix=mirror?"scrcpy-win64-v"+v+"/":mi?"driver/win10/":"usb_driver/";
        string cat=mi?"xiaomiwinusb":"androidwinusb";
        var targets=mirror?new[]{"scrcpy.exe","scrcpy-server","libusb-1.0.dll","avcodec-63.dll","avutil-61.dll",
              "avformat-63.dll","SDL3.dll","swresample-7.dll","scrcpy.png","disconnected.png","LICENSE.txt"}:
            new[]{"android_winusb.inf",cat+"a64.cat",cat+"86.cat","source.properties","amd64/WdfCoInstaller01009.dll",
              "amd64/winusbcoinstaller2.dll","amd64/WUDFUpdate_01009.dll","i386/WdfCoInstaller01009.dll",
              "i386/winusbcoinstaller2.dll","i386/WUDFUpdate_01009.dll"};
        var dir=Path.Combine(parent,id+"-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        using(var archive=new ZipArchive(file,ZipArchiveMode.Read,true)){
            foreach(var path in targets){
                var entry=archive.Entries.SingleOrDefault(x=>x.FullName==prefix+path);
                Util.Check(entry!=null && entry.Length>0 && entry.Length<64000000,"发布包缺少预期文件 "+path);
                string dst=Path.Combine(dir,path.Replace('/','\\'));
                Directory.CreateDirectory(Path.GetDirectoryName(dst));entry.ExtractToFile(dst);
            }
        }
        return Path.Combine(dir,targets[0]);
    }
    internal string Stage(Map q,Action<string> progress,Func<bool> cancelled){
        Util.Check(q.Str("yes")=="yes" && kind!="apk","请确认所选工具。");
        string baseDir=AppDomain.CurrentDomain.BaseDirectory;
        if(id=="payloaddumper"){
            string bundled=Path.Combine(baseDir,"tools","payload-dumper-go.exe");
            if(File.Exists(bundled)){using(var bf=File.OpenRead(bundled))if(Artifact.Sha(bf)==PayloadDumperExeSha)return bundled;}
        }else if(id=="edlng"){
            string bundled=Path.Combine(baseDir,"tools","edl-ng","edl-ng.exe");
            if(File.Exists(bundled) && File.Exists(Path.Combine(baseDir,"tools","edl-ng","libusb-1.0.dll"))){
                using(var bf=File.OpenRead(bundled))if(Artifact.Sha(bf)==EdlNgExeSha)return bundled;
            }
        }else if(id=="antumbra"){
            string bundled=Path.Combine(baseDir,"tools","antumbra.exe");
            if(File.Exists(bundled)){using(var bf=File.OpenRead(bundled))if(Artifact.Sha(bf)==AntumbraExeSha)return bundled;}
        }
        if(id=="googleusb")Util.Check(q.Str("accept")=="yes","请阅读并接受 Google SDK 条款。");
        string path=Acquire(progress,cancelled);
        using(var f=File.OpenRead(path))return Extract(f,Path.Combine(Util.Home,"vendor"));
    }
}

static class ToolHub {
    internal static ProcessStartInfo DriverInfo(string inf){
        Util.Check(Path.GetFileName(inf)=="android_winusb.inf" && Path.IsPathRooted(inf) && !inf.StartsWith(@"\\") && File.Exists(inf),"未找到驱动 INF。");
        return new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"pnputil.exe"),"/add-driver "+Bridge.Arg(inf)+" /install"){
            WorkingDirectory=Environment.SystemDirectory,UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden};
    }
    internal static string DriverStatus(int code){
        switch(code){
            case 0:return "Windows 已处理驱动包。只为匹配且优先级合适的设备安装。请重新连接手机并刷新驱动状态。";
            case 3010:return "Windows 要求重启电脑才能完成。请先保存工作，确认无刷写任务后自行重启。";
            case 259:return "没有匹配设备，或已有更合适的驱动。请核对连接模式与厂商驱动。";
            default:throw new InvalidOperationException("Windows 未能安装驱动，返回码 "+code+"。请查看设备管理器与系统安装日志，保留签名验证。");
        }
    }
    public static string InstallDriver(Map q,Action<string> progress,Func<bool> cancelled){
        var pkg=Bundle.Pick(q.Str("key"));
        Util.Check(pkg.kind=="driver"&&q.Str("uac")=="yes","请核对驱动型号并确认安装。");
        string inf=pkg.Stage(q,progress,cancelled);Util.Check(!cancelled(),"已取消。");
        progress("等待 Windows 管理员确认 · "+pkg.name);
        try{
            using(var proc=Process.Start(DriverInfo(inf))){proc.WaitForExit();return DriverStatus(proc.ExitCode);}
        }catch(System.ComponentModel.Win32Exception e){
            if(e.NativeErrorCode==1223)throw new InvalidOperationException("已取消 Windows 管理员确认。");throw;
        }
    }
    internal static ProcessStartInfo MirrorStart(string exe,string folder,Device d,Map q,string capture){
        string scale=q.Str("scale");
        Util.Check(new[]{"1024","1600","1920","2560"}.Contains(scale),"请核对投屏尺寸。");
        Util.Check(d.mode=="device" && Regex.IsMatch(d.serial,@"^[A-Za-z0-9][A-Za-z0-9._-]{1,120}\z")&& !d.serial.StartsWith("emulator-"),"仅支持已授权 USB 设备。");
        string args="--serial="+d.serial+" --window-title=donghe --max-size="+scale;
        if(q.Str("control")!="yes")args+=" --no-control";
        if(q.Str("sound")!="yes")args+=" --no-audio";
        if(!String.IsNullOrEmpty(capture))args+=" --record="+Bridge.Arg(capture);
        var start=new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe),CreateNoWindow=true};
        start.EnvironmentVariables["ADB"]=Path.Combine(folder,"adb.exe");
        start.EnvironmentVariables["SCRCPY_SERVER_PATH"]=Path.Combine(start.WorkingDirectory,"scrcpy-server");
        foreach(string k in new[]{"ADB_SERVER_SOCKET","ANDROID_ADB_SERVER_ADDRESS","ANDROID_ADB_SERVER_PORT","ANDROID_SERIAL"})start.EnvironmentVariables.Remove(k);
        return start;
    }
    public static string Mirror(Android phone,Bridge bridge,Map q,Action<string> progress,Func<bool> cancelled){
        var d=phone.Target(q.Str("serial"),true,false);Android.Online(d);
        var pkg=Bundle.Pick("scrcpy");
        string exe=pkg.Stage(q,progress,cancelled);
        var current=phone.Target(d.serial,true,false);Android.Online(current);
        Util.Check(!cancelled()&&current.transport==d.transport,"已取消或设备已重新连接，请重试。");
        string record="";
        if(q.Str("record")=="yes"){
            var dir=Path.Combine(Util.Home,"exports");Directory.CreateDirectory(dir);
            record=Path.Combine(dir,"donghe-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".mkv");
        }
        using(var p=Process.Start(MirrorStart(exe,bridge.folder,current,q,record))){
            if(p.WaitForExit(1300))throw new InvalidOperationException("投屏进程已结束，返回码 "+p.ExitCode+"。请确认屏幕可用、手机已授权，或关闭音频与控制再试。");
        }
        return "已启动 scrcpy。请查看投屏窗口，关闭该窗口可结束会话。"+(record!=""?"\n录制文件将在结束时写入\n"+record:"");
    }
    public static List<object> Drivers(){
        var rows=new List<object>();
        using(var search=new ManagementObjectSearcher(@"SELECT PNPDeviceID,Name,Manufacturer,ConfigManagerErrorCode,Service FROM Win32_PnPEntity WHERE Present=TRUE AND PNPDeviceID LIKE 'USB\\VID_%'")){
            search.Options.Timeout=TimeSpan.FromSeconds(7);
            using(var results=search.Get()){
                foreach(ManagementObject r in results)using(r){
                    string name=Convert.ToString(r["Name"]),dev=Convert.ToString(r["PNPDeviceID"]);
                    var id=Util.Match(dev,@"^USB\\(VID_[0-9A-F]{4}&PID_[0-9A-F]{4})");
                    if(id==""||!Regex.IsMatch(id+" "+name,@"(?i)VID_(2717|18D1|2A70|22D9|2D95|05C6|0E8D|04E8|12D1|17EF|22B8|19D2|2A45|3566|1782|0B05|0FCE|2B0E)|Android|Fastboot|\bADB\b|OnePlus|Redmi|Xiaomi|OPPO|vivo|iQOO|realme|Lenovo|Motorola|Nubia|ZTE|Meizu|Honor|Unisoc|SPRD|Spreadtrum|MTP"))continue;
                    rows.Add(new{name=Util.Clip(name,110),id=id,service=Convert.ToString(r["Service"]),error=Convert.ToString(r["ConfigManagerErrorCode"])});
                }
            }
        }
        return rows;
    }
    internal static string[] ParsePayloadPartitions(string raw){
        var list=new List<string>();
        foreach(var line in (raw??"").Split('\n')){
            var m=Regex.Match(line.Trim(),@"^([a-z][a-z0-9_]{0,31})\s*\(");
            if(m.Success && !list.Contains(m.Groups[1].Value))list.Add(m.Groups[1].Value);
        }
        if(list.Count==0){
            foreach(Match m in Regex.Matches(raw??"",@"\b([a-z][a-z0-9_]{1,31})\s*\(\d+(?:\.\d+)?\s*[KMGT]?B\)")){
                var name=m.Groups[1].Value;if(!list.Contains(name))list.Add(name);
            }
        }
        return list.ToArray();
    }
    public static object ListPayload(string sourcePath,Action<string> progress,Func<bool> cancelled){
        Util.Check(!String.IsNullOrEmpty(sourcePath) && File.Exists(sourcePath) &&
            (sourcePath.EndsWith(".zip",StringComparison.OrdinalIgnoreCase) || sourcePath.EndsWith(".bin",StringComparison.OrdinalIgnoreCase)),
            "请选择 Android OTA ZIP 或 payload.bin 文件。");
        string exe=Bundle.Pick("payloaddumper").Stage(new Map{{"yes","yes"}},progress,cancelled);
        progress("正在读取 payload 分区列表");
        var start=new ProcessStartInfo(exe,"-l "+Bridge.Arg(sourcePath)){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Path.GetDirectoryName(exe)
        };
        using(var p=Process.Start(start)){
            var outTask=p.StandardOutput.ReadToEndAsync();
            var errTask=p.StandardError.ReadToEndAsync();
            if(!p.WaitForExit(45000)){try{p.Kill();}catch{}throw new InvalidOperationException("读取分区列表超时。");}
            string combined=(outTask.GetAwaiter().GetResult()+"\n"+errTask.GetAwaiter().GetResult()).Trim();
            Util.Check(p.ExitCode==0,"无法解析此文件中的 payload.bin。"+Util.Clip(combined,600));
            var parts=ParsePayloadPartitions(combined);
            Util.Check(parts.Length>0,"未在文件中找到可提取的分区。"+Util.Clip(combined,600));
            return new{partitions=parts,raw=Util.Clip(combined,4000)};
        }
    }
    public static List<string> ExtractPayload(string sourcePath,string[] parts,string outDir,Action<string> progress,Func<bool> cancelled){
        Util.Check(!String.IsNullOrEmpty(sourcePath) && File.Exists(sourcePath),"请先选择 OTA ZIP 或 payload.bin。");
        Util.Check(parts!=null && parts.Length>0 && parts.Length<=8 && parts.All(x=>Regex.IsMatch(x??"",@"^[a-z][a-z0-9_]{0,31}\z")),
            "请选择 1 至 8 个合法分区名称。");
        string exe=Bundle.Pick("payloaddumper").Stage(new Map{{"yes","yes"}},progress,cancelled);
        Directory.CreateDirectory(outDir);
        string arg="-p "+String.Join(",",parts)+" -o "+Bridge.Arg(outDir)+" "+Bridge.Arg(sourcePath);
        progress("正在提取 "+String.Join("、",parts));
        var start=new ProcessStartInfo(exe,arg){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Path.GetDirectoryName(exe)
        };
        using(var p=Process.Start(start)){
            var sb=new StringBuilder();
            DataReceivedEventHandler onData=(s,e)=>{
                if(e.Data==null)return;
                lock(sb){if(sb.Length<32000)sb.AppendLine(e.Data);}
                if(e.Data.Trim()!="")progress("解包 · "+Util.Clip(e.Data.Trim(),120));
            };
            p.OutputDataReceived+=onData;p.ErrorDataReceived+=onData;
            p.BeginOutputReadLine();p.BeginErrorReadLine();
            while(!p.WaitForExit(400)){
                if(cancelled()){try{p.Kill();}catch{}throw new InvalidOperationException("已取消镜像提取。");}
            }
            p.WaitForExit();
            Util.Check(p.ExitCode==0,"镜像提取失败。"+Util.Clip(sb.ToString(),800));
        }
        var extracted=new List<string>();
        foreach(var part in parts){
            string img=Path.Combine(outDir,part+".img");
            if(File.Exists(img))extracted.Add(img);
        }
        Util.Check(extracted.Count>0,"提取完成，但未在输出目录找到所选镜像。");
        return extracted;
    }
}
}
