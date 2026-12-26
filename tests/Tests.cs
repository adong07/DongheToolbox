using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Text;
namespace Donghe {
using Map=Dictionary<string,object>;
class Fake : IBridge {
    public string sku="",os="",loader="",desc="",props=null;
    public bool noShell=false,adbDown=false;
    public int shells;
    public string model="Pixel 7",brand="Google",variant="panther";
    public string serial="TEST-12345",mode="fastboot",product="panther",slot="a",unlocked="no",allow="1",userspace="no",capacity="0x00800000",extra="";
    public List<string> writes=new List<string>();
    public Result Run(string tool,int seconds,params string[] args){
        string cmd=String.Join(" ",args);
        if(cmd=="devices -l" && adbDown)throw new InvalidOperationException("adb unavailable");
        if(cmd=="devices -l")return Ok("List of devices attached\n"+(mode=="fastboot"?"":serial+"\t"+mode+(mode=="device"?" product:panther device:panther model:Pixel_7":desc)+" transport_id:1")+"\n"+extra);
        if(cmd=="devices")return Ok(mode=="fastboot"?serial+" fastboot":"");
        if(args[0]!="-s"||args[1]!=serial)throw new Exception("bad routing");
        if(args[2]=="getvar"){
            var key=args[3];
            if(key=="sku"||key=="version-os"||key=="version-bootloader")return Ok(key+": "+(key=="sku"?sku:key=="version-os"?os:loader));
            var value=key=="product"?product:key=="current-slot"?slot:key=="unlocked"?unlocked:key=="is-userspace"?userspace:key.StartsWith("partition-size:")?capacity:key.StartsWith("has-slot:")?"yes":"";
            return Ok("(bootloader) "+key+": "+value+"\nFinished. Total time: 0.001s");
        }
        if(cmd.EndsWith("flashing get_unlock_ability"))return Ok("(bootloader) get_unlock_ability: "+allow+"\nOKAY");
        if(cmd.EndsWith("shell getprop")){
            shells++;
            if(noShell)return new Result{code=1};
            if(props!=null)return Ok(props);
        }
        if(cmd.EndsWith("shell getprop"))return Ok("[ro.product.device]: ["+product+"]\n[ro.product.model]: ["+model+"]\n[ro.product.manufacturer]: ["+brand+"]\n[ro.product.name]: ["+variant+"]\n[ro.build.version.incremental]: [OS3.0.2.0.WMCCNXM]\n[ro.build.version.security_patch]: [2023-01-01]\n[ro.build.date.utc]: [100]\n[ro.build.version.release]: [15]\n[ro.boot.slot_suffix]: [_a]");
        if(cmd.EndsWith("reboot bootloader")){mode="fastboot";return Ok("ok");}
        if(cmd.EndsWith("shell dumpsys battery"))return Ok("  level: 87");
        if(cmd.EndsWith("shell pm list packages"))return Ok("package:com.topjohnwu.magisk\npackage:me.weishu.kernelsu\npackage:com.personal.private");
        if(cmd.EndsWith("shell uname -r"))return Ok("6.1.0-sample");
        if(cmd.EndsWith("oem lks"))return Ok("(bootloader) lks = 1\nOKAY");
        if(cmd.EndsWith("oem device-info"))return Ok("(bootloader) Device unlocked: false\nOKAY");
        if(cmd.EndsWith("oem get_unlock_data"))return Ok("(bootloader) 3A451234567890AB#5A593232\n(bootloader) 333435363738#1122334455667788\nOKAY");
        if(cmd.EndsWith("shell su -c id"))return Ok("uid=0(root) gid=0(root)");
        if(cmd.EndsWith("shell id"))return Ok("uid=2000(shell) gid=2000(shell)");
        if(cmd.Contains("ls -la"))return Ok("lrwxrwxrwx 1 root root 16 boot_a -> /dev/block/sda12\nlrwxrwxrwx 1 root root 16 persist -> /dev/block/sda5\n");
        if(cmd.Contains("/proc/partitions"))return Ok("8 12 98304 sda12\n8 5 32768 sda5\n");
        if(seconds!=0)throw new Exception("Unexpected command: "+cmd);
        writes.Add(tool+" "+cmd);return Ok("OKAY");
    }
    Result Ok(string v){return new Result{output=v};}
}
partial class Tests {
 static int count;
 static void Assert(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+ ++count+" "+label);}
 static void Reject(Action action,string label) {
    try{action();}catch(InvalidOperationException){Assert(true,label);return;}
    throw new Exception("Expected rejection "+label);
 }
 static Map Confirm(Plan p){return new Map{{"token",p.token},{"phrase",p.phrase},{"consent","yes"}};}
 static void LocalApi(bool list,object reply){
    var listener=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);
    listener.Start();
    var query=new Map{{"url","http://127.0.0.1:"+((System.Net.IPEndPoint)listener.LocalEndpoint).Port+"/v1"},{"model","sample"},{"phone","Pixel 7"},{"symptom","update"},{"serial","NEVER_SENT"},{"file","NEVER_SENT"}};
    var server=System.Threading.Tasks.Task.Run(()=>{
        using(var sock=listener.AcceptTcpClient())
        using(var stream=sock.GetStream()){
            stream.ReadTimeout=6000;
            var hdr=new StringBuilder();int next;
            while((next=stream.ReadByte())>=0 && hdr.Length<8192){
                hdr.Append((char)next);if(hdr.ToString().EndsWith("\r\n\r\n"))break;
            }
            int length;Int32.TryParse(Util.Match(hdr.ToString(),@"Content-Length: (\d+)"),out length);
            if(hdr.ToString().Contains("100-continue")){
                var interim=Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");stream.Write(interim,0,interim.Length);
            }
            var request=new byte[length];int got=0;
            while(got<length){var n=stream.Read(request,got,length-got);if(n==0)break;got+=n;}
            byte[] body=Encoding.UTF8.GetBytes(Util.Json(reply));
            var header=Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: "+body.Length+"\r\nConnection: close\r\n\r\n");
            stream.Write(header,0,header.Length);stream.Write(body,0,body.Length);
            return hdr.ToString()+Encoding.UTF8.GetString(request);
        }
    });
    try{
        var result=Util.Json(Network.Chat(query,list));var request=server.GetAwaiter().GetResult();
        Assert(request.StartsWith(list?"GET /v1/models ":"POST /v1/chat/completions ")&&!request.Contains("NEVER_SENT")&&
            (list?result.Contains("example"):request.Contains("Pixel 7")&&result.Contains("result")),"loopback model request, no serial or file "+(list?"GET":"POST"));
    }finally{listener.Stop();}
 }
 static byte[] Image(bool kernel){
    byte[] img=new byte[16384];Encoding.ASCII.GetBytes("ANDROID!").CopyTo(img,0);
    BitConverter.GetBytes(kernel?4096:0).CopyTo(img,8);BitConverter.GetBytes(4096).CopyTo(img,12);
    BitConverter.GetBytes(1584).CopyTo(img,20);BitConverter.GetBytes(4).CopyTo(img,40);
    return img;
 }
 static void Zip(string file,string product,string extra){
    using(var f=File.Create(file))using(var z=new ZipArchive(f,ZipArchiveMode.Create)){
        using(var writer=new StreamWriter(z.CreateEntry("META-INF/com/android/metadata").Open()))writer.Write("ota-type=AB\npre-device="+product+"\npost-build=google/"+product+"/"+product+":15/TEST/release\npost-timestamp=200\n"+extra);
        using(var writer=new StreamWriter(z.CreateEntry("payload.bin").Open()))writer.Write("FAKE");
        z.CreateEntry("payload_properties.txt");
    }
 }
 static void DomesticTests(string tmp){
    var fake=new Fake{brand="OnePlus",model="PJD110",product="waffle",variant="PJD110",mode="device"};
    var phone=new Android(fake);
    var fl=new Flasher(phone);
    var q=new Map{{"serial",fake.serial},{"family","op"},{"sku","PJD110"},{"yes","yes"},{"product","waffle"},{"kind","unlock"},{"opSku","PJD110"}};
    var d=Domestic.Boot(phone,q,x=>{});
    Assert(d.adbIdentity && d.Fast && fake.writes.Count==0,"OnePlus automatic bootloader transition only");
    var plan=fl.Prepare(q,null);
    Assert(plan.command.EndsWith("flashing unlock"),"OnePlus 12 exact SKU");
    fake.allow="0";Reject(()=>fl.Execute(Confirm(plan)),"OnePlus OEM revoked after confirmation");
    fake.allow="1";plan=fl.Prepare(q,null);fl.Execute(Confirm(plan));
    Assert(fake.writes.Count==1 && fake.writes[0]==plan.command,"simulated approved OnePlus request");
    q["opSku"]="CPH2581";Reject(()=>fl.Prepare(q,null),"OnePlus different SKU");
    q["opSku"]="PJD110";Reject(()=>new Flasher(new Android(fake)).Prepare(q,null),"OnePlus no ADB identity");
    fake.mode="device";fake.brand="Redmi";phone.Inspect(phone.List().Single());fake.mode="fastboot";
    Reject(()=>fl.Prepare(q,null),"OnePlus wrong brand");
    fake.mode="device";fake.brand="OnePlus";fake.model="GM1915";fake.product="guacamole";
    phone.Inspect(phone.List().Single());fake.mode="fastboot";q["product"]=fake.product;q["opSku"]=fake.model;
    Reject(()=>fl.Prepare(q,null),"carrier variant not allowed");
    fake.mode="device";fake.model="GM1910";q["opSku"]=fake.model;phone.Inspect(phone.List().Single());fake.mode="fastboot";
    plan=fl.Prepare(q,null);fl.Execute(Confirm(plan));Assert(fake.writes.Last().EndsWith("oem unlock"),"explicit legacy route only");
    Assert(Firmware.All.Length==1329 && Firmware.All.All(x=>x.u==""||x.Allowed()),"allowlisted embedded index");
    Assert(Firmware.All.Count(x=>x.o=="op"&&x.Allowed())==3,"only published OnePlus direct packages");
    Assert(Firmware.All.Where(x=>x.o=="op"&&x.sku=="PJD110").All(x=>!x.Allowed()),"restricted ColorOS stays manual");
    Assert(!new Rom{o="mi",c="fuxi",sku="fuxi",r="CN",v="OS4.0.2.0.XMCCNXM",u="https://example.org/OS4.0.2.0.XMCCNXM/test.zip"}.Allowed(),"non vendor download rejected");
    var cn=Firmware.All.Single(x=>x.c=="fuxi"&&x.r=="CN");
    var actual=new Device{serial="TEST-12345",model="2211133C",variant="fuxi",brand="Xiaomi",product="fuxi",adbIdentity=true,patch="2025-02-01",stamp="10",region="CN"};
    cn.CheckDevice(actual);Assert(true,"China firmware exact match");
    actual.region="";Reject(()=>cn.CheckDevice(actual),"unverified device region rejected");actual.region="CN";
    var wrong=new Artifact{type="ota",product="fuxi",stamp="11",build="Xiaomi/fuxi/fuxi:17/CP2A/OS4.0.3.0.XMCCNXM:user/release-keys"};
    Reject(()=>cn.CheckPackage(wrong),"unexpected public version rejected");
    wrong.build="Xiaomi/fuxi/fuxi:17/CP2A/unknown:user/release-keys";
    Reject(()=>cn.CheckPackage(wrong),"unknown OTA region rejected");
    Assert(Rom.MiRegion("17OS4.0.261123.204402853.QCPECN.S")=="CN","alternate region format");
    actual.region="EU";Reject(()=>cn.CheckDevice(actual),"cross-region flash rejected");actual.region="CN";
    actual.variant="fuxi_global";Reject(()=>cn.CheckDevice(actual),"foreign SKU rejected");actual.variant="fuxi";
    Reject(()=>Firmware.Prefix(Encoding.UTF8.GetBytes(new string(' ',400))),"JSON instead of archive rejected");
    Reject(()=>Domestic.ExtractMi(new MemoryStream(new byte[10]),tmp),"unknown Mi Unlock binary rejected");
    var local=Path.Combine(tmp,"test-fuxi.zip");
    using(var target=File.Create(local))using(var z=new ZipArchive(target,ZipArchiveMode.Create)){
        using(var writer=new StreamWriter(z.CreateEntry("META-INF/com/android/metadata").Open()))
            writer.Write("ota-type=AB\npre-device=fuxi\npost-build=Xiaomi/fuxi/fuxi:17/CP2A/OS4.0.2.0.XMCCNXM:user/release-keys\npost-security-patch-level=2026-11-01\npost-timestamp=1796310496\n");
        using(var writer=new StreamWriter(z.CreateEntry("payload.bin").Open()))writer.Write("fake");
        z.CreateEntry("payload_properties.txt");
    }
    var sample=new Fake{mode="device",brand="Xiaomi",model="2211133C",product="fuxi",variant="fuxi"};
    var adb=new Android(sample);adb.Inspect(adb.List().Single());sample.mode="sideload";
    var executor=new Flasher(adb);
    var trusted=new VerifiedRom{rom=cn};using(var fs=File.OpenRead(local))trusted.hash=Artifact.Sha(fs);
    var fields=new Map{{"kind","ota"},{"product","fuxi"},{"serial",sample.serial},{"hash",trusted.hash}};
    var request=executor.Prepare(fields,local,trusted);Assert(sample.writes.Count==0,"domestic OTA is read only until confirmation");
    executor.Execute(Confirm(request));Assert(sample.writes.Single().EndsWith("sideload "+local),"verified Xiaomi Sideload simulation");
    sample.mode="device";adb.Inspect(adb.List().Single());sample.mode="sideload";
    trusted.hash="different";
    Reject(()=>executor.Prepare(fields,local,trusted),"download changed before OTA");
    trusted.hash=(string)fields["hash"];trusted.rom=Firmware.All.Single(x=>x.sku=="fuxi_global"&&x.r=="MI");
    Reject(()=>executor.Prepare(fields,local,trusted),"cross-branch OTA blocked in Sideload");
    foreach(string path in Directory.Exists("deps")?Directory.GetFiles("deps","*.head"):new string[0]){
        string code=Path.GetFileNameWithoutExtension(path);
        if(!new[]{"alioth","duchamp","fuxi","houji","marble","PGKM10","PGP110","PGZ110"}.Contains(code))continue;
        var art=Firmware.Prefix(File.ReadAllBytes(path));
        var rom=Firmware.All.Single(x=>x.r=="CN" && x.sku==code);
        rom.CheckPackage(art);Assert(true,"vendor metadata "+code);
        if(code=="fuxi"){
            var att=new VerifiedRom{rom=rom,hash="test"};art.hash="test";att.Check(actual,art);
            actual.stamp="9999999999";Reject(()=>att.Check(actual,art),"downgrade blocked on verified download");
        }
    }
    using(var mem=new MemoryStream()){
        var data=Encoding.ASCII.GetBytes("synthetic test payload");
        using(var z=new ZipArchive(mem,ZipArchiveMode.Create,true)){
            using(var s=z.CreateEntry("payload.bin",CompressionLevel.NoCompression).Open())s.Write(data,0,data.Length);
            using(var h=System.Security.Cryptography.SHA256.Create())
            using(var t=new StreamWriter(z.CreateEntry("payload_properties.txt").Open()))
                t.Write("FILE_HASH="+Convert.ToBase64String(h.ComputeHash(data))+"\nFILE_SIZE="+data.Length+"\n");
        }
        Firmware.VerifyPayload(mem);Assert(true,"payload integrity");
        var bytes=mem.ToArray();int at=Encoding.ASCII.GetString(bytes).IndexOf("synthetic test payload",StringComparison.Ordinal);
        if(at>=0){bytes[at]^=1;Reject(()=>Firmware.VerifyPayload(new MemoryStream(bytes)),"payload tamper");}
    }
    if(File.Exists("deps/miunlock.zip") && Environment.GetEnvironmentVariable("DONGHE_VERIFY_MI")=="1"){
        using(var zip=File.OpenRead("deps/miunlock.zip")){
            var exe=Domestic.ExtractMi(zip,tmp);
            Assert(Path.GetFileName(exe)=="miflash_unlock.exe"&&File.Exists(exe),"pinned Mi Unlock ZIP verified and extracted without launch");
        }
    }
 }
 static void Main(string[] args){
    if(args.Length>0 && (args[0]=="--hub-online"||args[0]=="--hub-all")){HubOnline(args[0]=="--hub-all");return;}
    if(args.Length>0 && args[0]=="--ports"){
        Console.WriteLine("Windows Android USB inventory OK, matching interfaces = "+ToolHub.Drivers().Count);
        Console.WriteLine("Windows PnP query OK, matching interfaces = "+ServicePort.Scan().Count);return;
    }
    if(args.Length>0 && args[0]=="--online"){
        System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
        foreach(string sku in new[]{"fuxi","marble","PGKM10","PGZ110","PGP110","alioth"}){
            try{var rom=Firmware.All.Single(x=>x.sku==sku && x.r=="CN");var a=Firmware.Probe(rom);Console.WriteLine(sku+" "+a.product+" "+a.size+" "+a.patch);}
            catch(Exception err){Console.WriteLine("FAIL "+sku+" "+err.Message);Environment.ExitCode=1;}
        }
        foreach(string sku in new[]{"fuxi","alioth","duchamp","houji","marble"}){
            try{var rom=Firmware.All.Single(x=>x.sku==sku && x.r=="CN");var pack=FactoryRom.For(rom);Console.WriteLine("Fastboot "+sku+" "+pack.v+" "+pack.Probe(rom));}
            catch(Exception err){Console.WriteLine("FAIL Fastboot "+sku+" "+err.Message);Environment.ExitCode=1;}
        }
        return;
    }
    try{Run();}catch(Exception err){Console.WriteLine(err.ToString());Environment.ExitCode=1;}
 }
 static void Run(){
    var tmp=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmp);
    var fake=new Fake();var phone=new Android(fake);var fl=new Flasher(phone);
    var q=new Map{{"serial",fake.serial},{"product","panther"},{"kind","unlock"}};
    var list=Android.ParseList("List of devices attached\nABC unauthorized\nDEF offline\nR recovery\nBAD;cmd device\ni:1234 device product:name device:husky model:Pixel_8_Pro transport_id:2",false);
    Assert(list.Count==4&&list.Last().model=="Pixel 8 Pro"&&list.Last().product=="husky","parse ADB list, reject invalid serial");
    fake.mode="device";var d=phone.Inspect(phone.List().Single());
    Assert(d.slot=="a"&&d.model=="Pixel 7"&&d.battery=="87","ADB profile and battery");
    fake.mode="fastboot";var p=fl.Prepare(q,null);
    Assert(p.command=="fastboot -s TEST-12345 flashing unlock"&&fake.writes.Count==0,"unlock preflight is read only");
    var typed=Confirm(p);typed["phrase"]="wrong";Reject(()=>fl.Execute(typed),"confirmation text");
    Reject(()=>fl.Execute(Confirm(p)),"no second attempt on used token");
    p=fl.Prepare(q,null);fake.serial="DIFFERENT";Reject(()=>fl.Execute(Confirm(p)),"device swapped");
    fake.serial="TEST-12345";fake.extra="USB2 unauthorized";Reject(()=>fl.Prepare(q,null),"multiple devices");
    fake.extra="";fake.allow="0";Reject(()=>fl.Prepare(q,null),"OEM permission disabled");
    fake.allow="1";fake.userspace="yes";Reject(()=>fl.Prepare(q,null),"reject fastbootd");
    fake.userspace="no";fake.product="notpixel";q["product"]=fake.product;Reject(()=>fl.Prepare(q,null),"unlisted product");
    fake.product="panther";q["product"]="cheetah";Reject(()=>fl.Prepare(q,null),"wrong model");
    q["product"]="panther";p=fl.Prepare(q,null);p.expires=DateTime.UtcNow.AddSeconds(-1);Reject(()=>fl.Execute(Confirm(p)),"expired token");
    Assert(fake.writes.Count==0,"no device changes on rejection");
    p=fl.Prepare(q,null);fl.Execute(Confirm(p));Assert(fake.writes.Count==1&&fake.writes[0]==p.command,"simulate exactly one standard unlock");
    var path=Path.Combine(tmp,"fake image.img");var data=Image(false);
    File.WriteAllBytes(path,data);q["kind"]="root";q["part"]="init_boot";q["hash"]=Artifact.Sha(new MemoryStream(data));
    Reject(()=>fl.Prepare(q,path),"locked bootloader");
    fake.unlocked="yes";fake.capacity="0xff";Reject(()=>fl.Prepare(q,path),"oversize image");
    fake.capacity="0x00800000";p=fl.Prepare(q,path);fake.slot="b";Reject(()=>fl.Execute(Confirm(p)),"slot change");
    fake.slot="a";p=fl.Prepare(q,path);data[5000]=5;File.WriteAllBytes(path,data);Reject(()=>fl.Execute(Confirm(p)),"file changed");
    q["hash"]=Artifact.Sha(new MemoryStream(data));q["part"]="boot";Reject(()=>fl.Prepare(q,path),"wrong image layout");
    q["part"]="init_boot";p=fl.Prepare(q,path);fl.Execute(Confirm(p));
    Assert(fake.writes.Count==2&&fake.writes.Last().EndsWith("--slot=a flash init_boot "+path),"simulate slot-specific flash");
    Assert(Artifact.Read("boot.img",new MemoryStream(Image(true))).type=="boot","boot image header v4");
    Assert(Artifact.Read("a.img",new MemoryStream(new byte[512])).type=="file","reject short image");
    var ota=Path.Combine(tmp,"ota.zip");q["kind"]="ota";fake.mode="sideload";
    Zip(ota,"cheetah","");Reject(()=>fl.Prepare(q,ota),"OTA model mismatch");
    Zip(ota,"panther","ota-wipe=yes");Reject(()=>fl.Prepare(q,ota),"OTA wipe");
    Zip(ota,"panther","pre-build=delta");Reject(()=>fl.Prepare(q,ota),"incremental OTA");
    Zip(ota,"panther","");Reject(()=>fl.Prepare(q,ota),"OTA wrong hash");
    using(var f=File.OpenRead(ota))q["hash"]=Artifact.Sha(f);
    p=fl.Prepare(q,ota);fl.Execute(Confirm(p));Assert(fake.writes.Count==3 && fake.writes.Last().EndsWith("sideload "+ota),"simulate full OTA, continuity of serial");
    Reject(()=>new Flasher(new Android(fake)).Prepare(q,ota),"no prior identity in Sideload");
    Assert(Network.Endpoint("http://127.0.0.1:11434/v1","models").IsLoopback,"local model URL");
    Reject(()=>Network.Endpoint("http://example.com","models"),"no plaintext remote keys");
    Reject(()=>Network.Endpoint("https://a.example?x=1","models"),"no URL query");
    Reject(()=>Network.SafeAnswer("{\"route\":\"unlock\"}"),"AI unknown action");
    Reject(()=>Network.SafeAnswer("{\"route\":\"ota\",\"summary\":\"fastboot erase\",\"check\":\"ok\",\"stop\":\"ok\"}"),"AI command text");
    Assert(Util.Json(Network.SafeAnswer("{\"route\":\"ota\",\"summary\":\"update\",\"check\":\"a\",\"stop\":\"b\",\"extra\":\"secret\"}")).IndexOf("secret")<0,"ignore unknown model fields");
    var parsed=Util.Parse<Map>("{\"data\":[{\"id\":\"example\"}]}");
    Assert(((string[])Network.ParseAnswer(parsed,true)).Single()=="example","model list format");
    var chat=new {choices=new[]{new {message=new {content=Util.Json(new {route="ota",summary="result",check="check",stop="stop"})}}}};
    Assert(Util.Json(Network.ParseAnswer(Util.Parse<Map>(Util.Json(chat)),false)).Contains("result"),"chat completions format");
    LocalApi(true,parsed);LocalApi(false,chat);
    var catalog=Util.Parse<Map[]>(Util.Resource("catalog.json"));
    Assert(catalog.Length==750 && catalog.All(x=>Util.Code(x.Str("code"))) && catalog.Any(x=>x.Str("code")=="fuxi" && x.Str("ids").Contains("2211133C")),"offline device catalog");
    var mock=new Fake{unlocked="yes"};var safe=new Flasher(new Android(mock));
    var patched=Path.Combine(tmp,"magisk_patched.img");File.WriteAllBytes(patched,data);
    q["kind"]="restore";q["hash"]=Artifact.Sha(new MemoryStream(data));
    Reject(()=>safe.Prepare(q,patched),"reject patched file for stock recovery");
    var restore=safe.Prepare(q,path);safe.Execute(Confirm(restore));
    Assert(mock.writes.Count==1&&mock.writes[0].EndsWith("init_boot "+path),"simulated stock recovery");
    mock.mode="sideload";mock.extra="OTHER offline";
    Reject(()=>safe.Prepare(q,path),"second offline USB device");
    if(File.Exists("deps/platform-tools.zip"))using(var f=File.OpenRead("deps/platform-tools.zip")){
        var dir=Network.Install(f,tmp);Assert(Bridge.Valid(dir),"Google package verified and unpacked");
        var bridge=new Bridge{folder=dir};
        Assert(bridge.Run("adb",10,"version").Need().Contains("37.0.3") && bridge.Run("fastboot",10,"--version").Need().Contains("37.0.3"),"platform-tools launch version only");
    }
    DomesticTests(tmp);RescueTests(tmp);DeskTests(tmp);Console.WriteLine("TOTAL "+count);
 }
}
}
