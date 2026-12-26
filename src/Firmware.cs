using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Collections.Generic;
namespace Donghe {
using Map=Dictionary<string,object>;
class Rom {
    public string o="",c="",sku="",r="",n="",v="",d="",s="",u="";
    public bool Allowed(){
        Uri x;
        if(!Uri.TryCreate(u,UriKind.Absolute,out x) || x.Scheme!="https" || !x.IsDefaultPort || x.UserInfo!="" || x.Query!="" || x.Fragment!="" || !Util.Code(c) || !Util.Code(sku))return false;
        if(o=="mi")return x.Host=="cdnorg.d.miui.com" && x.AbsolutePath.StartsWith("/"+v+"/",StringComparison.Ordinal) &&
            v.EndsWith(r+"XM",StringComparison.Ordinal) && Regex.IsMatch(x.AbsolutePath,@"^/[a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+\.zip$");
        return o=="op" && r=="CN" && v.StartsWith(sku+"_") && v.EndsWith("(CN01)") && x.Host=="gauss-componentotacostmanual-cn.allawnfs.com" &&
            Regex.IsMatch(x.AbsolutePath,@"^/remove-[0-9a-f]+/component-ota/\d\d/\d\d/\d\d/[0-9a-f]+\.zip$");
    }
    public static string MiRegion(string version){
        string region=Util.Match(version,@"\.[A-Z0-9]{3}([A-Z]{2})XM\z");
        if(region=="")region=Util.Match(version,@"\.[A-Z0-9]{4}([A-Z]{2})\.S\z");
        return region.ToUpperInvariant();
    }
    public void CheckPackage(Artifact art){
        Util.Check(Allowed() && art.type=="ota" && art.stamp!="" && art.build.EndsWith(":user/release-keys",StringComparison.Ordinal),
            "缺少可核对的正式版完整 A/B OTA 元数据。"+art.problem);
        string[] seg=art.build.Split('/');
        bool matches=seg.Length>=5 && seg[1]==sku;
        if(o=="mi"){
            string incremental=seg.Length>=5 ? seg[4].Split(':')[0] : "";
            string region=MiRegion(incremental);
            if(incremental.EndsWith("XM",StringComparison.Ordinal)){
                string published=Regex.Replace(incremental,@"^V816\.","OS1.");
                matches=matches && (incremental==v || published==v);
            }
            matches=matches && Regex.IsMatch(seg[0],@"^(Xiaomi|Redmi|POCO|Mi)$",RegexOptions.IgnoreCase)
                && (art.product==c || art.product==sku) && region==r;
        } else {
            matches=matches && seg[0]=="OnePlus" && art.marketVersion==v && art.product==Rescue.Product(this);
        }
        Util.Check(matches,"官方包内的产品、地区或版本与索引不一致，已拦截。");
    }
    public void CheckDevice(Device dev){
        Util.Check(dev.Identified && Rescue.ValidDates(dev.stamp,dev.patch),"未能核实当前版本。请从原厂 Recovery 读取完整属性，或在智能救砖里独立核对同版固件。");
        if(o=="mi") Util.Check(Regex.IsMatch(dev.brand,@"^(xiaomi|redmi|poco)$",RegexOptions.IgnoreCase) && dev.variant==sku && (dev.product==c||dev.product==sku) && dev.region==r,
            "系统报告的小米产品分支、地区或设备代号不匹配。禁止跨区安装。");
        else Util.Check(dev.brand.Equals("OnePlus",StringComparison.OrdinalIgnoreCase) && dev.model==sku && dev.variant==sku,
            "当前一加手机的完整产品型号与国行固件不匹配。");
    }
}
class VerifiedRom {
    public Rom rom;public string hash;
    public void Check(Device dev,Artifact a,string current=""){
        rom.CheckPackage(a);
        Util.Check(a.hash==hash && dev.product==a.product,"设备产品代号或文件摘要已变化。");
        if(dev.Identified)rom.CheckDevice(dev);
        else{
            Util.Check(dev.mode=="sideload","需要原厂 Sideload 模式。");
            Rescue.SameBuild(rom,rom.v,dev,current);
            if(rom.o=="mi")Util.Check(Rescue.MiVersion(a.build.Split('/')[4].Split(':')[0])==rom.v,
                "无法从 OTA 元数据独立核实同版号，请使用厂商恢复。");
        }
        Rescue.CheckKnownDates(dev,a);
    }
}
static class Firmware {
    const long Max=16L*1024*1024*1024;
    public static readonly Rom[] All=Util.Parse<Rom[]>(Util.Resource("firmware.json"));
    public static Rom Pick(Map q){
        int id;Util.Check(int.TryParse(q.Str("index"),out id)&&id>=0&&id<All.Length,"请先选择精确的固件分支。");
        var rom=All[id];Util.Check(rom.Allowed(),"此版本需要厂商下载授权，请通过官方系统更新或 ColorOS 升级助手获取。");
        return rom;
    }
    public static Artifact Prefix(byte[] b){
        Util.Check(b.Length>68 && BitConverter.ToUInt32(b,0)==0x04034b50 && BitConverter.ToUInt16(b,8)==0,"未收到可识别的官方 OTA ZIP 包头，请使用厂商更新工具。");
        int start=30+BitConverter.ToUInt16(b,26)+BitConverter.ToUInt16(b,28);
        int size=BitConverter.ToInt32(b,22);
        Util.Check(start<b.Length && size>0 && size<b.Length-start && Encoding.UTF8.GetString(b,30,BitConverter.ToUInt16(b,26))=="META-INF/com/android/metadata","未找到前置 OTA 元数据，无法自动核实。");
        var art=new Artifact();art.Metadata(Encoding.UTF8.GetString(b,start,size));art.type="ota";return art;
    }
    static HttpWebRequest Request(string url){
        var req=(HttpWebRequest)WebRequest.Create(url);req.AllowAutoRedirect=false;req.Timeout=25000;req.ReadWriteTimeout=45000;
        req.AutomaticDecompression=DecompressionMethods.None;req.KeepAlive=false;return req;
    }
    public static Artifact Probe(Rom rom){
        Util.Check(rom.Allowed(),"没有可用的官方公开直链。");
        long size;var a=Prefix(Range(rom.u,8192,out size));rom.CheckPackage(a);a.size=size;return a;
    }
    internal static byte[] Range(string url,int length,out long size){
        try{return RangeOnce(url,length,out size);}
        catch(WebException e){
            if(e.Response!=null)e.Response.Close();
            if(e.Status==WebExceptionStatus.ProtocolError || e.Status==WebExceptionStatus.TrustFailure ||
                e.Status==WebExceptionStatus.SecureChannelFailure)throw;
        }
        catch(IOException){}
        // Retry a transient range-read failure once. Never retry a device operation.
        return RangeOnce(url,length,out size);
    }
    static byte[] RangeOnce(string url,int length,out long size){
        var req=Request(url);req.AddRange(0,length-1);req.Timeout=15000;req.ReadWriteTimeout=12000;
        using(var timer=new System.Threading.Timer(o=>req.Abort(),null,18000,-1))
        using(var h=(HttpWebResponse)req.GetResponse()){
            string range=h.Headers["Content-Range"]??"";
            size=0;
            Util.Check(h.StatusCode==HttpStatusCode.PartialContent && long.TryParse(Util.Match(range,"^bytes 0-"+(length-1)+@"/(\d+)$"),out size) && size>65536 && size<=Max,"服务器未返回可验证的范围响应，已停止。");
            using(var input=new BinaryReader(h.GetResponseStream())){
                var bytes=input.ReadBytes(length);
                if(bytes.Length!=length)throw new IOException("包头传输中断。");
                return bytes;
            }
        }
    }
    public static void DownloadTo(string url,string tmp,long size,Action<string> notify,Func<bool> cancelled){
        Util.Check(size>0&&size<=Max,"包大小异常。");
        var disk=new DriveInfo(Path.GetPathRoot(tmp));
        Util.Check(disk.AvailableFreeSpace>size+256L*1024*1024,"本地磁盘空间不足。");
        var req=Request(url);
        using(var timer=new System.Threading.Timer(o=>{if(cancelled())req.Abort();},null,500,500))
        using(var resp=(HttpWebResponse)req.GetResponse()){
            Util.Check(resp.StatusCode==HttpStatusCode.OK && resp.ContentLength==size,"下载大小发生变化或链接需要授权。未保存该文件。");
            using(var src=resp.GetResponseStream())using(var dst=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                byte[] b=new byte[262144];int n;long last=-1;
                while((n=src.Read(b,0,b.Length))>0){
                    Util.Check(!cancelled(),"下载已取消。");
                    Util.Check(dst.Position+n<=size,"响应超出预期文件大小。");
                    dst.Write(b,0,n);long now=dst.Position/4194304;
                    if(now!=last){last=now;notify(String.Format("下载 {0:P1}  ·  {1:N0} / {2:N0} MB",(double)dst.Position/size,dst.Position/1048576.0,size/1048576.0));}
                }
                Util.Check(dst.Position==size,"文件传输中断。请检查网络后重试。");
            }
        }
    }
    internal static void VerifyPayload(Stream stream){
        stream.Position=0;
        using(var zip=new ZipArchive(stream,ZipArchiveMode.Read,true)){
            var payload=zip.Entries.Single(x=>x.FullName=="payload.bin");
            var prop=zip.Entries.Single(x=>x.FullName=="payload_properties.txt");
            Util.Check(prop.Length>0 && prop.Length<16384 && payload.Length>0 && payload.Length<=stream.Length && payload.Length<=Max,"升级载荷格式不符合完整包要求。");
            string fields;
            using(var reader=new BinaryReader(prop.Open()))fields=Encoding.UTF8.GetString(reader.ReadBytes(16384));
            long size;
            Util.Check(long.TryParse(Util.Match(fields,@"^FILE_SIZE=(\d+)\r?$"),out size) && size==payload.Length,"升级载荷大小不符。");
            using(var src=payload.Open())using(var hash=new SHA256CryptoServiceProvider())
                Util.Check(Convert.ToBase64String(hash.ComputeHash(src))==Util.Match(fields,@"^FILE_HASH=([A-Za-z0-9+/=]+)\r?$"),"升级载荷 SHA-256 校验失败。");
        }
    }
    public static Artifact Acquire(Rom rom,Device dev,Action<string> notify,Func<bool> cancelled,out string path){
        if(dev!=null)rom.CheckDevice(dev);
        notify("从厂商服务器核对 OTA 元数据");
        var probe=Probe(rom);
        if(dev!=null)new VerifiedRom{rom=rom,hash=probe.hash}.Check(dev,probe);
        string dir=Path.Combine(Util.Home,"downloads");Directory.CreateDirectory(dir);
        string id=Guid.NewGuid().ToString("N").Substring(0,10);
        path=Path.Combine(dir,Regex.Replace(rom.sku+"-"+rom.v,@"[^a-zA-Z0-9._-]","_")+"-"+id+".zip");
        string tmp=path+".part";
        try{
            DownloadTo(rom.u,tmp,probe.size,notify,cancelled);
            notify("正在计算完整 ZIP 的 SHA-256，请稍候");
            Artifact a;
            using(var f=File.OpenRead(tmp)){
                a=Artifact.Read(path,f);rom.CheckPackage(a);
                Util.Check(!cancelled() && probe.build==a.build && probe.product==a.product && probe.patch==a.patch && probe.stamp==a.stamp,"已取消，或在线包头与实际固件不一致。");
                notify("核对 payload.bin 与包内 SHA-256");
                VerifyPayload(f);
            }
            Util.Check(!cancelled(),"已取消。");
            File.Move(tmp,path);return a;
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
}
}
