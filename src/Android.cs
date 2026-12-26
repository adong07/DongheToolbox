using System;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Reflection;

namespace Donghe {
using Map = Dictionary<string, object>;
static class Util {
    public static string Json(object obj) { return new JavaScriptSerializer { MaxJsonLength=4194304 }.Serialize(obj); }
    public static T Parse<T>(string data) { return new JavaScriptSerializer { MaxJsonLength=4194304 }.Deserialize<T>(data); }
    public static string Str(this Map map, string key) {
        object val;
        return map != null && map.TryGetValue(key,out val) && val is string ? ((string)val).Trim() : "";
    }
    public static string Resource(string name) {
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))return r.ReadToEnd();
    }
    public static void Check(bool ok, string message) { if(!ok) throw new InvalidOperationException(message); }
    public static string Match(string s,string regex) {
        return Regex.Match(s??"",regex,RegexOptions.Multiline | RegexOptions.IgnoreCase).Groups[1].Value.Trim();
    }
    public static string Clip(string s,int n){return s.Length<=n?s:s.Substring(0,n)+"…";}
    public static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DongheToolbox");
    public static bool Code(string s){return Regex.IsMatch(s??"",@"^[a-zA-Z0-9][a-zA-Z0-9_.-]{0,63}\z");}
}
class Result {
    public string output="";
    public int code;
    public string Need() {
        Util.Check(code==0 && !Regex.IsMatch(output,@"(?im)^(\s*FAILED|fastboot: error:|adb: error:|Failure \[)"),
            output.Length==0?"命令未完成，请检查设备连接。":Util.Clip(output,1700));
        return output;
    }
}
interface IBridge {
    Result Run(string tool,int seconds,params string[] args);
}
class Bridge : IBridge {
    public string folder;
    public Action<string> Progress;
    public static bool Valid(string path) {
        return !String.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path) && !path.StartsWith(@"\\") &&
            File.Exists(Path.Combine(path,"adb.exe")) && File.Exists(Path.Combine(path,"fastboot.exe"));
    }
    public static string Find(){
        var list=new List<string>();
        string config=Path.Combine(Util.Home,"tools.txt");
        if(File.Exists(config))list.Add(File.ReadAllText(config).Trim());
        list.Add(Path.Combine(Util.Home,"platform-tools"));
        list.Add(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"platform-tools"));
        foreach(string k in new[]{"ANDROID_SDK_ROOT","ANDROID_HOME","LOCALAPPDATA"}){
            var v=Environment.GetEnvironmentVariable(k);
            if(!String.IsNullOrEmpty(v))list.Add(Path.Combine(v,k=="LOCALAPPDATA"?@"Android\sdk\platform-tools":"platform-tools"));
        }
        list.AddRange((Environment.GetEnvironmentVariable("PATH")??"").Split(';').Select(x=>x.Trim(' ','"')).Where(x=>x.EndsWith("platform-tools",StringComparison.OrdinalIgnoreCase)));
        return list.FirstOrDefault(Valid)??"";
    }
    public static string Arg(string s) {
        Util.Check(s.IndexOfAny(new[]{'"','\0','\r','\n'})<0 && !s.EndsWith("\\"),"参数格式异常。");
        return "\""+s+"\"";
    }
    public Result Run(string tool,int seconds,params string[] args){
        Util.Check(Valid(folder),"未找到 ADB 和 Fastboot，请到设置安装 Android 平台工具。");
        Util.Check(tool=="adb" || tool=="fastboot","工具未获允许。");
        var start=new ProcessStartInfo(Path.Combine(folder,tool+".exe"),String.Join(" ",args.Select(Arg))){
            CreateNoWindow=true,UseShellExecute=false,WorkingDirectory=folder,RedirectStandardOutput=true,
            RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
        };
        start.EnvironmentVariables.Remove("ADB_SERVER_SOCKET");
        start.EnvironmentVariables.Remove("ANDROID_ADB_SERVER_ADDRESS");
        start.EnvironmentVariables.Remove("ANDROID_ADB_SERVER_PORT");
        using(var p=new Process { StartInfo=start }){
            var sb=new StringBuilder();
            DataReceivedEventHandler receive=(sender,e)=>{
                if(e.Data==null)return;
                lock(sb){if(sb.Length>2100000)sb.Remove(0,200000);sb.AppendLine(Util.Clip(e.Data,16384));}
                if(seconds==0 && Progress!=null && Regex.IsMatch(e.Data,@"%|Sending|Writing|OKAY|Total xfer|Finished|Serving"))
                    Progress(Util.Clip(e.Data,200));
            };
            p.OutputDataReceived+=receive;p.ErrorDataReceived+=receive;
            p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
            if(seconds>0 && !p.WaitForExit(seconds*1000)){
                try { p.Kill(); } catch {}
                throw new InvalidOperationException(tool+" 响应超时，请检查 USB 和驱动。");
            }
            p.WaitForExit();
            return new Result{code=p.ExitCode,output=sb.ToString().Trim()};
        }
    }
}
class Device {
    public string serial="",mode="",product="",model="",brand="",release="",build="",slot="",locked="",battery="",ability="",userspace="",stamp="",patch="",abi="",transport="";
    public bool remembered,adbIdentity;
    public string variant="",increment="",region="",adbProduct="",bootSku="";
    public string loader="",anti="",os="",source="",soc="",listedProduct="";
    public bool recoveryIdentity,conflict;
    public bool Identified {get{return !conflict && (adbIdentity || recoveryIdentity);}}
    public bool Fast {get{return mode=="fastboot";}}
    public string[] Prefix(){return new[]{"-s",serial};}
}
class Android {
    public readonly IBridge bridge;
    readonly Dictionary<string,Device> seen=new Dictionary<string,Device>();
    DateTime lastProfile;
    public string scanWarning="";
    public void Reset(){seen.Clear();}
    public Android(IBridge bridge){this.bridge=bridge;}
    public static List<Device> ParseList(string text,bool fast){
        var list=new List<Device>();
        foreach(string line in text.Split('\n')){
            var m=Regex.Match(line.Trim(),@"^([a-zA-Z0-9_:\-.\[\]%]{1,160})\s+(device|unauthorized|offline|recovery|sideload|rescue|bootloader|fastboot|authorizing)(?:\s|$)");
            if(!m.Success || (m.Groups[2].Value=="fastboot")!=fast)continue;
            string mode=m.Groups[2].Value;
            list.Add(new Device{serial=m.Groups[1].Value,mode=mode,
                model=Util.Match(line,@"(?:^|\s)model:([^\s]+)").Replace('_',' '),
                listedProduct=Util.Match(line,@"(?:^|\s)product:([A-Za-z0-9._-]+)(?:\s|$)"),
                product=Util.Match(line,@"(?:^|\s)device:([A-Za-z0-9._-]+)(?:\s|$)"),
                transport=Util.Match(line,@"(?:^|\s)transport_id:(\d+)")});
        }
        return list;
    }
    public List<Device> List(bool preview=false){
        var a=new List<Device>();scanWarning="";
        try{a.AddRange(ParseList(bridge.Run("adb",12,"devices","-l").Need(),false));}
        catch(Exception){if(!preview)throw;scanWarning="ADB 枚举失败。";}
        try{a.AddRange(ParseList(bridge.Run("fastboot",7,"devices").Need(),true));}
        catch(Exception){if(!preview)throw;scanWarning+="Fastboot 枚举失败。";}
        if(scanWarning!="")scanWarning+="仅显示已知设备，恢复前请修复驱动或平台工具。";
        if(a.Count>1 || DateTime.UtcNow-lastProfile>TimeSpan.FromHours(2))seen.Clear();
        else if(a.Count==1 && !seen.ContainsKey(a[0].serial))seen.Clear();
        return a;
    }
    public Result Cmd(Device d,int timeout,params string[] args) {
        return bridge.Run(d.Fast?"fastboot":"adb",timeout,d.Prefix().Concat(args).ToArray());
    }
    public string Var(Device d,string key) {
        var r=Cmd(d,5,"getvar",key);
        return r.code==0? Util.Match(r.output,@"^(?:\(bootloader\)\s*)?"+Regex.Escape(key)+@":[ \t]*([^\r\n]*)"):"";
    }
    static string Prop(string raw,string key){
        return Util.Clip(Util.Match(raw,@"^\["+Regex.Escape(key)+@"\]:[ \t]*\[([^\r\n]*)\]"),160);
    }
    public Device Inspect(Device d){
        d.source=d.Fast?"Fastboot 变量":d.mode=="sideload"?"Sideload 枚举":"ADB 枚举";
        if(d.Fast){
            d.product=Var(d,"product");d.slot=Var(d,"current-slot");d.userspace=Var(d,"is-userspace");
            d.bootSku=Var(d,"sku");d.loader=Util.Clip(Var(d,"version-bootloader"),100);
            d.os=Util.Clip(Var(d,"version-os"),80);
            if(Rom.MiRegion(d.os)!=""){d.increment=d.os;d.region=Rom.MiRegion(d.os);}
            if(Util.Code(d.product) && Firmware.All.Any(x=>x.o=="mi" && x.c==d.product))d.anti=Var(d,"anti");
            var l=Var(d,"unlocked");
            d.locked=l=="yes"?"0":l=="no"?"1":"";
            if(d.userspace=="no" && d.locked=="1"){
                var a=Cmd(d,5,"flashing","get_unlock_ability");
                if(a.code==0)d.ability=Util.Match(a.output,@"get_unlock_ability\s*:\s*([01])\b");
            }
        } else if(d.mode=="device"||d.mode=="recovery"){
            Result p;
            try{p=Cmd(d,8,"shell","getprop");}
            catch(InvalidOperationException){if(d.mode!="recovery")throw;p=new Result{code=1};}
            if(p.code==0){
                d.source=d.mode=="device"?"系统属性":"Recovery 属性";
                string product=Prop(p.output,"ro.product.device");
                if(product=="")product=Prop(p.output,"ro.product.system.device");
                if(d.mode=="recovery" && d.product!="" && product!="" && d.product!=product)d.conflict=true;
                if(product!="")d.product=product;
                string model=Prop(p.output,"ro.product.model");
                if(model!="")d.model=model;
                d.brand=Prop(p.output,"ro.product.manufacturer");d.release=Prop(p.output,"ro.build.version.release");
                if(d.brand=="")d.brand=Prop(p.output,"ro.product.brand");
                d.loader=Prop(p.output,"ro.bootloader");d.bootSku=Prop(p.output,"ro.boot.hardware.sku");
                d.soc=Prop(p.output,"ro.soc.model");
                d.variant=Prop(p.output,"ro.product.name");
                d.increment=Prop(p.output,"ro.build.version.incremental");
                string mi=Prop(p.output,"ro.mi.os.version.incremental");
                if(mi!="")d.increment=mi;
                d.region=Rom.MiRegion(d.increment);
                if(d.mode=="device"&&Util.Code(d.product)&&d.model!=""&&d.brand!=""){d.adbIdentity=true;d.adbProduct=d.product;}
                d.build=Prop(p.output,"ro.build.id");d.abi=Prop(p.output,"ro.product.cpu.abi");
                d.locked=Prop(p.output,"ro.boot.flash.locked");d.slot=Prop(p.output,"ro.boot.slot_suffix").TrimStart('_');
                d.patch=Prop(p.output,"ro.build.version.security_patch");d.stamp=Prop(p.output,"ro.build.date.utc");
                if(d.mode=="recovery"){
                    string fingerprint=Prop(p.output,"ro.build.fingerprint");
                    d.recoveryIdentity=!d.conflict && Util.Code(product) && Util.Code(d.variant) && d.brand!="" && d.model!="" &&
                        fingerprint.Contains("/"+d.variant+"/"+product+":") && fingerprint.EndsWith(":user/release-keys",StringComparison.Ordinal) &&
                        d.increment!="" && Rescue.ValidDates(d.stamp,d.patch);
                    if(d.listedProduct!="" && d.variant!="" && d.variant!=d.listedProduct)d.conflict=true;
                }
                if(d.mode=="device")d.battery=Util.Match(Cmd(d,6,"shell","dumpsys","battery").output,@"^[ \t]*level:\s*(\d{1,3})");
            }
        }
        Device old;
        if(seen.TryGetValue(d.serial,out old) && (d.Fast || d.mode=="sideload") && (old.product==d.product || (d.mode=="sideload" && d.product=="") ||
            (d.Fast && old.adbIdentity && old.brand.Equals("OnePlus",StringComparison.OrdinalIgnoreCase) &&
            (d.product==old.model || d.bootSku==old.model || OnePlusRule.Rules.Any(x=>x.code==d.product && x.ids.Contains(old.model)))))){
            if(d.mode=="sideload"){
                if((old.model!="" && d.model!="" && d.model!=old.model) ||
                    (old.variant!="" && d.listedProduct!="" && old.variant!=d.listedProduct) ||
                    (old.listedProduct!="" && d.listedProduct!="" && old.listedProduct!=d.listedProduct))d.conflict=true;
                if(d.product=="")d.product=old.product;
                if(d.listedProduct=="")d.listedProduct=old.listedProduct;
                d.remembered=true;d.source=old.source+" → Sideload";
                d.bootSku=old.bootSku;d.os=old.os;d.loader=old.loader;d.soc=old.soc;
                d.recoveryIdentity=old.recoveryIdentity;
            }
            if(old.conflict || (d.region!="" && old.region!="" && d.region!=old.region) ||
                (d.Fast && d.slot!="" && old.slot!="" && d.slot!=old.slot))d.conflict=true;
            if(d.brand=="")d.brand=old.brand;
            if(d.model=="")d.model=old.model;
            if(d.build=="")d.build=old.build;
            if(d.stamp=="")d.stamp=old.stamp;
            if(d.patch=="")d.patch=old.patch;
            if(d.variant=="")d.variant=old.variant;
            if(d.increment=="")d.increment=old.increment;
            if(d.region=="")d.region=old.region;
            if(d.brand==old.brand && d.model==old.model){d.adbIdentity=old.adbIdentity;d.adbProduct=old.adbProduct;}
        }else if(d.mode=="sideload" && seen.ContainsKey(d.serial))d.conflict=true;
        if(d.conflict || (d.mode=="device"&&!d.adbIdentity))seen.Remove(d.serial);
        else if(Util.Code(d.product) && (d.Fast||d.mode=="device"||d.mode=="recovery") && (!d.Fast || d.adbProduct=="" || d.product==d.adbProduct)){
            seen[d.serial]=d;
            lastProfile=DateTime.UtcNow;
        }
        return d;
    }
    public Device Target(string serial,bool single,bool full){
        var all=List();
        Util.Check(!single || all.Count==1,"此操作需要仅连接一台设备，请断开其他手机和模拟器。");
        var matches=all.Where(d=>d.serial==serial).ToList();
        Util.Check(matches.Count==1 && serial!="????????????","连接已变化，请重新检测并选择设备。");
        return full?Inspect(matches[0]):matches[0];
    }
    public static void Online(Device d){Util.Check(d.mode=="device","需要正常开机并授权 USB 调试的 ADB 设备。");}
}
}
