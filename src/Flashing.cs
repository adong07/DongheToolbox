using System;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Globalization;
namespace Donghe {
using Map=Dictionary<string,object>;
class Artifact {
    public string hash="",type="",name="",product="",build="",patch="",stamp="",problem="";
    public long size;
    public int header=-1;
    public string marketVersion="";
    public static string Sha(Stream f){
        f.Position=0;
        using(var alg=new SHA256CryptoServiceProvider())return BitConverter.ToString(alg.ComputeHash(f)).Replace("-","").ToLowerInvariant();
    }
    public static Artifact Read(string path,Stream f){
        var item=new Artifact {name=Path.GetFileName(path),size=f.Length,hash=Sha(f),type="file"};
        f.Position=0;
        try {
            if(path.EndsWith(".img",StringComparison.OrdinalIgnoreCase))item.Image(f);
            if(path.EndsWith(".zip",StringComparison.OrdinalIgnoreCase))item.Ota(f);
        } catch(Exception e){item.problem=Util.Clip(e.Message,250);item.type="file";}
        return item;
    }
    void Image(Stream f){
        byte[] h=new byte[48];
        Util.Check(size>=4096 && size<=512L*1024*1024 && f.Read(h,0,h.Length)==h.Length && Encoding.ASCII.GetString(h,0,8)=="ANDROID!","不是支持的 Android 启动镜像，或大小异常。");
        header=BitConverter.ToInt32(h,40);
        Util.Check(header>=0 && header<=4,"镜像头版本不支持。");
        long kernel=BitConverter.ToUInt32(h,8),ramdisk=BitConverter.ToUInt32(h,header>=3?12:16);
        long page=header>=3?4096:BitConverter.ToUInt32(h,36);
        Util.Check(page>=2048 && page<=65536 && (page & (page-1))==0 && (kernel>0 || ramdisk>0) &&
            page+((kernel+page-1)/page)*page+ramdisk<=size,"镜像头长度与文件大小不符。");
        if(header>=3)Util.Check(BitConverter.ToUInt32(h,20)==(header==4?1584:1580),"启动头大小异常。");
        Util.Check(kernel>0 || header==4,"缺少内核或无法识别镜像。");
        type=kernel==0?"init_boot":"boot";
    }
    void Ota(Stream f) {
        using(var z=new ZipArchive(f,ZipArchiveMode.Read,true)){
            var m=z.Entries.SingleOrDefault(x=>x.FullName=="META-INF/com/android/metadata");
            Util.Check(m!=null && m.Length>0 && m.Length<65536,"未发现标准 Android OTA 元数据。");
            var buf=new byte[65536];int used=0;
            using(var s=m.Open()){
                int n;while(used<buf.Length && (n=s.Read(buf,used,buf.Length-used))>0)used+=n;
            }
            Util.Check(used==m.Length,"元数据异常。");
            Metadata(Encoding.UTF8.GetString(buf,0,used));
            Util.Check(z.Entries.Count(e=>e.FullName=="payload.bin" && e.Length>0)==1 && z.GetEntry("payload_properties.txt")!=null,
                "只支持带 payload 的完整 A/B OTA。");
            type="ota";
        }
    }
    internal void Metadata(string raw){
            var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(var line in raw.Split('\n')){
                int i=line.IndexOf('=');
                if(i>0)fields.Add(line.Substring(0,i).Trim(),line.Substring(i+1).Trim());
            }
            Func<string,string> val=k=>fields.ContainsKey(k)?fields[k]:"";
            product=val("pre-device");build=val("post-build");patch=val("post-security-patch-level");stamp=val("post-timestamp");
            Util.Check(Util.Code(product) && build.Contains("/"+product+":") && stamp.Length>0,"无法确定唯一的目标设备、版本或构建时间。");
            Util.Check(!fields.Keys.Select(k=>k.ToLowerInvariant()).Any(k=>k.StartsWith("pre-build")||k.Contains("downgrade")||k=="ota-wipe"||k=="serialno"||k=="ota-retrofit-dynamic-partitions"),
                "检测到增量包、降级、清空数据或特殊安装条件，无法自动安装。");
            marketVersion=val("version_name");
            Util.Check(val("ota-type")=="AB","只支持完整 A/B OTA。");
    }
}
class Plan {
    public string token,phrase,title,command,warning,product,hash,slot,serial,build,mode,transport,filename;
    internal string path,kind,part,sku,unlockBrand,unlockKey;
    internal bool legacy;
    internal VerifiedRom verified;
    internal StockImage stock;
    internal string binding,current,manager;
    internal DateTime expires;
}
class Flasher {
    readonly Android phone;
    internal Plan pending;
    public static readonly string[] Pixels="sargo bonito flame coral sunfish bramble redfin barbet oriole raven bluejay panther cheetah lynx felix tangorpro shiba husky akita tokay caiman komodo comet tegu".Split(' ');
    public Flasher(Android phone){this.phone=phone;}
    static void ConfirmTarget(Plan p,Device d){
        Util.Check(!d.conflict && Util.Code(p.product) && p.product==d.product,"型号代号缺失或信息冲突。请先在 Fastboot 或原厂 Recovery 中识别同一序列号。");
        Util.Check(p.binding==Rescue.Binding(d),"设备身份、版本或信息来源发生变化，请重新检查。");
        Util.Check(p.serial==d.serial && p.mode==d.mode && p.slot==d.slot && p.transport==d.transport,"连接、模式或当前槽位已改变，请重新检查。");
        Util.Check(!d.serial.Contains(":") && !d.serial.StartsWith("emulator-") && !Regex.IsMatch(d.serial,@"^(0+|unknown|null|0123456789abcdef)$",RegexOptions.IgnoreCase),
            "刷写只支持具有可辨认序列号的 USB 真机。");
    }
    static long Number(string s){
        long val;
        if(s.StartsWith("0x",StringComparison.OrdinalIgnoreCase))return long.TryParse(s.Substring(2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out val)?val:0;
        return long.TryParse(s,out val)?val:0;
    }
    void Validate(Plan p,Device d,Artifact a){
        ConfirmTarget(p,d);
        if(p.kind=="ota"){
            Util.Check(d.mode=="sideload","请在原厂 Recovery 里选择 Apply update from ADB，等待状态变为 Sideload。");
            Util.Check(a.type=="ota" && a.product==d.product,"需要目标代号完全匹配的完整 A/B OTA。"+a.problem);
            if(p.verified!=null)p.verified.Check(d,a,p.current);
            else if(Regex.IsMatch(a.build,@"^(Xiaomi|Mi|Redmi|POCO|OnePlus)/",RegexOptions.IgnoreCase) ||
                    Firmware.All.Any(m=>m.c==d.product || Rescue.Product(m)==d.product)){
                Util.Check(d.Identified && Util.Code(d.variant) && Rescue.ValidDates(d.stamp,d.patch) && a.build.Split('/').Length>=5 &&
                    a.build.Split('/')[1]==d.variant && a.build.EndsWith(":user/release-keys",StringComparison.Ordinal),
                    "本地包需要原机属性与分支。无法读取时请使用智能救砖内核实过的厂商同版包。");
                if(Regex.IsMatch(d.brand,@"^(Xiaomi|Redmi|POCO|Mi)$",RegexOptions.IgnoreCase))
                    Util.Check(d.region!="" && Rom.MiRegion(a.build.Split('/')[4].Split(':')[0])==d.region,"本地 OTA 地区不匹配。");
                Rescue.CheckKnownDates(d,a);
            }
            if(d.variant!="" && Regex.IsMatch(a.build,@"^(Xiaomi|Redmi|POCO|OnePlus)/",RegexOptions.IgnoreCase))
                Util.Check(a.build.Split('/')[1]==d.variant,"原厂系统分支与当前设备不一致，禁止跨区。");
            Util.Check(Regex.IsMatch(p.hash,@"^[0-9a-f]{64}\z") && p.hash==a.hash,"SHA-256 校验失败。请从厂商发布页取得完整的 64 位校验值。");
            Util.Check(Number(a.stamp)>0 && Number(a.stamp)>=Number(d.stamp) &&
                (d.patch=="" || a.patch=="" || String.CompareOrdinal(a.patch,d.patch)>=0),"时间戳或安全补丁检查失败，禁止降级。");
            return;
        }
        Util.Check(d.Fast && d.userspace=="no","需要 Bootloader Fastboot 模式，不能使用 fastbootd 或无法确认的模式。");
        if(p.kind=="unlock"){
            if(p.unlockBrand=="lenovo"){
                Util.Check(d.locked=="1","设备未报告处于锁定状态，无法继续联想官方解锁。");
                Util.Check(a!=null && a.size>=16 && a.size<=16L*1024*1024 && a.hash==p.hash,"请选择从联想 ZUI 官方获取的有效 sn.img 解锁文件。");
                return;
            }
            if(p.unlockBrand=="moto"){
                Util.Check(d.locked=="1","设备未报告处于锁定状态，无法继续摩托罗拉官方解锁。");
                Util.Check(Regex.IsMatch(p.unlockKey??"",@"^[A-Za-z0-9]{16,32}\z"),"请输入从摩托罗拉官网获取的 16-32 位字母数字解锁码。");
                return;
            }
            if(p.unlockBrand=="oem"){
                Util.Check(d.locked=="1" && d.ability=="1","该设备未开启 OEM 解锁许可或未通过官方深度测试授权，已停止。");
                return;
            }
            if(!String.IsNullOrEmpty(p.sku)){
                var rule=OnePlusRule.CheckDevice(d,p.sku);
                Util.Check(p.legacy==!rule.standard,"一加解锁路径不匹配。");
            }else Util.Check(Pixels.Contains(d.product),"该机型请按品牌官方流程解锁。");
            Util.Check(d.locked=="1" && d.ability=="1","需要明确的锁定状态和 OEM 解锁许可。请检查开发者选项、运营商限制与厂商政策。");
            return;
        }
        Util.Check(p.kind=="root" || p.kind=="restore","未知操作。");
        if(p.stock!=null){
            Util.Check(p.kind=="restore","线刷包提取物仅供原厂恢复。");
            p.stock.Check(d,p.current,p.part,a);
        }
        Util.Check(p.kind!="restore" || !Regex.IsMatch(a.name,@"(?i)magisk|patched|kernelsu|apatch"),"恢复需要原厂镜像，已拦截疑似修补文件。");
        if(p.kind=="root" && (p.manager=="apatch" || Regex.IsMatch(a.name,@"(?i)^apatch_")))
            Util.Check(p.part=="boot","APatch 仅支持 boot 镜像，不允许写入 init_boot。");
        Util.Check(d.locked=="0" && (d.slot=="a"||d.slot=="b"),"仅支持明确已解锁、可读取当前槽位的 A/B 设备。");
        Util.Check((p.part=="boot" || p.part=="init_boot") && a.type==p.part && a.hash==p.hash,"镜像内容、目标分区或校验值不符。"+a.problem);
        if(Pixels.Contains(d.product)){
            bool init=!new[]{"sargo","bonito","flame","coral","sunfish","bramble","redfin","barbet","oriole","raven","bluejay"}.Contains(d.product);
            Util.Check(p.part==(init?"init_boot":"boot"),"所选分区不符合此 Pixel 的启动镜像布局。");
        }
        Util.Check(phone.Var(d,"has-slot:"+p.part)=="yes","未确认该分区支持 A/B 槽。");
        long capacity=Number(phone.Var(d,"partition-size:"+p.part+"_"+d.slot));
        Util.Check(capacity>0 && capacity>=a.size,"分区容量未知或镜像过大。");
    }
    public Plan Prepare(Map q,string file,VerifiedRom verified=null,StockImage stock=null) {
        pending=null;
        string kind=q.Str("kind");
        Util.Check(new[]{"unlock","ota","root","restore"}.Contains(kind),"不支持的写入操作。");
        var d=phone.Target(q.Str("serial"),true,true);
        var p=new Plan{kind=kind,part=q.Str("part"),path=file,product=q.Str("product"),mode=d.mode,serial=d.serial,transport=d.transport,slot=d.slot,
            token=Guid.NewGuid().ToString("N"),hash="",filename="",build="",phrase=(kind=="unlock"?"清除数据 ":"写入 ")+d.product};
        p.binding=Rescue.Binding(d);p.current=q.Str("current");p.stock=stock;p.manager=q.Str("manager");
        ConfirmTarget(p,d);
        if(kind=="unlock" && q.Str("opSku")!=""){
            p.sku=q.Str("opSku");
            p.legacy=!OnePlusRule.CheckDevice(d,p.sku).standard;
        }
        if(kind=="unlock" && q.Str("unlockBrand")!=""){
            string ub=q.Str("unlockBrand");
            Util.Check(ub=="lenovo"||ub=="moto"||ub=="oem","不支持的解锁通道。");
            p.unlockBrand=ub;
            if(ub=="moto")p.unlockKey=q.Str("motoKey");
        }
        if(kind=="ota")p.verified=verified;
        Artifact a=null;
        bool needFile=kind!="unlock" || p.unlockBrand=="lenovo";
        if(needFile){
            Util.Check(!String.IsNullOrEmpty(file) && File.Exists(file),p.unlockBrand=="lenovo"?"请先选择联想官方下发的 sn.img 解锁文件。":"请先选择本地文件。");
            using(var f=File.OpenRead(file))a=Artifact.Read(file,f);
            p.hash=q.Str("hash").ToLowerInvariant();p.filename=a.name;p.build=a.build;
        }
        Validate(p,d,a);
        string prefix=(d.Fast?"fastboot":"adb")+" -s "+d.serial+" ";
        if(kind=="ota"){
            p.title="安装完整 OTA";p.command=prefix+"sideload \""+a.name+"\"";
            p.warning="仅使用原厂 Recovery 和同型号、同地区、同版或更新的官方包。无法完整判断防回滚限制，降级可能无法开机。"+
                (d.remembered?"代号由本次会话中相同序列号的设备提供。":"")+
                (!d.Identified?"当前系统未能自动核实。"+(p.verified!=null?"由你独立核对的原版本为 "+p.current+"。":""):"")+
                "刷写可能造成数据丢失或彻底无法启动，风险由操作者承担。";
        }else if(kind=="unlock"){
            if(p.unlockBrand=="lenovo"){
                p.title="联想 / 拯救者 · 官方 sn.img 解锁";
                p.command=prefix+"flash unlock \""+a.name+"\"\n"+prefix+"oem unlock-go";
                p.warning="将刷入你从联想 ZUI 官方申请的 sn.img 并发送 oem unlock-go。解锁会恢复出厂设置并清空所有个人数据，请确认已备份。";
            }else if(p.unlockBrand=="moto"){
                p.title="摩托罗拉 · 官方解锁码解锁";
                p.command=prefix+"oem unlock "+p.unlockKey;
                p.warning="将使用你从摩托罗拉官网获取的解锁码请求解锁。解锁会恢复出厂设置并清空所有个人数据，请确认已备份。";
            }else if(p.unlockBrand=="oem"){
                p.title="标准 Fastboot · 请求解锁 Bootloader";
                p.command=prefix+"flashing unlock";
                p.warning="设备已报告允许 OEM 解锁（get_unlock_ability=1）。解锁会恢复出厂设置并清空个人数据，发送后还需在手机上按键确认。";
            }else{
                p.title=(p.sku==null?"Pixel":"一加 "+p.sku)+" · 请求解锁 Bootloader";p.command=prefix+(p.legacy?"oem unlock":"flashing unlock");
                p.warning="解锁会恢复出厂设置并清空个人数据，降低设备安全性。发送后还需在手机上按键确认。";
            }
        }else{
            p.title=(kind=="root"?"写入本机修补镜像":"恢复原厂启动镜像");
            p.command=prefix+"--slot="+d.slot+" flash "+p.part+" \""+a.name+"\"";
            p.warning="工具无法从镜像头确认所属机型、版本或修补方式。请确认镜像源自这台手机的当前固件，写错可能导致无法开机。";
            if(stock!=null){
                p.build=stock.rom.n+" · "+stock.package.v+" · "+stock.package.r;
                p.warning="仅修复已明确改错的 "+p.part+"，写入当前 "+p.slot.ToUpperInvariant()+" 槽，不恢复整个系统。原版本由你独立核实，不能自动确认全部防回滚条件。可能导致数据丢失或无法开机，风险自负。";
            }
        }
        p.expires=DateTime.UtcNow.AddMinutes(3);pending=p;return p;
    }
    public string Execute(Map q) {
        var p=pending;pending=null;
        Util.Check(p!=null && p.token==q.Str("token") && p.phrase==q.Str("phrase") && q.Str("consent")=="yes" && DateTime.UtcNow<p.expires,
            "确认信息不符或已过期，请重新预检。");
        bool needFile=p.kind!="unlock" || p.unlockBrand=="lenovo";
        using(var file=!needFile?null:new FileStream(p.path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            var a=file==null?null:Artifact.Read(p.path,file);
            var d=phone.Target(p.serial,true,true);
            Util.Check(DateTime.UtcNow<p.expires,"复查时确认已过期，请重新进行预检。");
            Validate(p,d,a);
            if(p.kind=="ota" || p.kind=="unlock")phone.Reset();
            Result r;
            if(p.kind=="unlock"){
                if(p.unlockBrand=="lenovo"){
                    var step1=phone.Cmd(d,0,"flash","unlock",p.path).Need();
                    var step2=phone.Cmd(d,0,"oem","unlock-go").Need();
                    r=new Result{code=0,output="[flash unlock]\n"+step1+"\n\n[oem unlock-go]\n"+step2};
                }else if(p.unlockBrand=="moto")r=phone.Cmd(d,0,"oem","unlock",p.unlockKey);
                else if(p.unlockBrand=="oem")r=phone.Cmd(d,0,"flashing","unlock");
                else r=phone.Cmd(d,0,p.legacy?"oem":"flashing","unlock");
            }
            else if(p.kind=="ota")r=phone.Cmd(d,0,"sideload",p.path);
            else r=phone.Cmd(d,0,"--slot="+d.slot,"flash",p.part,p.path);
            var log=r.Need();
            return (p.kind=="ota"?"传输命令已结束。请以手机 Recovery 的签名校验和安装结果为准，确认成功后再重启。":
                p.kind=="unlock"?"请求已发送。请查看手机确认界面，完成后重新检测锁状态。":"写入命令已结束。请核对输出，再手动重启确认系统状态。")+"\n\n"+Util.Clip(log,2500);
        }
    }
}
}
