using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
namespace Donghe {
using Map=Dictionary<string,object>;
partial class Tests {
 static void Entry(Stream z,string file,byte[] bytes){
    var h=new byte[512];
    Encoding.ASCII.GetBytes(file).CopyTo(h,0);
    Encoding.ASCII.GetBytes(Convert.ToString(bytes.Length,8).PadLeft(11,'0')).CopyTo(h,124);
    h[156]=(byte)(file.EndsWith("/")?'5':'0');
    for(int i=148;i<156;i++)h[i]=32;
    int sum=h.Sum(x=>(int)x);
    Encoding.ASCII.GetBytes(Convert.ToString(sum,8).PadLeft(6,'0')+"\0 ").CopyTo(h,148);
    z.Write(h,0,h.Length);z.Write(bytes,0,bytes.Length);
    int pad=(512-bytes.Length%512)%512;z.Write(new byte[pad],0,pad);
 }
 static MemoryStream Archive(FactoryRom pack,string extra){
    var mem=new MemoryStream();
    using(var z=new GZipStream(mem,CompressionMode.Compress,true)){
        string root=pack.sku+"_images_"+pack.v+"_16.0/";
        Entry(z,root,new byte[0]);
        Entry(z,root+"flash_all_lock.bat",new byte[]{0});
        Entry(z,root+"images/boot.img",Image(true));
        Entry(z,root+"images/init_boot.img",Image(false));
        if(extra!="")Entry(z,root+extra,Image(true));
        z.Write(new byte[1024],0,1024);
    }
    mem.Position=0;return mem;
 }
 static void RescueTests(string tmp){
    Func<string,Rom> cn=code=>Firmware.All.Single(x=>x.sku==code && x.r=="CN");
    var fake=new Fake{product="alioth",loader="demo.1"};
    var phone=new Android(fake);
    var d=phone.Target(fake.serial,true,true);
    Assert(d.product=="alioth"&&d.loader=="demo.1"&&!d.Identified&&fake.shells==0,"cold Fastboot works without shell or history");
    Assert(Firmware.All.Count(x=>Rescue.Matches(x,d))==8&&!Firmware.All.Any(x=>Rescue.Exact(x,d)),"shared Redmi code, never infer China");
    fake.adbDown=true;
    Assert(phone.List(true).Single().Fast && phone.scanWarning!="","Fastboot visible if ADB fails");
    Reject(()=>phone.Target(fake.serial,true,true),"partial enumeration cannot write");
    fake.adbDown=false;fake.os=cn("alioth").v;d=phone.Target(fake.serial,true,true);
    Assert(Firmware.All.Single(x=>Rescue.Matches(x,d))==cn("alioth"),"product and complete MI build pin region");
    fake=new Fake{product="waffle",sku="CPH2581"};
    d=new Android(fake).Target(fake.serial,true,true);
    Assert(!Rescue.Matches(cn("PJD110"),d),"OnePlus global SKU cannot map to CN");
    fake.sku="PJD110";d=new Android(fake).Target(fake.serial,true,true);
    Assert(Rescue.Matches(cn("PJD110"),d)&&!d.Identified,"OnePlus cold SKU and device match do not grant unlock");
    foreach(string id in new[]{"PGKM10","PGP110","PGZ110"}){
        var m=cn(id);
        d=new Device{product=Rescue.Product(m),mode="sideload"};
        Assert(Firmware.All.Single(x=>Rescue.Matches(x,d))==m,"OnePlus pre-device "+id);
        Rescue.SameBuild(m,m.v,d,m.v);
    }
    fake=new Fake{mode="recovery",desc=" product:fuxi model:2211133C device:fuxi",noShell=true};
    phone=new Android(fake);d=phone.Target(fake.serial,true,true);
    Assert(d.product=="fuxi"&&d.listedProduct=="fuxi"&&!d.Identified&&Rescue.Matches(cn("fuxi"),d),"restricted Recovery uses enumeration only");
    fake.mode="sideload";fake.desc="";d=phone.Target(fake.serial,true,true);
    Assert(d.product=="fuxi"&&d.remembered&&fake.shells==1,"no shell attempted in sideload");
    string path=Path.Combine(tmp,"test-fuxi.zip");
    var fl=new Flasher(phone);
    var verified=new VerifiedRom{rom=cn("fuxi")};
    using(var file=File.OpenRead(path))verified.hash=Artifact.Sha(file);
    var q=new Map{{"kind","ota"},{"serial",fake.serial},{"product","fuxi"},{"hash",verified.hash}};
    Reject(()=>fl.Prepare(q,path,verified),"unidentified OS blocks without independent original version");
    q["current"]="OS4.0.1.0.XMCEUXM";
    Reject(()=>fl.Prepare(q,path,verified),"wrong original version blocked");
    q["current"]=verified.rom.v;
    Reject(()=>fl.Prepare(q,path),"manual ZIP cannot skip recovery identity check");
    var p=fl.Prepare(q,path,verified);
    Assert(fake.writes.Count==0,"same-build rescue waits for risk confirmation");
    var no=Confirm(p);no["consent"]="no";
    Reject(()=>fl.Execute(no),"rescue declined");
    p=fl.Prepare(q,path,verified);
    fl.Execute(Confirm(p));
    Assert(fake.writes.Single().EndsWith("sideload "+path),"no system authorization, confirmed same-build recovery");
    Assert(phone.Target(fake.serial,true,true).product=="","consumed OTA cannot reuse old rescue identity");
    fake.desc=" product:fuxi model:2211133C device:fuxi";
    fake.mode="recovery";fake.noShell=false;
    fake.props="[ro.product.device]: [fuxi]\n[ro.product.model]: [2211133C]\n[ro.product.name]: [fuxi]\n[ro.product.manufacturer]: [Xiaomi]\n[ro.build.version.incremental]: [OS3.0.2.0.WMCCNXM]\n[ro.build.version.security_patch]: [2026-06-01]\n[ro.build.date.utc]: [1750000000]\n[ro.build.fingerprint]: [Xiaomi/fuxi/fuxi:16/TEST/OS3.0.2.0.WMCCNXM:user/release-keys]";
    phone=new Android(fake);fl=new Flasher(phone);
    d=phone.Target(fake.serial,true,true);
    Assert(d.recoveryIdentity&&!d.adbIdentity&&Rescue.Exact(verified.rom,d),"fresh Recovery fingerprint authorizes OTA checks only");
    fake.mode="sideload";fake.desc="";q.Remove("current");p=fl.Prepare(q,path,verified);fl.Execute(Confirm(p));
    Assert(fake.writes.Count==2,"Recovery to Sideload verified update without system ADB");
    fake.mode="recovery";d=phone.Target(fake.serial,true,true);fake.mode="sideload";
    p=fl.Prepare(q,path,verified);fake.desc=" product:fuxi_global device:fuxi";
    Reject(()=>fl.Execute(Confirm(p)),"Sideload conflicting branch after preflight");
    fake.mode="recovery";fake.desc=" device:marble";d=phone.Target(fake.serial,true,true);
    Assert(d.conflict&&!d.Identified&&!Rescue.Matches(verified.rom,d),"foreign product enumeration rejected");
    fake.mode="sideload";fake.desc="";d=phone.Target(fake.serial,true,true);
    Assert(d.product==""&&!d.Identified,"conflict clears stale session identity");
    fake.desc=" device:fuxi product:fuxi model:2211133C";
    d=new Android(fake).Target(fake.serial,true,true);
    Assert(d.product=="fuxi"&&!d.remembered&&Rescue.Matches(verified.rom,d),"first connection in descriptive sideload");
    var port=ServicePort.Parse(@"USB\VID_05C6&PID_9008\PRIVATE","QDLoader (COM12)","0");
    Assert(port.family=="qcom" && port.port=="COM12" && !Util.Json(port).Contains("PRIVATE"),"9008 parser strips device serial");
    Assert(ServicePort.Parse(@"USB\VID_0E8D&PID_2000\A","","28").driver=="缺少驱动" &&
        ServicePort.Parse(@"USB\VID_0E8D&PID_0003\B","","0").family=="mtk","MTK ports and missing driver");
    Assert(ServicePort.Parse(@"USB\VID_0E8D&PID_2001\X","9008","0")==null && ServicePort.Parse(@"USB\VID_05C6&PID_90080\X","9008","0")==null,"ignore unrelated ports");
    var pack=FactoryRom.For(cn("fuxi"));
    Assert(FactoryRom.All.Count==1286&&Firmware.All.Count(x=>FactoryRom.For(x)!=null)==1286,"factory index restricted to verified branches");
    Assert(pack.v!=cn("fuxi").v && !pack.Allowed(cn("alioth")),"OTA and Fastboot versions stay independent");
    foreach(string code in new[]{"fuxi","alioth","duchamp","houji","marble"}){
        var sample="deps/"+code+".tgz.head";if(!File.Exists(sample))continue;
        using(var f=File.OpenRead(sample))Assert(FactoryRom.For(cn(code)).Header(f).StartsWith(code+"_images_"),"real gzip header "+code);
    }
    using(var mem=Archive(pack,"")){
        Reject(()=>pack.CheckDigest(mem),"factory download integrity failure");
        mem.Position=0;Reject(()=>FactoryRom.For(cn("alioth")).Header(mem),"cross-product archive rejected");
        mem.Position=0;Reject(()=>pack.Images(mem,tmp,()=>true,t=>{}),"cancel before extraction");
        mem.Position=0;
        var images=pack.Images(mem,tmp,()=>false,t=>{});
        Assert(images.Count==2 && !File.Exists(Path.Combine(tmp,"flash_all_lock.bat")),"only boot and init_boot extracted");
        var image=images.Single(x=>x.part=="boot");image.rom=cn("fuxi");
        fake=new Fake{product="fuxi",unlocked="yes",loader="fresh"};
        phone=new Android(fake);fl=new Flasher(phone);
        q=new Map{{"serial",fake.serial},{"kind","restore"},{"hash",image.info.hash},{"product","fuxi"},{"part","boot"}};
        Reject(()=>fl.Prepare(q,image.path,null,image),"missing stock build rejected");
        q["current"]=cn("fuxi").v;
        Reject(()=>fl.Prepare(q,image.path,null,image),"wrong factory version rejected");
        q["current"]=pack.v;fake.unlocked="no";
        Reject(()=>fl.Prepare(q,image.path,null,image),"locked Fastboot rejects stock repair");
        fake.unlocked="yes";p=fl.Prepare(q,image.path,null,image);
        fake.loader="changed";Reject(()=>fl.Execute(Confirm(p)),"BL version changed after confirmation");
        p=fl.Prepare(q,image.path,null,image);
        Assert(!fake.writes.Any()&&p.build.Contains(pack.v),"no writes before final stock consent");
        fl.Execute(Confirm(p));
        Assert(fake.writes.Single().EndsWith("--slot=a flash boot "+image.path),"confirmed same-build stock repair targets current slot only");
    }
    foreach(string name in new[]{"images/boot.img","../evil.img"}){
        var folder=Path.Combine(tmp,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        using(var mem=Archive(pack,name))Reject(()=>pack.Images(mem,folder,()=>false,t=>{}),"reject duplicate or unsafe TAR "+name);
    }
 }
}
}
