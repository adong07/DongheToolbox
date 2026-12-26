using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Donghe {
using Map=Dictionary<string,object>;

// Interpret one ADB/Fastboot instruction, never a host shell fragment.
// File and state-changing requests are routed back to the existing confirmation flows.
static class ConsoleDesk {
    public static bool PatchName(string file,string manager){
        if(!Regex.IsMatch(file??"", @"^[A-Za-z0-9][a-zA-Z0-9._-]{1,135}\.img\z",RegexOptions.IgnoreCase))return false;
        string code=file.ToLowerInvariant();
        if(manager=="magisk"||manager=="alpha")return code.StartsWith("magisk_patched")||manager=="alpha"&&code.StartsWith("alpha_patched");
        if(manager=="ksu"||manager=="next")return Regex.IsMatch(code,@"^(kernelsu|ksu)([-_]next)?[-_]patched");
        return manager=="apatch"&&code.StartsWith("apatch_");
    }
    static readonly string[] Properties={
        "ro.product.model","ro.product.device","ro.product.brand","ro.product.manufacturer","ro.product.name",
        "ro.build.version.release","ro.build.version.sdk","ro.build.version.incremental","ro.build.version.security_patch",
        "ro.build.fingerprint","ro.boot.slot_suffix","ro.boot.flash.locked","ro.boot.verifiedbootstate","ro.hardware",
        "ro.soc.model","ro.product.cpu.abi","ro.bootloader","ro.mi.os.version.incremental","ro.board.platform"
    };
    static readonly string[] Variables={
        "product","serialno","current-slot","slot-count","is-userspace","version-bootloader","version-baseband","version",
        "unlocked","secure","sku","version-os","anti","max-download-size","battery-voltage","battery-soc-ok"
    };
    internal static string Normalize(string line){
        Util.Check(!String.IsNullOrEmpty(line)&&line.Length<=400&&!Regex.IsMatch(line,@"[\x00-\x1F\x7F&|;<>$%`^]"),"每次只输入一条 ADB 或 Fastboot 指令，不支持脚本、管道和命令拼接。");
        return Regex.Replace(line.Trim(),@" +"," ");
    }
    static object Output(string s){return new{route="output",text=Util.Clip(s==""?"命令完成，无返回内容。":s,32000)};}
    public static string ParseMotoUnlockData(string raw){
        var parts=new List<string>();
        foreach(var line in (raw??"").Split('\n')){
            var cleaned=Regex.Replace(line.Trim(),@"^(?:\(bootloader\)|INFO)\s*","",RegexOptions.IgnoreCase).Trim();
            if(cleaned.Contains("#") && Regex.IsMatch(cleaned,@"^[0-9A-Fa-f#]{8,}$"))parts.Add(cleaned);
        }
        return String.Join("",parts);
    }
    public static string StandaloneScript(string toolsFolder){
        Util.Check(Bridge.Valid(toolsFolder),"未找到 ADB 和 Fastboot，请先在工具箱设置中安装或指定平台工具目录。");
        var extraTools=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tools");
        var edlTools=Path.Combine(extraTools,"edl-ng");
        var extraPaths=new List<string>{toolsFolder};
        if(Directory.Exists(extraTools))extraPaths.Add(extraTools);
        if(Directory.Exists(edlTools))extraPaths.Add(edlTools);
        string pathLine="set \"PATH="+String.Join(";",extraPaths)+";%PATH%\"";
        var lines=new[]{
            "@echo off",
            "chcp 65001 >nul",
            "title donghe ADB / Fastboot CMD",
            "color 07",
            pathLine,
            "for /f %%A in ('echo prompt $E^| cmd') do set \"E=%%A\"",
            "cls",
            "echo %E%[92mADB        %E%[97madb devices                     %E%[0m列出设备",
            "echo            %E%[97madb reboot recovery             %E%[0m重启到recovery模式",
            "echo            %E%[97madb reboot bootloader           %E%[0m重启到fastboot模式",
            "echo %E%[97m=%E%[93m---------------------------------------------------------------------%E%[97m=%E%[0m",
            "echo %E%[92mFASTBOOT   %E%[97mfastboot reboot                 %E%[0m重启设备",
            "echo            %E%[97mfastboot devices                %E%[0m列出设备",
            "echo            %E%[97mfastboot oem edl                %E%[0m重启9008模式",
            "echo            %E%[97mfastboot erase data             %E%[0m清除data分区(格式化data)",
            "echo            %E%[97mfastboot flash boot             %E%[0m刷入boot分区",
            "echo            %E%[97mfastboot set_active a/b         %E%[0m切换ab分区启动",
            "echo            %E%[97mfastboot flash modem_ab         %E%[0m修复基带NV",
            "echo            %E%[97mfastboot flash init_boot        %E%[0m刷入init_boot分区",
            "echo            %E%[97mfastboot flash recovery         %E%[0m刷入TWRP",
            "echo            %E%[97mfastboot reboot recovery        %E%[0m重启到recovery模式",
            "echo            %E%[97mfastboot reboot bootloader      %E%[0m重启到fastboot模式",
            "echo            %E%[97mfastboot oem lks                %E%[0m联发科BL1表示未解锁0表示已解锁",
            "echo            %E%[97mfastboot oem device-info        %E%[0m高通查看BLfalse未解锁true已解锁",
            "echo %E%[97m=%E%[96m---------------------------------------------------------------------%E%[97m=%E%[0m",
            "prompt $E[93m[命令] $E[0m"
        };
        return String.Join("\r\n",lines)+"\r\n";
    }
    public static string LaunchStandalone(string toolsFolder){
        string script=StandaloneScript(toolsFolder);
        Directory.CreateDirectory(Util.Home);
        string path=Path.Combine(Util.Home,"donghe-cmd.cmd");
        File.WriteAllText(path,script,new UTF8Encoding(false));
        Process.Start(new ProcessStartInfo("cmd.exe","/k \""+path+"\""){
            UseShellExecute=true,
            WorkingDirectory=toolsFolder,
            WindowStyle=ProcessWindowStyle.Normal
        });
        return "已打开独立的 ADB / Fastboot 命令行窗口，已自动配置平台工具环境变量。";
    }
    public static object Run(Android phone,Map q){
        object raw;Util.Check(q.TryGetValue("line",out raw) && raw is string,"请先输入指令。");
        var cmd=Normalize((string)raw);
        string[] a=cmd.Split(' ');
        var tool=a[0];Util.Check(tool=="adb"||tool=="fastboot","请输入 adb 或 fastboot 开头的指令。");
        if(cmd=="adb version"||cmd=="fastboot --version"||cmd=="adb devices"||cmd=="adb devices -l"||cmd=="fastboot devices")
            return Output(phone.bridge.Run(tool,12,a.Skip(1).ToArray()).Need());
        var file=Regex.Match(cmd,@"^(fastboot flash (boot|init_boot)|adb sideload|adb install|adb push)(?: (?:@file|""([^""/\\:]+)""|([^ ""/\\:]+)))?\z");
        if(file.Success){
            var verb=file.Groups[1].Value;
            string route=verb=="adb sideload"?"ota":verb=="adb install"?"install":verb=="adb push"?"push":"image";
            string expected=file.Groups[3].Value+file.Groups[4].Value;
            return new{route=route,part=file.Groups[2].Value,expected=expected};
        }
        var restart=Regex.Match(cmd,@"^(?:adb|fastboot) reboot(?: (bootloader|recovery|fastboot|edl))?\z");
        if(restart.Success){
            var dst=restart.Groups[1].Value;
            if(dst=="edl" && tool=="fastboot")throw new InvalidOperationException("Fastboot 下进入 9008 请使用 fastboot oem edl。");
            return new{route="reboot",act=dst=="bootloader"?"loader":dst=="recovery"?"recovery":dst=="fastboot"?"fastbootd":dst=="edl"?"edl":"reboot",fast=tool=="fastboot"};
        }
        if(cmd=="fastboot oem edl")return new{route="reboot",act="edl",fast=true};
        if(cmd=="fastboot set_active a"||cmd=="fastboot set_active b")return new{route="reboot",act=cmd.EndsWith("a")?"slotA":"slotB",fast=true};
        bool valid=tool=="fastboot" && a.Length==3 && a[1]=="getvar" && (Variables.Contains(a[2]) ||
            Regex.IsMatch(a[2],@"^(has-slot|partition-size|partition-type):[a-z][a-z0-9_]{0,40}\z"));
        valid|=new[]{"fastboot oem lks","fastboot oem device-info","fastboot oem get_unlock_data",
            "adb get-state","adb shell dumpsys battery","adb shell wm size","adb shell wm density",
            "adb shell df -h /data","adb shell df -h /sdcard","adb shell uname -r","adb shell pm list packages -3",
            "adb shell cat /proc/meminfo","adb shell getenforce","adb shell uptime","adb shell dumpsys thermalservice",
            "adb logcat -d -t 100","adb logcat -d -t 300","adb logcat -d -t 500"}.Contains(cmd);
        valid|=a.Length==4 && cmd.StartsWith("adb shell getprop ",StringComparison.Ordinal) && Properties.Contains(a[3]);
        Util.Check(valid,"未收录这条指令。点「指令手册」查看支持范围，或点击「打开独立 CMD 窗口」使用完整命令行。");
        var d=phone.Target(q.Str("serial"),true,false);
        Util.Check(d.mode==q.Str("mode") && (d.Fast==(tool=="fastboot")),"设备或连接模式已变化，请重新检测。");
        if(!d.Fast&&cmd!="adb get-state")Util.Check(d.mode=="device"||d.mode=="recovery","此查询需要已授权的系统，或允许 shell 的 Recovery。");
        return Output(phone.Cmd(d,15,a.Skip(1).ToArray()).Need());
    }
    public static object InspectApps(Android phone,Map q){
        var d=phone.Target(q.Str("serial"),true,true);Android.Online(d);
        var names=phone.Cmd(d,12,"shell","pm","list","packages").Need().Split('\n')
            .Select(x=>Util.Match(x.Trim(),@"^package:([A-Za-z0-9_.]+)$")).Where(x=>x!="").ToArray();
        Util.Check(names.Length>0,"手机没有提供可用的应用列表。");
        var known=new Dictionary<string,string>{
            {"com.topjohnwu.magisk","Magisk"},{"me.weishu.kernelsu","KernelSU"},{"com.rifsxd.ksunext","KernelSU Next"},
            {"me.bmax.apatch","APatch"},{"io.github.vvb2060.magisk","Magisk Alpha"},
            {"moe.shizuku.privileged.api","Shizuku"},{"com.absinthe.libchecker","LibChecker"}
        };
        return new {serial=d.serial,product=d.product,model=d.model,abi=d.abi,android=d.release,patch=d.patch,locked=d.locked,
            kernel=Util.Clip(phone.Cmd(d,8,"shell","uname","-r").Need(),120),
            apps=known.Where(x=>names.Contains(x.Key)).Select(x=>x.Value).ToArray()};
    }
}
}
