using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Text.RegularExpressions;
namespace Donghe {
using Map=Dictionary<string,object>;
class OnePlusRule{
    public string code="",name="";
    public string[] ids=new string[0];
    public bool standard=false;
    public static readonly OnePlusRule[] Rules=Util.Parse<OnePlusRule[]>(Util.Resource("oneplus.json"));
    public static OnePlusRule CheckDevice(Device d,string sku){
        var hits=Rules.Where(x=>x.ids.Contains(sku)).ToArray();
        Util.Check(hits.Length>0 && hits.All(x=>x.standard==hits[0].standard),"此一加型号不在直接操作名单内，运营商版和需要厂商单独授权的版本请先咨询厂商。");
        var rule=hits[0];
        Util.Check(d.adbIdentity && String.Equals(d.brand,"OnePlus",StringComparison.OrdinalIgnoreCase)
            && d.model==sku && d.adbProduct!="" && Util.Code(d.adbProduct),
            "请先在正常系统通过 USB 调试识别一加手机，确认厂商、完整型号编号与所选机型一致。");
        if(d.Fast){
            Util.Check(d.product==d.adbProduct || d.product==rule.code || d.product==sku || d.bootSku==sku,
                "Bootloader 代号与系统记录不一致，未能交叉确认该一加型号。已停止。");
        }
        return rule;
    }
}
static class Domestic {
    public const string MiUrl="https://cdn.cnbj1.fds.api.mi-img.com/flash-tool/miflash_unlock_7.6.727.43.zip";
    public const string MiHash="99a3cd6186a9135c319652556cfb8c176743844af1b63070b81f9f4919d064b0";
    public static Device Boot(Android phone,Map q,Action<string> notify){
        var d=phone.Target(q.Str("serial"),true,true);
        Util.Check(q.Str("yes")=="yes" && !d.serial.Contains(":") && !d.serial.StartsWith("emulator-") && d.mode=="device" && d.product==q.Str("product") && Util.Code(d.product),"请仅连接一台目标手机，在正常开机的系统中确认授权。");
        if(q.Str("family")=="op")OnePlusRule.CheckDevice(d,q.Str("sku"));
        else if(q.Str("family")=="mi")Util.Check(Regex.IsMatch(d.brand,@"^(xiaomi|redmi|poco|blackshark)$",RegexOptions.IgnoreCase),"只允许小米、红米、POCO 或黑鲨设备使用此选项。");
        else if(q.Str("family")=="lenovo")Util.Check(Regex.IsMatch(d.brand+" "+d.model,@"(lenovo|zuk|legion|xiaoxin|tb-|yt-|l7|tb\d)",RegexOptions.IgnoreCase),"只允许联想、拯救者、ZUK 或小新设备使用此选项。");
        else if(q.Str("family")=="moto")Util.Check(Regex.IsMatch(d.brand+" "+d.model,@"(motorola|moto|xt\d)",RegexOptions.IgnoreCase),"只允许摩托罗拉设备使用此选项。");
        else if(q.Str("family")=="oem")Util.Check(d.adbIdentity && Util.Code(d.product),"请先在正常系统中授权 USB 调试并识别设备。");
        else Util.Check(q.Str("family")=="pixel" && Flasher.Pixels.Contains(d.product) && q.Str("sku")==d.product,"所选型号与设备不符。");
        Util.Check(d.locked!="0","设备报告已解锁，无需再次发起。");
        phone.Cmd(d,15,"reboot","bootloader").Need();
        var end=DateTime.UtcNow.AddSeconds(48);
        while(DateTime.UtcNow<end){
            notify("等待原设备进入 Bootloader · "+Math.Ceiling((end-DateTime.UtcNow).TotalSeconds)+" 秒");
            Thread.Sleep(1500);
            var found=phone.List();
            if(found.Count==0)continue;
            Util.Check(found.Count==1 && found[0].serial==d.serial,"设备数量或序列号变化，已停止。");
            if(found[0].Fast)return phone.Inspect(found[0]);
        }
        throw new InvalidOperationException("未检测到原设备的 Fastboot 模式，请检查驱动和手机屏幕。没有发送解锁请求。");
    }
    public static string ExtractMi(Stream input,string basePath){
        Util.Check(Artifact.Sha(input)==MiHash,"Mi Unlock 压缩包 SHA-256 不匹配，停止运行。");
        input.Position=0;
        string dir=Path.Combine(basePath,"MiUnlock-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        using(var z=new ZipArchive(input,ZipArchiveMode.Read,true)){
            foreach(var entry in z.Entries){
                string path=Path.GetFullPath(Path.Combine(dir,entry.FullName));
                Util.Check(path.StartsWith(dir+"\\",StringComparison.OrdinalIgnoreCase)&&!entry.FullName.Contains(":"),"官方工具压缩包的路径异常。");
                if(entry.Name==""){Directory.CreateDirectory(path);continue;}
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                entry.ExtractToFile(path);
            }
        }
        var exe=Path.Combine(dir,"miflash_unlock.exe");
        Util.Check(File.Exists(exe),"未找到官方解锁程序。");return exe;
    }
    public static string LaunchMi(Map q,Action<string> notify,Func<bool> cancel){
        Util.Check(q.Str("yes")=="yes","请先确认将打开小米官方工具。");
        string dir=Path.Combine(Util.Home,"downloads");Directory.CreateDirectory(dir);
        string zip=Path.Combine(dir,"miflash_unlock_7.6.727.43.zip");
        if(!File.Exists(zip)){
            string tmp=zip+"."+Guid.NewGuid().ToString("N")+".part";
            try{
                Firmware.DownloadTo(MiUrl,tmp,119872700,notify,cancel);
                using(var stream=File.OpenRead(tmp))Util.Check(Artifact.Sha(stream)==MiHash,"小米工具校验失败，请通过官网检查版本。");
                File.Move(tmp,zip);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        notify("正在复核小米原版工具并解压");
        string executable;
        using(var stream=File.OpenRead(zip))executable=ExtractMi(stream,Path.Combine(Util.Home,"vendor"));
        Util.Check(!cancel(),"已取消打开官方工具。");
        Process.Start(new ProcessStartInfo(executable){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(executable),WindowStyle=ProcessWindowStyle.Normal});
        return "已打开小米官方 Mi Unlock。请在官方窗口内自行登录并确认。东禾不会读取账号或代办授权。完成后请回到工具箱重新检测锁状态。";
    }
    public static object MotoUnlockData(Android phone,Map q){
        var d=phone.Target(q.Str("serial"),true,true);
        Util.Check(d.Fast && d.userspace=="no","请先将摩托罗拉设备重启到 Bootloader Fastboot 模式。");
        var res=phone.Cmd(d,12,"oem","get_unlock_data").Need();
        var data=ConsoleDesk.ParseMotoUnlockData(res);
        Util.Check(data.Length>=32,"未能从设备读取到有效的 Motorola Unlock Data，请确认机型支持官方解锁。");
        return new{raw=Util.Clip(res,4000),data=data,serial=d.serial,product=d.product};
    }
    public static string QueryBlInfo(Android phone,Map q){
        var d=phone.Target(q.Str("serial"),true,true);
        Util.Check(d.Fast,"请先将设备进入 Bootloader Fastboot 模式。");
        var lines=new List<string>();
        lines.Add("序列号: "+d.serial);
        if(d.product!="")lines.Add("产品代号: "+d.product);
        if(d.locked!="")lines.Add("标准 unlocked 变量: "+(d.locked=="0"?"已解锁 (yes)":"已锁定 (no)"));
        if(d.ability!="")lines.Add("OEM 解锁许可 (get_unlock_ability): "+(d.ability=="1"?"允许 (1)":"不允许 (0)"));
        var qcom=phone.Cmd(d,8,"oem","device-info");
        if(qcom.code==0 && qcom.output!="")lines.Add("\n[高通 fastboot oem device-info]\n"+Util.Clip(qcom.output,1800));
        var mtk=phone.Cmd(d,8,"oem","lks");
        if(mtk.code==0 && mtk.output!="")lines.Add("\n[联发科 fastboot oem lks · 1=未解锁 0=已解锁]\n"+Util.Clip(mtk.output,800));
        return String.Join("\n",lines);
    }
}
}
