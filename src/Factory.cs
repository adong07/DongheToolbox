using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
namespace Donghe {
using Map=Dictionary<string,object>;

// Fastboot packages are never executed or unpacked wholesale. Only two fixed filenames can be materialized.
class FactoryRom {
    public string sku="",r="",v="",d="",s="",file="",digest="";
    public static readonly Dictionary<string,FactoryRom> All=Util.Parse<FactoryRom[]>(Util.Resource("fastboot.json")).ToDictionary(x=>x.sku+"-"+x.r);
    public static FactoryRom For(Rom m){
        FactoryRom f;
        return m.o=="mi" && All.TryGetValue(m.sku+"-"+m.r,out f) && f.Allowed(m)?f:null;
    }
    public bool Allowed(Rom m){
        return m.o=="mi" && m.sku==sku && m.r==r && Util.Code(sku) && Rom.MiRegion(v)==r &&
            Regex.IsMatch(v,@"^(?:OS|V)\d+(?:\.\d+){2,4}\.[A-Z0-9]{5}XM\z") &&
            Regex.IsMatch(digest,@"^[0-9a-f]{10}(?:[0-9a-f]{22})?\z") && Regex.IsMatch(file,@"^[A-Za-z0-9_.-]+\.tgz\z") &&
            file.StartsWith(sku+"_images_"+v+"_",StringComparison.Ordinal) && file.EndsWith("_"+digest.Substring(0,10)+".tgz",StringComparison.Ordinal);
    }
    static string Field(byte[] b,int offset,int length){
        return Encoding.ASCII.GetString(b,offset,length).TrimEnd('\0',' ');
    }
    static long Octal(byte[] h,int offset,int size){
        // GNU tar encodes large positive sizes (for instance super.img) in base 256.
        if(offset==124 && h[offset]==128){
            long value=0;
            for(int j=1;j<size;j++){
                value=value*256+h[offset+j];
                Util.Check(value<=48L*1024*1024*1024,"归档长度超限。");
            }
            return value;
        }
        string t=Field(h,offset,size).Trim();
        Util.Check(Regex.IsMatch(t,@"^[0-7]{1,12}\z"),"TAR 长度字段异常或不支持此扩展格式。");
        return Convert.ToInt64(t,8);
    }
    static void Fill(Stream src,byte[] b,int count){
        int i=0;while(i<count){int n=src.Read(b,i,count-i);Util.Check(n>0,"线刷包不完整。");i+=n;}
    }
    static string Name(byte[] h){
        long check=0;
        for(int i=0;i<512;i++)check+=(i>=148&&i<156)?32:h[i];
        Util.Check(check==Octal(h,148,8),"TAR 文件头校验失败。");
        string name=Field(h,0,100);
        Util.Check(name.Length>0 && !name.Contains("..") && !name.StartsWith("/") && !name.Contains("\\") &&
            !name.Contains(":") && !name.Contains("\0") && Field(h,345,155)=="","不支持的归档路径。");
        return name;
    }
    string Root(Stream gzip){
        var h=new byte[512];Fill(gzip,h,512);
        string root=Name(h);
        Util.Check(h[156]=='5' && Octal(h,124,12)==0 && Regex.IsMatch(root,"^"+Regex.Escape(sku+"_images_"+v+"_")+@"[0-9.]+/\z"),
            "线刷包内的产品分支或版本与索引不一致。");
        return root;
    }
    internal string Header(Stream input){
        using(var zip=new GZipStream(input,CompressionMode.Decompress,true))return Root(zip);
    }
    // Read every block with an output limit. Reject links, duplicate image names and ambiguous extended paths.
    internal List<StockImage> Images(Stream input,string dir,Func<bool> cancelled,Action<string> notify){
        var result=new List<StockImage>();
        using(var zip=new GZipStream(input,CompressionMode.Decompress,true)){
            string root=Root(zip);
            byte[] h=new byte[512],buf=new byte[262144];
            long total=0,last=-1;
            for(int count=0;count<8192;count++){
                Fill(zip,h,512);
                if(h.All(x=>x==0)){
                    Fill(zip,h,512);
                    Util.Check(h.All(x=>x==0)&&result.Count>0,"缺少启动镜像或归档尾部不完整。");
                    int padding=0,n;
                    while((n=zip.Read(buf,0,buf.Length))>0){
                        padding+=n;Util.Check(padding<=1048576 && !buf.Take(n).Any(x=>x!=0),"归档尾部异常。");
                    }
                    return result;
                }
                string name=Name(h);long length=Octal(h,124,12);
                bool regular=h[156]==0||h[156]=='0';
                Util.Check(name.StartsWith(root,StringComparison.Ordinal) && (regular || (h[156]=='5'&&length==0)) &&
                    total+length<=48L*1024*1024*1024,"不支持此归档结构或解压大小超限。");
                string part=name==root+"images/boot.img"?"boot":name==root+"images/init_boot.img"?"init_boot":"";
                var path=Path.Combine(dir,part+".img");
                if(part!="")Util.Check(regular && length>=4096 && length<=512L*1024*1024 && result.All(x=>x.part!=part),"启动镜像缺失、重复或过大。");
                using(var dst=part==""?null:new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    long physical=(length+511)/512*512;
                    for(long i=0;i<physical;){
                        Util.Check(!cancelled(),"已取消提取。");
                        int n=(int)Math.Min(buf.Length,physical-i);
                        Fill(zip,buf,n);
                        if(dst!=null)dst.Write(buf,0,(int)Math.Min(n,length-i));
                        total+=n;i+=n;
                        if(total/67108864!=last){last=total/67108864;notify("核对归档 · 已读取 "+(total/1048576)+" MiB");}
                    }
                }
                if(part!=""){
                    Artifact a;
                    using(var f=File.OpenRead(path))a=Artifact.Read(path,f);
                    Util.Check(a.type==part,"原厂启动镜像结构与分区名不一致。");
                    result.Add(new StockImage{part=part,path=path,info=a,package=this});
                }
            }
        }
        throw new InvalidOperationException("归档条目过多。");
    }
    public long Probe(Rom m){
        Util.Check(Allowed(m),"无可验证的 Fastboot 包。");
        long size;
        byte[] first=Firmware.Range("https://cdnorg.d.miui.com/"+v+"/"+file,65536,out size);
        using(var stream=new MemoryStream(first))Header(stream);
        return size;
    }
    internal void CheckDigest(Stream stream){
        stream.Position=0;
        using(var md5=MD5.Create()){
            string sum=BitConverter.ToString(md5.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
            Util.Check(sum.StartsWith(digest,StringComparison.Ordinal),"下载内容与索引校验信息不一致。");
        }
        stream.Position=0;
    }
    public object Acquire(Rom m,Action<string> notify,Func<bool> cancel,Action<StockImage> register){
        notify("核对官方线刷包目录与版本");
        long size=Probe(m);
        Util.Check(!cancel(),"已取消。");
        string dir=Path.Combine(Util.Home,"downloads","Fastboot-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string packed=Path.Combine(dir,file),tmp=packed+".part";
        var disk=new DriveInfo(Path.GetPathRoot(dir));
        Util.Check(disk.AvailableFreeSpace>size+1536L*1024*1024,"空间不足，需预留线刷包大小和额外 1.5 GiB。");
        bool done=false;
        try{
            Firmware.DownloadTo("https://cdnorg.d.miui.com/"+v+"/"+file,tmp,size,notify,cancel);
            string sha;List<StockImage> images;
            using(var f=File.OpenRead(tmp)){
                notify("检查线刷包传输完整性");CheckDigest(f);
                Util.Check(!cancel(),"已取消。");
                notify("计算归档 SHA-256");sha=Artifact.Sha(f);f.Position=0;
                images=Images(f,dir,cancel,notify);
            }
            Util.Check(!cancel(),"已取消。");
            File.Move(tmp,packed);done=true;
            foreach(var x in images){x.rom=m;register(x);}
            return new {version=v,sha=sha,filename=file,images=images.Select(x=>new{x.id,x.info,x.part}).ToArray()};
        }finally{
            if(!done)foreach(string p in new[]{tmp,Path.Combine(dir,"init_boot.img"),Path.Combine(dir,"boot.img")})if(File.Exists(p))File.Delete(p);
        }
    }
}
class StockImage {
    internal string id=Guid.NewGuid().ToString("N"),path,part;
    internal FactoryRom package;
    internal Artifact info;
    internal Rom rom;
    internal void Check(Device d,string typed,string target,Artifact file){
        Util.Check(package!=null && package.Allowed(rom) && d.Fast && d.product==rom.c && part==target &&
            file.hash==info.hash && file.type==part,"原厂镜像、产品、分区或文件摘要发生变化。");
        Rescue.SameBuild(rom,package.v,d,typed);
    }
}
}
