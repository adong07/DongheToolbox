using System;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
namespace Donghe {
using Map=Dictionary<string,object>;
partial class Tests {
 static void DeskTests(string tmp){
    var fake=new Fake();var android=new Android(fake);
    Assert(ConsoleDesk.PatchName("kernelsu_patched_123.img","ksu")&&ConsoleDesk.PatchName("apatch_123.img","apatch")
        &&ConsoleDesk.PatchName("magisk_patched-5.img","alpha")&&!ConsoleDesk.PatchName("../secret.img","ksu")&&
        !ConsoleDesk.PatchName("apatch_123.img","magisk"),"manager-specific filename check");
    var apath=Path.Combine(tmp,"apatch_test.img");File.WriteAllBytes(apath,Image(false));fake.unlocked="yes";
    var flash=new Flasher(android);
    Reject(()=>flash.Prepare(new Map{{"serial",fake.serial},{"kind","root"},{"manager","apatch"},{"product",fake.product},{"part","init_boot"},{"hash",Artifact.Sha(new MemoryStream(Image(false)))}},apath),"APatch cannot target init_boot");
    fake.unlocked="no";
    Func<string,string> cmd=line=>Util.Json(ConsoleDesk.Run(android,new Map{{"serial",fake.serial},{"mode",fake.mode},{"line",line}}));
    Assert(cmd("fastboot getvar product").Contains("panther"),"console USB-targeted variable");
    Assert(cmd("fastboot getvar partition-size:boot_a").Contains(fake.capacity),"console partition query");
    Assert(cmd("fastboot flash boot boot.img").Contains("\"image\"")&&cmd("fastboot flash init_boot @file").Contains("\"init_boot\""),"manual flash routed to preflight");
    Assert(cmd("adb sideload \"full OTA.zip\"").Contains("full OTA.zip"),"quoted sideload filename");
    Assert(cmd("adb reboot recovery").Contains("recovery")&&cmd("adb install @file").Contains("install"),"redirect state changes for consent");
    Assert(cmd("fastboot oem lks").Contains("lks = 1")&&cmd("fastboot oem device-info").Contains("Device unlocked: false"),"console MTK/QCOM BL status queries");
    Assert(cmd("fastboot oem get_unlock_data").Contains("3A451234567890AB"),"console Motorola unlock data query");
    Assert(cmd("fastboot set_active b").Contains("slotB")&&cmd("fastboot oem edl").Contains("\"edl\""),"console slot switch and EDL require confirmation");
    Assert(ConsoleDesk.ParseMotoUnlockData("(bootloader) 3A451234567890AB#5A59\n(bootloader) 3232#11223344")=="3A451234567890AB#5A593232#11223344","Motorola unlock data parser");
    var ptFake=Path.Combine(tmp,"fake-pt");Directory.CreateDirectory(ptFake);
    File.WriteAllText(Path.Combine(ptFake,"adb.exe"),"");File.WriteAllText(Path.Combine(ptFake,"fastboot.exe"),"");
    var cmdScript=ConsoleDesk.StandaloneScript(ptFake);
    Assert(cmdScript.Contains("adb devices")&&cmdScript.Contains("fastboot oem lks")&&cmdScript.Contains("fastboot oem device-info")&&cmdScript.Contains("[命令]")&&cmdScript.Contains("\r\n"),"standalone CMD script matches reference layout");
    var lenovoFake=new Fake{brand="Lenovo",model="TB320FC",product="y700",unlocked="no",allow="0"};
    var lenovoPhone=new Android(lenovoFake);var lenovoFlash=new Flasher(lenovoPhone);
    var snImg=Path.Combine(tmp,"sn.img");var snBytes=new byte[256];for(int i=0;i<snBytes.Length;i++)snBytes[i]=(byte)(i+1);File.WriteAllBytes(snImg,snBytes);
    var snHash=Artifact.Sha(new MemoryStream(snBytes));
    var lq=new Map{{"serial",lenovoFake.serial},{"kind","unlock"},{"unlockBrand","lenovo"},{"product","y700"},{"hash",snHash}};
    var lp=lenovoFlash.Prepare(lq,snImg);
    Assert(lp.command.Contains("flash unlock")&&lp.command.Contains("oem unlock-go")&&lenovoFake.writes.Count==0,"Lenovo official sn.img preflight");
    lenovoFlash.Execute(Confirm(lp));
    Assert(lenovoFake.writes.Count==2&&lenovoFake.writes[0].EndsWith("flash unlock "+snImg)&&lenovoFake.writes[1].EndsWith("oem unlock-go"),"Lenovo official two-step unlock");
    var motoFake=new Fake{brand="motorola",model="XT2301-5",product="rtwo",unlocked="no",allow="0"};
    var motoPhone=new Android(motoFake);var motoFlash=new Flasher(motoPhone);
    var mq=new Map{{"serial",motoFake.serial},{"kind","unlock"},{"unlockBrand","moto"},{"product","rtwo"},{"motoKey","BAD"}};
    Reject(()=>motoFlash.Prepare(mq,null),"Motorola invalid unlock key rejected");
    mq["motoKey"]="ABCD1234EFGH5678IJKL";
    var mp=motoFlash.Prepare(mq,null);motoFlash.Execute(Confirm(mp));
    Assert(motoFake.writes.Single().EndsWith("oem unlock ABCD1234EFGH5678IJKL"),"Motorola official key unlock");
    var oemFake=new Fake{brand="nubia",model="NX729J",product="nx729j",unlocked="no",allow="0"};
    var oemFlash=new Flasher(new Android(oemFake));
    var oq=new Map{{"serial",oemFake.serial},{"kind","unlock"},{"unlockBrand","oem"},{"product","nx729j"}};
    Reject(()=>oemFlash.Prepare(oq,null),"domestic OEM unlock blocked when ability=0");
    oemFake.allow="1";var op=oemFlash.Prepare(oq,null);oemFlash.Execute(Confirm(op));
    Assert(oemFake.writes.Single().EndsWith("flashing unlock"),"domestic OEM unlock allowed when device permits");
    var spd=ServicePort.Parse(@"USB\VID_1782&PID_4D00\TEST","SPRD U2S Diag (COM7)","0");
    Assert(spd!=null&&spd.family=="unisoc"&&spd.port=="COM7","Unisoc SPD port detection");
    // DeepExtract parsers & classifiers
    var xmlFile=Path.Combine(tmp,"rawprogram0.xml");
    File.WriteAllText(xmlFile,"<?xml version=\"1.0\"?><data><program SECTOR_SIZE_IN_BYTES=\"4096\" physical_partition_number=\"0\" label=\"modemst1\" start_sector=\"10\" num_partition_sectors=\"512\" filename=\"modemst1.bin\"/><program SECTOR_SIZE_IN_BYTES=\"4096\" physical_partition_number=\"4\" label=\"boot_a\" start_sector=\"100\" num_partition_sectors=\"24576\" filename=\"boot.img\"/><program SECTOR_SIZE_IN_BYTES=\"4096\" physical_partition_number=\"0\" label=\"userdata\" start_sector=\"50000\" num_partition_sectors=\"1000000\" filename=\"userdata.img\"/></data>");
    var xRows=DeepExtract.ParseRawProgramXml(xmlFile);
    Assert(xRows.Length==3 && xRows[0].critical && xRows[1].boot && xRows[1].lun=="4" && xRows[2].huge,"rawprogram XML parser & partition classifier");
    var eRows=DeepExtract.ParseEdlGpt("14:55:06.298 [INFO] --- Partitions LUN 4 ---\n14:55:06.299 [INFO]   Name: boot_a\n14:55:06.299 [INFO]     Type: 77036CD4-03D5-42BB-8ED1-37E5A88BAA34\n14:55:06.299 [INFO]     UID:  11111111-2222-3333-4444-555555555555\n14:55:06.299 [INFO]     LBA:  256-24831 (Size: 96.00 MiB)\n14:55:06.300 [INFO]   Name: modemst1\n14:55:06.300 [INFO]     Type: AAAAAAAA-BBBB-CCCC-DDDD-EEEEEEEEEEEE\n14:55:06.300 [INFO]     UID:  11111111-2222-3333-4444-555555555556\n14:55:06.300 [INFO]     LBA:  28672-29183 (Size: 2.00 MiB)\n");
    Assert(eRows.Length==2 && eRows[0].lun=="4" && eRows[0].name=="boot_a" && eRows[0].start=="256" && eRows[0].sectors=="24576" && eRows[0].boot && eRows[1].name=="modemst1" && eRows[1].critical,"edl-ng timestamped PrintGptCommand multi-line parser");
    var mRows=DeepExtract.ParseMtkGpt("Antumbra ✦ Partition Table:\nAntumbra ✦ Name: nvram Addr: 0x0000000000008000 Size: 0x0000000004000000 (64 MiB) Section: UFS-LUA2\nAntumbra ✦ Name: init_boot_a Addr: 0x0000000004008000 Size: 0x0000000000800000 (8 MiB) Section: UFS-LUA2\n");
    Assert(mRows.Length==2 && mRows[0].name=="nvram" && mRows[0].lun=="UFS-LUA2" && mRows[0].critical && mRows[1].name=="init_boot_a" && mRows[1].boot,"antumbra pgpt exact output parser");
    if(File.Exists(@"deps\resources\qc_edl.zip")){
        var qcPack=DeepExtract.ParsePackZip(@"deps\resources\qc_edl.zip");
        Assert(qcPack.Count>400 && qcPack.Any(x=>x.brand=="小米红米") && qcPack.Any(x=>x.brand.Contains("联想")),"real Qualcomm resource pack parsed");
    }
    if(File.Exists(@"deps\resources\mtk_edl.zip")){
        var mtkPack=DeepExtract.ParsePackZip(@"deps\resources\mtk_edl.zip");
        Assert(mtkPack.Count>50 && mtkPack.Any(x=>x.da1.Contains("MT6893")),"real MTK resource pack parsed");
    }
    var aRows=DeepExtract.ParseAdbShellPartitions("lrwxrwxrwx 1 root root 16 boot_a -> /dev/block/sda12\nlrwxrwxrwx 1 root root 16 modemst1 -> /dev/block/sdf1\nlrwxrwxrwx 1 root root 16 userdata -> /dev/block/sda99\n","8 12 98304 sda12\n8 81 2048 sdf1\n8 99 67108864 sda99\n");
    Assert(aRows.Length==3 && aRows.Any(x=>x.name=="boot_a"&&x.sizeBytes==98304L*1024&&x.boot) && aRows.Any(x=>x.name=="modemst1"&&x.critical) && aRows.Any(x=>x.name=="userdata"&&x.huge),"ADB shell by-name and /proc/partitions parser");
    // Regression: ensure ADB Shell root scan & dd command contain ZERO double quotes for Bridge.Arg
    var rootFake=new Fake{mode="device"};
    var scanRes=Util.Json(DeepExtract.AdbShellScan(new Android(rootFake),rootFake.serial));
    Assert(scanRes.Contains("\"su_c\"")&&scanRes.Contains("boot_a")&&scanRes.Contains("persist"),"ADB shell root scan passes Bridge.Arg safely");
    foreach(string rm in new[]{"direct","su_c","su_0"})Assert(Bridge.Arg(DeepExtract.BuildAdbDdCmd(rm,"/dev/block/sda12")).Contains("sda12"),"ADB dd command safe for Bridge.Arg "+rm);
    foreach(var line in new[]{"cmd /c echo","adb shell getprop ro.product.model & whoami","adb devices\nadb reboot","fastboot -s OTHER getvar product","adb shell su","fastboot erase userdata","fastboot flash boot ..\\foo","adb shell getprop ro.serialno","adb reboot\n","adb shell pm list packages -3 | more","fastboot flash lk @file"})
        Reject(()=>cmd(line),"console rejects unsupported input");
    fake.extra="USB2 unauthorized";Reject(()=>cmd("fastboot getvar product"),"console multi-device protection");
    fake.extra="";fake.mode="device";Assert(cmd("adb shell dumpsys battery").Contains("87")&&fake.writes.Count==0,"only read queries ran");
    var env=Util.Json(ConsoleDesk.InspectApps(android,new Map{{"serial",fake.serial}}));
    Assert(env.Contains("Magisk")&&env.Contains("KernelSU")&&!env.Contains("personal"),"environment filters installed packages");
    Assert(Bundle.All.Length==12&&Bundle.All.Select(b=>b.id).Distinct().Count()==12,"embedded pinned tools list");
    Reject(()=>Bundle.Pick("anything"),"no unknown download");
    Assert(Bundle.ReleaseHost(new Uri("https://release-assets.githubusercontent.com/a"))&&!Bundle.ReleaseHost(new Uri("https://release-assets.githubusercontent.com.attacker.invalid/a"))
        && !Bundle.ReleaseHost(new Uri("http://objects.githubusercontent.com/x")),"release redirect hosts");
    Reject(()=>Bundle.Pick("ksu").Verify(new MemoryStream(new byte[8])),"damaged APK blocked");
    Assert(ToolHub.DriverStatus(259).Contains("没有匹配")&&ToolHub.DriverStatus(3010).Contains("重启"),"driver status treatment");
    Reject(()=>ToolHub.DriverStatus(5),"driver failure not success");
    foreach(var b in Bundle.All){
        var item=Bundle.Pick(b.id);string path=Path.Combine("deps",item.id=="miusb"?"miunlock.zip":item.FileName);
        if(!File.Exists(path))continue;
        using(var stream=File.OpenRead(path)){
            item.Verify(stream);Assert(true,"real package SHA-256 and structure "+item.id);
            if(item.kind=="apk")continue;
            string exe=item.Extract(stream,tmp);
            if(item.kind=="driver"){
                var pi=ToolHub.DriverInfo(exe);
                Assert(pi.Verb=="runas"&&pi.FileName==Path.Combine(Environment.SystemDirectory,"pnputil.exe")&&pi.Arguments.StartsWith("/add-driver ")&&pi.Arguments.EndsWith(" /install")&&
                  Directory.GetFiles(Path.GetDirectoryName(exe),"*.cat").Length==2&&!Directory.GetFiles(Path.GetDirectoryName(exe),"*.exe").Any(),"driver extract and dry run only "+item.id);
            }else if(item.kind=="tool"){
                Assert(File.Exists(exe),"tool verified and extracted "+item.id);
                string flag=item.id=="payloaddumper"?"-h":"--help";
                var start=new ProcessStartInfo(exe,flag){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe),CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                using(var p=Process.Start(start)){
                    string help=p.StandardOutput.ReadToEnd()+p.StandardError.ReadToEnd();p.WaitForExit();
                    if(item.id=="payloaddumper")Assert(help.Contains("partitions")&&help.Contains("output"),"verified payload-dumper-go executable help");
                    else if(item.id=="edlng")Assert(help.Contains("printgpt")&&help.Contains("dump-rawprogram"),"verified edl-ng executable help");
                    else Assert(help.Contains("pgpt")&&help.Contains("read-all"),"verified antumbra executable help");
                }
            }else{
                var dev=new Device{mode="device",serial="DEV-123"};
                var pi=ToolHub.MirrorStart(exe,tmp,dev,new Map{{"scale","1600"}},"");
                Assert(pi.Arguments.Contains("--no-audio")&&pi.Arguments.Contains("--no-control")&&!pi.Arguments.Contains("--record")&&pi.Arguments.Contains("--serial=DEV-123"),"scrcpy defaults");
                var rec=ToolHub.MirrorStart(exe,tmp,dev,new Map{{"scale","1024"},{"control","yes"}},Path.Combine(tmp,"test path.mkv"));
                Assert(rec.Arguments.Contains("--record=\"")&&!rec.Arguments.Contains("--no-control"),"scrcpy recording and control explicitly selected");
                Reject(()=>ToolHub.MirrorStart(exe,tmp,dev,new Map{{"scale","1024 --other"}},""),"reject injected mirror flags");
                Assert(!Directory.GetFiles(Path.GetDirectoryName(exe),"*.bat").Any(),"no upstream script extraction");
                var start=new ProcessStartInfo(exe,"--version"){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe),CreateNoWindow=true,RedirectStandardOutput=true};
                using(var p=Process.Start(start)){
                    string version=p.StandardOutput.ReadToEnd();p.WaitForExit();
                    Assert(p.ExitCode==0 && version.Contains("scrcpy "+item.v),"verified scrcpy executable version only");
                }
            }
        }
    }
 }
 static void HubOnline(bool all){
    System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
    var tmp=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"network-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
    foreach(string id in all?Bundle.All.Select(x=>x.id).ToArray():new[]{"shizuku","googleusb"}){
        var b=Bundle.Pick(id);var f=Path.Combine(tmp,b.FileName);
        try{b.Fetch(f,x=>{},()=>false);using(var s=File.OpenRead(f))b.Verify(s);Console.WriteLine("PASS "+id+" direct download and verification");}
        catch(Exception e){Console.WriteLine("FAIL "+id+" "+e.Message);Environment.ExitCode=1;}
    }
 }
}
}
