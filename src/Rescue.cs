using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;

namespace Donghe {
static class Rescue {
    // pre-device from published CN OTA headers. A marketing name alone never authorizes a transfer.
    public static string Product(Rom m){
        if(m.o=="mi")return m.c;
        switch(m.sku){
            case "PGKM10":return "OP5565";
            case "PGP110":return "OP5551L1";
            case "PGZ110":return "OP5911";
            default:return "";
        }
    }
    public static bool ValidDates(string stamp,string patch){
        long seconds;DateTime date;
        return long.TryParse(stamp,NumberStyles.None,CultureInfo.InvariantCulture,out seconds) && seconds>0 &&
            DateTime.TryParseExact(patch,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date);
    }
    public static string MiVersion(string value){return Regex.Replace(value,@"^V816\.","OS1.");}
    public static bool Matches(Rom m,Device d){
        if(d==null||d.conflict||!(d.Fast||d.mode=="recovery"||d.mode=="sideload"||d.mode=="device"))return false;
        bool sku=d.bootSku==m.sku || d.model==m.sku || d.listedProduct==m.sku;
        if(m.o=="op"){
            if(d.brand!="" && !String.Equals(d.brand,"OnePlus",StringComparison.OrdinalIgnoreCase))return false;
            if(d.variant!="" && d.variant!=m.sku)return false;
            if(d.model!="" && d.model!=m.sku && Regex.IsMatch(d.model,@"^(CPH\d{4}|[A-Z]{2,4}\d{3,5})$"))return false;
            if(d.bootSku!="" && d.bootSku!=m.sku && Regex.IsMatch(d.bootSku,@"^(CPH\d{4}|[A-Z]{2,4}\d{3,5})$"))return false;
            if(d.product!="" && Firmware.All.Any(x=>x!=m && (x.c==d.product||x.sku==d.product||Product(x)==d.product)))return false;
            return sku || d.product==m.sku || (d.product!="" && (d.product==Product(m) || d.product==m.c));
        }
        if(d.brand!="" && !Regex.IsMatch(d.brand,"^(xiaomi|mi|redmi|poco)$",RegexOptions.IgnoreCase))return false;
        if(d.region!="" && m.r!=d.region || d.variant!="" && d.variant!=m.sku)return false;
        if(d.listedProduct!="" && d.listedProduct!=m.c && d.listedProduct!=m.sku)return false;
        return d.product==m.c || d.product==m.sku || (d.product=="" && sku);
    }
    public static bool Exact(Rom m,Device d){
        if(!Matches(m,d))return false;
        if(m.o=="mi")return d.region==m.r && d.variant==m.sku && (d.product==m.c||d.product==m.sku);
        return d.model==m.sku && d.variant==m.sku;
    }
    public static string Binding(Device d){
        return Util.Json(new[]{d.serial,d.mode,d.product,d.model,d.brand,d.variant,d.region,d.increment,d.bootSku,d.os,
            d.stamp,d.patch,d.listedProduct,d.source,d.loader,d.anti,d.locked,d.Identified.ToString()});
    }
    public static void SameBuild(Rom m,string version,Device d,string typed){
        Util.Check(Matches(m,d) && Util.Code(d.product) && (d.product==Product(m)||d.product==m.sku),
            "未能从实机核对代号和固件分支。请返回 Fastboot 或可读取信息的 Recovery。");
        Util.Check(typed!="" && typed==version,"请输入从手机或原有更新记录独立核实的完整系统版本。信息不足时只能恢复同版，不能猜测。");
        if(m.o=="mi"){
            Util.Check(Rom.MiRegion(typed)==m.r && (d.region==""||d.region==m.r) &&
                (d.listedProduct==""||d.listedProduct==m.sku) &&
                (d.increment=="" || MiVersion(d.increment)==version),"手机报告的版本、地区或分支与同版包不一致。");
        }else{
            Util.Check(d.product==Product(m) && (d.listedProduct==""||d.listedProduct==m.sku) &&
                (d.model=="" || d.model==m.sku) && (d.variant==""||d.variant==m.sku) &&
                (!d.increment.Contains("(CN01)")||d.increment==version),"一加原机 SKU、区域或设备代号不匹配。");
        }
    }
    public static void CheckKnownDates(Device d,Artifact a){
        long from=0,to;
        Util.Check(ValidDates(a.stamp,a.patch) && long.TryParse(a.stamp,out to) &&
            (d.stamp=="" || (long.TryParse(d.stamp,out from) && from>0 && to>=from)) &&
            (d.patch=="" || (ValidDates("1",d.patch) && String.CompareOrdinal(a.patch,d.patch)>=0)),
            "构建时间或补丁日期未知、无效或存在降级风险。");
    }
}
class ServicePort {
    public string family,mode,id,port,driver;
    public static ServicePort Parse(string pnp,string name,string error){
        var match=Regex.Match(pnp??"", @"^USB\\VID_([A-F0-9]{4})&PID_([A-F0-9]{4})(?:&|\\|$)",RegexOptions.IgnoreCase);
        if(!match.Success)return null;
        string id=(match.Groups[1].Value+":"+match.Groups[2].Value).ToUpperInvariant();
        string mode;
        switch(id){
            case "05C6:9008":mode="Qualcomm 9008 · EDL";break;
            case "0E8D:0003":mode="MediaTek · USB Port";break;
            case "0E8D:2000":mode="MediaTek · PreLoader";break;
            case "1782:4D00":mode="Unisoc / 展锐 · SPRD U2S Diag";break;
            default:return null;
        }
        return new ServicePort{family=id=="05C6:9008"?"qcom":id=="1782:4D00"?"unisoc":"mtk",mode=mode,id=id,
            port=Util.Match(name,@"\b(COM[0-9]{1,4})\b").ToUpperInvariant(),
            driver=error=="0"?"Windows 已枚举":error=="28"?"缺少驱动":error!=""?"设备错误 "+error:"驱动状态未知"};
    }
    public static List<ServicePort> Scan(){
        var found=new List<ServicePort>();
        using(var search=new ManagementObjectSearcher(@"SELECT PNPDeviceID,Name,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE Present=TRUE AND (PNPDeviceID LIKE 'USB\\VID_05C6%' OR PNPDeviceID LIKE 'USB\\VID_0E8D%' OR PNPDeviceID LIKE 'USB\\VID_1782%')")){
            search.Options.Timeout=TimeSpan.FromSeconds(5);
            using(var devices=search.Get()){
                foreach(ManagementObject row in devices)using(row){
                    var p=Parse(Convert.ToString(row["PNPDeviceID"]),Convert.ToString(row["Name"]),Convert.ToString(row["ConfigManagerErrorCode"]));
                    if(p!=null)found.Add(p);
                }
            }
        }
        return found;
    }
}
}
