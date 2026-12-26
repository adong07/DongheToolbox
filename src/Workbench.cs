using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
namespace Donghe {
using Map=Dictionary<string,object>;
class Workbench {
    public readonly Bridge tools=new Bridge{folder=Bridge.Find()};
    readonly Android phone;
    readonly Flasher flash;
    readonly Dictionary<string,string> files=new Dictionary<string,string>();
    readonly Dictionary<string,VerifiedRom> verified=new Dictionary<string,VerifiedRom>();
    readonly Dictionary<string,StockImage> stock=new Dictionary<string,StockImage>();
    public volatile bool cancelled=false;
    readonly Dictionary<string,string> links=Util.Parse<Dictionary<string,string>>(Util.Resource("links.json"));
    readonly Map[] catalog=Util.Parse<Map[]>(Util.Resource("catalog.json"));
    public Workbench(Action<string> progress){tools.Progress=progress;phone=new Android(tools);flash=new Flasher(phone);}
    public object FileInfo(string path) {
        if(String.IsNullOrEmpty(path))return null;
        Util.Check(File.Exists(path) && !path.StartsWith(@"\\") && !path.Contains("\""),"请选择本地文件。");
        string id=Guid.NewGuid().ToString("N");files[id]=path;
        using(var s=File.OpenRead(path))return new {id=id,info=Artifact.Read(path,s)};
    }
    string GetPath(Map q){
        string path;Util.Check(files.TryGetValue(q.Str("file"),out path),"请重新选择文件。");return path;
    }
    string OptPath(Map q,string key){
        string id=q.Str(key);if(id=="")return "";
        string path;Util.Check(files.TryGetValue(id,out path),"请重新选择文件。");return path;
    }
    string ResolveLoader(Map q){
        string manual=OptPath(q,"loader");
        if(manual!="")return manual;
        return DeepExtract.ExtractPackEntry(q.Str("packModel"),"loader");
    }
    string ResolveMtkFile(Map q,string key,string field){
        string manual=OptPath(q,key);
        if(manual!="")return manual;
        return DeepExtract.ExtractPackEntry(q.Str("packModel"),field);
    }
    public string SetTools(string path){
        Util.Check(Bridge.Valid(path),"请选择同时包含 adb.exe 和 fastboot.exe 的官方 platform-tools 目录。");
        File.WriteAllText(Path.Combine(Util.Home,"tools.txt"),path);tools.folder=path;phone.Reset();flash.pending=null;return path;
    }
    static string ExportDir(){
        string dir=Path.Combine(Util.Home,"exports",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,5));
        Directory.CreateDirectory(dir);return dir;
    }
    public object Handle(string op,Map q){
        switch(op){
            case "init": return new {folder=tools.folder,home=Util.Home,ready=Bridge.Valid(tools.folder),pixels=Flasher.Pixels,catalog=catalog,bundles=Bundle.All,
                oneplus=OnePlusRule.Rules,roms=Firmware.All.Select((x,i)=>new {i=i,x.o,x.c,x.sku,x.r,x.n,x.v,x.d,x.s,device=Rescue.Product(x),factory=FactoryRom.For(x),direct=x.Allowed(),host=x.Allowed()?new Uri(x.u).Host:""}).ToArray()};
            case "ports":return ServicePort.Scan();
            case "console":return ConsoleDesk.Run(phone,q);
            case "openCmd":return ConsoleDesk.LaunchStandalone(tools.folder);
            case "motoUnlockData":return Domestic.MotoUnlockData(phone,q);
            case "blInfo":return Domestic.QueryBlInfo(phone,q);
            case "payloadList":return ToolHub.ListPayload(GetPath(q),tools.Progress,()=>cancelled);
            case "payloadExtract":{
                string src=GetPath(q);
                var parts=q.Str("parts").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct().ToArray();
                string outDir=ExportDir();
                var imgs=ToolHub.ExtractPayload(src,parts,outDir,tools.Progress,()=>cancelled);
                var results=imgs.Select(p=>FileInfo(p)).ToArray();
                return new{dir=outDir,images=results};
            }
            case "resourcePacks":return DeepExtract.LoadResourcePacks();
            case "importPack":return DeepExtract.ImportResourcePack(GetPath(q));
            case "edlParseXml":return DeepExtract.ParseRawProgramXml(GetPath(q));
            case "edlInfo":return DeepExtract.EdlInfo(ResolveLoader(q),q.Str("memory"),tools.Progress,()=>cancelled);
            case "edlGpt":return DeepExtract.EdlGpt(ResolveLoader(q),q.Str("memory"),q.Str("lun"),tools.Progress,()=>cancelled);
            case "edlReadParts":{
                var parts=q.Str("parts").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct().ToArray();
                return DeepExtract.EdlReadParts(ResolveLoader(q),q.Str("memory"),parts,q.Str("lun"),ExportDir(),tools.Progress,()=>cancelled,FileInfo);
            }
            case "edlBackup":return DeepExtract.EdlBackup(ResolveLoader(q),q.Str("memory"),q.Str("lun"),q.Str("skip"),q.Str("xmlOnly")=="yes",ExportDir(),tools.Progress,()=>cancelled);
            case "edlReadSector":return DeepExtract.EdlReadSector(ResolveLoader(q),q.Str("memory"),q.Str("lun"),q.Str("start"),q.Str("sectors"),ExportDir(),tools.Progress,()=>cancelled,FileInfo);
            case "edlWritePart":Util.Check(q.Str("confirm")=="yes","请完成写入确认。");return DeepExtract.EdlWritePart(ResolveLoader(q),q.Str("memory"),q.Str("part"),GetPath(q),q.Str("lun"),tools.Progress,()=>cancelled);
            case "edlRawProgram":Util.Check(q.Str("confirm")=="yes","请完成线刷确认。");return DeepExtract.EdlRawProgram(ResolveLoader(q),q.Str("memory"),GetPath(q),tools.Progress,()=>cancelled);
            case "edlReset":return DeepExtract.EdlReset(ResolveLoader(q),q.Str("memory"),q.Str("mode"),tools.Progress,()=>cancelled);
            case "mtkInfo":return DeepExtract.MtkInfo(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),tools.Progress,()=>cancelled);
            case "mtkGpt":return DeepExtract.MtkGpt(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),tools.Progress,()=>cancelled);
            case "mtkReadParts":{
                var parts=q.Str("parts").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct().ToArray();
                return DeepExtract.MtkReadParts(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),parts,ExportDir(),tools.Progress,()=>cancelled,FileInfo);
            }
            case "mtkBackup":return DeepExtract.MtkBackup(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),q.Str("skip"),ExportDir(),tools.Progress,()=>cancelled);
            case "mtkReadOffset":return DeepExtract.MtkReadOffset(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),q.Str("address"),q.Str("length"),ExportDir(),tools.Progress,()=>cancelled,FileInfo);
            case "mtkWritePart":Util.Check(q.Str("confirm")=="yes","请完成写入确认。");return DeepExtract.MtkWritePart(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),q.Str("part"),GetPath(q),tools.Progress,()=>cancelled);
            case "mtkScatter":Util.Check(q.Str("confirm")=="yes","请完成线刷确认。");return DeepExtract.MtkScatter(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),GetPath(q),tools.Progress,()=>cancelled);
            case "mtkReboot":return DeepExtract.MtkReboot(q.Str("backend"),ResolveMtkFile(q,"da","da1"),ResolveMtkFile(q,"pl","preloader"),OptPath(q,"auth"),q.Str("mode"),tools.Progress,()=>cancelled);
            case "adbShellScan":return DeepExtract.AdbShellScan(phone,q.Str("serial"));
            case "adbShellDump":{
                var parts=q.Str("parts").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Trim()).Distinct().ToArray();
                return DeepExtract.AdbShellDump(phone,tools,q.Str("serial"),parts,ExportDir(),tools.Progress,()=>cancelled,FileInfo);
            }
            case "environment":return ConsoleDesk.InspectApps(phone,q);
            case "driverScan":return ToolHub.Drivers();
            case "driverInstall":return ToolHub.InstallDriver(q,tools.Progress,()=>cancelled);
            case "mirror":return ToolHub.Mirror(phone,tools,q,tools.Progress,()=>cancelled);
            case "project":{
                var pkg=Bundle.Pick(q.Str("key"));
                Process.Start(new ProcessStartInfo(pkg.Source){UseShellExecute=true});return true;
            }
            case "bundle":{
                var pkg=Bundle.Pick(q.Str("key"));
                Util.Check(q.Str("yes")=="yes" && (pkg.id!="googleusb"||q.Str("accept")=="yes"),"请确认下载和许可条款。");
                var path=pkg.Acquire(tools.Progress,()=>cancelled);
                if(pkg.kind!="apk")return new{name=pkg.FileName,hash=pkg.sha};
                var id=Guid.NewGuid().ToString("N");
                using(var input=File.OpenRead(path)){
                    pkg.Verify(input);files[id]=path;
                    return new{id=id,info=Artifact.Read(path,input),key=pkg.id};
                }
            }
            case "factoryProbe":{
                var rom=Firmware.Pick(q);var item=FactoryRom.For(rom);
                Util.Check(item!=null,"无对应线刷包。");return item.Probe(rom);
            }
            case "factory":{
                var rom=Firmware.Pick(q);var item=FactoryRom.For(rom);
                Util.Check(item!=null && q.Str("yes")=="yes","请先确认线刷包来源。");
                if(q.Str("serial")!="")Util.Check(Rescue.Matches(rom,phone.Target(q.Str("serial"),true,true)),"当前设备与线刷包分支不匹配。");
                return item.Acquire(rom,tools.Progress,()=>cancelled,x=>{files[x.id]=x.path;stock[x.id]=x;});
            }
            case "bootUnlock":return Domestic.Boot(phone,q,tools.Progress);
            case "miStart":return Domestic.LaunchMi(q,tools.Progress,()=>cancelled);
            case "probe":return Firmware.Probe(Firmware.Pick(q));
            case "acquire":{
                Util.Check(q.Str("yes")=="yes","请先确认下载。");
                var rom=Firmware.Pick(q);
                var device=q.Str("serial")==""?null:phone.Target(q.Str("serial"),true,true);
                if(device!=null && !device.Identified){
                    Util.Check(Rescue.Matches(rom,device),"设备与所选的固件分支不符。");
                    device=null; // Download only. Preflight separately binds the full package to a device.
                }
                string path;
                var art=Firmware.Acquire(rom,device,tools.Progress,()=>cancelled,out path);
                string id=Guid.NewGuid().ToString("N");files[id]=path;
                verified[id]=new VerifiedRom{rom=rom,hash=art.hash};
                return new {id=id,info=art,matched=true,description=rom.n+" · "+rom.v};
            }
            case "wiki":
                string code=q.Str("code");
                Util.Check(Util.Code(code)&&catalog.Any(x=>x.Str("code")==code),"请从机型库选择。");
                Process.Start(new ProcessStartInfo("https://wiki.lineageos.org/devices/"+code+"/"){UseShellExecute=true});return true;
            case "versions": return new {adb=tools.Run("adb",8,"version").Need(),fastboot=tools.Run("fastboot",8,"--version").Need()};
            case "sdk": Util.Check(q.Str("accept")=="yes","请先阅读并接受 Android SDK 条款。");return SetTools(Network.Download("","",true,tools.Progress));
            case "models": case "diagnose":return Network.Chat(q,op=="models");
            case "download": return FileInfo(Network.Download(q.Str("url"),q.Str("hash"),false,tools.Progress));
            case "link":
                string url;Util.Check(links.TryGetValue(q.Str("name"),out url) && url.StartsWith("https://"),"未收录此来源。");
                Process.Start(new ProcessStartInfo(url){UseShellExecute=true});return true;
            case "open":
                var dir=Path.Combine(Util.Home,q.Str("name")=="downloads"?"downloads":"exports");
                Directory.CreateDirectory(dir);Process.Start(new ProcessStartInfo(dir){UseShellExecute=true});return true;
            case "scan":
                var list=phone.List(true);
                var selected=list.Count==1?list.First():list.Count(x=>x.serial==q.Str("serial"))==1?list.First(x=>x.serial==q.Str("serial")):null;
                if(selected!=null)phone.Inspect(selected);
                var hits=Firmware.All.Select((m,i)=>new {m,i}).Where(x=>Rescue.Matches(x.m,selected)).Select(x=>x.i).ToArray();
                return new {devices=list,current=selected,hits=hits,warning=phone.scanWarning};
            case "prepare":{
                VerifiedRom attestation;verified.TryGetValue(q.Str("file"),out attestation);
                StockImage image;stock.TryGetValue(q.Str("file"),out image);
                bool needFile=q.Str("kind")!="unlock" || q.Str("unlockBrand")=="lenovo";
                return flash.Prepare(q,needFile?GetPath(q):"",attestation,image);
            }
            case "execute":return flash.Execute(q);
            case "cancel":flash.pending=null;return true;
            case "device":return DeviceAction(q);
            default:throw new InvalidOperationException("未识别的操作。");
        }
    }
    object DeviceAction(Map q){
        string act=q.Str("act"),serial=q.Str("serial");
        bool single=q.Str("single")=="yes";
        var d=phone.Target(serial,single||q.Str("exclusive")=="yes",single);
        if(single)Util.Check(!d.conflict && Util.Code(d.product) && d.product==q.Str("product"),"原机身份变化，取消重启。");
        Util.Check(d.mode==q.Str("mode"),"设备模式已变，请重新检测。");
        if(act=="reboot"||act=="loader"||act=="recovery"||act=="fastbootd"||act=="edl"||act=="slotA"||act=="slotB"){
            Util.Check(q.Str("yes")=="yes" && (d.mode=="device" || d.mode=="recovery" || d.Fast),"请核对操作目标与设备状态。");
            if(act=="slotA"||act=="slotB"){
                Util.Check(d.Fast,"切换 A/B 槽位需要在 Fastboot 模式下执行。");
                string slot=act=="slotA"?"a":"b";
                return "已请求切换到 "+slot.ToUpperInvariant()+" 槽。\n\n"+phone.Cmd(d,20,"set_active",slot).Need();
            }
            if(act=="edl"){
                if(d.Fast)return "已发送 Fastboot 进入 9008 (EDL) 请求。部分机型需要授权或短接才支持。\n\n"+phone.Cmd(d,20,"oem","edl").Need();
                return "已发送 ADB 重启到 9008 (EDL) 请求。请到「智能救砖 → 9008 / MTK」查看端口。\n\n"+phone.Cmd(d,20,"reboot","edl").Need();
            }
            var args=new List<string>{"reboot"};
            if(act!="reboot")args.Add(act=="loader"?"bootloader":act=="fastbootd"?"fastboot":"recovery");
            phone.Cmd(d,25,args.ToArray()).Need();return "已发送重启请求，请等待设备重新连接。";
        }
        Android.Online(d);
        switch(act){
            case "storage":return phone.Cmd(d,10,"shell","df","-h","/data","/sdcard").Need();
            case "battery":return phone.Cmd(d,10,"shell","dumpsys","battery").Need();
            case "display":return phone.Cmd(d,10,"shell","wm","size").Need()+"\n"+phone.Cmd(d,10,"shell","wm","density").Need();
            case "apps":
                return phone.Cmd(d,15,"shell","pm","list","packages","-3").Need().Split('\n').Select(x=>Util.Match(x,@"^package:([a-zA-Z0-9_.]+)")).Where(x=>x!="").OrderBy(x=>x).ToArray();
            case "app":
                string pkg=q.Str("pkg");
                Util.Check(Regex.IsMatch(pkg,@"^[A-Za-z][a-zA-Z0-9_.]{0,200}$"),"包名无效。");
                return phone.Cmd(d,10,"shell","am","start","-a","android.settings.APPLICATION_DETAILS_SETTINGS","-d","package:"+pkg).Need();
            case "install":case "push":
                string path=GetPath(q);string dest="/sdcard/Download/Donghe_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+"_"+
                    Regex.Replace(Util.Clip(Path.GetFileName(path),90),@"[^a-zA-Z0-9_.-]","_");
                using(var f=File.OpenRead(path)){
                    Util.Check(q.Str("yes")=="yes" && Artifact.Sha(f)==q.Str("hash"),"文件已变化，请重新确认。");
                    if(act=="install"){
                        Util.Check(path.EndsWith(".apk",StringComparison.OrdinalIgnoreCase),"请选择 APK 文件。");
                        return phone.Cmd(d,180,"install",path).Need();
                    }
                    VerifiedRom match;
                    if(verified.TryGetValue(q.Str("file"),out match)){
                        var full=phone.Target(serial,true,true);Android.Online(full);
                        match.Check(full,Artifact.Read(path,f));
                    }
                    return dest+"\n"+phone.Cmd(d,0,"push",path,dest).Need();
                }
            case "shot":
                string png=Path.Combine(ExportDir(),"Screen.png");
                using(var p=Process.Start(new ProcessStartInfo(Path.Combine(tools.folder,"adb.exe"),"-s "+Bridge.Arg(serial)+" exec-out screencap -p"){
                    UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=tools.folder})){
                    using(var file=File.Create(png)){
                        var copy=p.StandardOutput.BaseStream.CopyToAsync(file);
                        if(!p.WaitForExit(20000)){p.Kill();throw new InvalidOperationException("截图超时。");}
                        copy.GetAwaiter().GetResult();Util.Check(p.ExitCode==0 && file.Length>8,"设备不支持截图。");
                    }
                }
                using(var s=File.OpenRead(png))Util.Check(s.ReadByte()==137 && s.ReadByte()==80 && s.ReadByte()==78 && s.ReadByte()==71,"截图格式不正确。");
                return png;
            case "logcat":
                var log=phone.Cmd(d,20,"logcat","-d","-t","500","-v","threadtime").Need();
                var filename=Path.Combine(ExportDir(),"logcat.txt");File.WriteAllText(filename,log,Encoding.UTF8);return filename;
            case "patches":
                return phone.Cmd(d,10,"shell","ls","-1","/sdcard/Download").Need().Split('\n').Select(x=>x.Trim()).Where(x=>ConsoleDesk.PatchName(x,q.Str("manager"))).Take(100).ToArray();
            case "pullpatch":
                string patch=q.Str("name");
                Util.Check(ConsoleDesk.PatchName(patch,q.Str("manager")),"请选择当前管理器对应的修补文件。");
                string target=Path.Combine(ExportDir(),patch);
                phone.Cmd(d,90,"pull","/sdcard/Download/"+patch,target).Need();return FileInfo(target);
            case "dcim":case "pictures":case "documents":case "downloads":
                var pathOut=ExportDir();
                var source=act=="dcim"?"DCIM":act=="pictures"?"Pictures":act=="documents"?"Documents":"Download";
                phone.Cmd(d,0,"pull","-a","/sdcard/"+source,pathOut).Need();return pathOut;
            default:throw new InvalidOperationException("设备操作未开放。");
        }
    }
}
}
