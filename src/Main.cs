using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Reflection;
using System.Net;
[assembly: AssemblyTitle("donghe")]
[assembly: AssemblyProduct("donghe")]
[assembly: AssemblyInformationalVersion("donghe")]
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]
namespace Donghe {
using Map=Dictionary<string,object>;
class Window : Form {
    readonly WebView2 view=new WebView2();
    readonly SemaphoreSlim mutex=new SemaphoreSlim(1);
    Workbench work;
    bool running,dying;
    public Window(){
        Text="donghe · 东禾工具箱"; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(246,248,250);
        var rect=Screen.PrimaryScreen.WorkingArea;
        double scale;using(var g=CreateGraphics())scale=g.DpiX/96.0;
        MinimumSize=new Size(Math.Min(rect.Width,890),Math.Min(rect.Height,615));
        ClientSize=new Size((int)Math.Min(rect.Width-45,1240*scale),(int)Math.Min(rect.Height-80,820*scale));
        if(rect.Width/scale<1100 || rect.Height/scale<760)WindowState=FormWindowState.Maximized;
        view.Dock=DockStyle.Fill;view.AllowExternalDrop=false;Controls.Add(view);
#if PREVIEW
        WindowState=FormWindowState.Normal; ClientSize=new Size(1240,820);
        Opacity=0.01;ShowInTaskbar=false;
#endif
        Action fit=()=>{
            if(view.CoreWebView2==null || WindowState==FormWindowState.Minimized)return;
            double css=Math.Min(ClientSize.Width/1220.0,ClientSize.Height/790.0);
            var factor=Math.Max(0.5,Math.Min(1,Math.Max(1,css)/scale));
            if(Math.Abs(view.ZoomFactor-factor)>0.005)view.ZoomFactor=factor;
        };
        view.CoreWebView2InitializationCompleted+=(s,e)=>{if(e.IsSuccess)fit();};
        Resize+=(s,e)=>fit();
        FormClosing+=(s,e)=>{if(running){e.Cancel=true;MessageBox.Show(this,"操作正在进行，请等待本次任务完成后再退出。",Text);return;}dying=true;};
        Shown+=Start;
    }
    string Template(){
        return Util.Resource("index.html").Replace("/*STYLES*/",Util.Resource("style.css"))
            .Replace("/*CODE*/",Util.Resource("app.js")+"\n"+Util.Resource("domestic.js")+"\n"+Util.Resource("rescue.js")+"\n"+Util.Resource("deep.js")+"\n"+Util.Resource("desk.js"));
    }
    async void Start(object sender,EventArgs args){
        try{
            Directory.CreateDirectory(Util.Home);
            work=new Workbench((line)=>{if(!dying)BeginInvoke(new Action(()=>Send(new{progress=line})));});
#if PREVIEW
            work.tools.folder="";
#endif
            var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Util.Home,"webview"));
            await view.EnsureCoreWebView2Async(env);var core=view.CoreWebView2;
            core.AddWebResourceRequestedFilter("https://assets.donghe.invalid/*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(sender2,e)=>{
                string key=new Uri(e.Request.Uri).AbsolutePath.TrimStart('/');
                if(key!="workshop.png" && key!="avatar.png" && key!="three.min.js" && key!="helper.js"){
                    e.Response=env.CreateWebResourceResponse(null,404,"Not Found","");return;
                }
                var data=Assembly.GetExecutingAssembly().GetManifestResourceStream(key);
                e.Response=env.CreateWebResourceResponse(data,200,"OK","Cache-Control: no-store\r\nContent-Type: "+(key.EndsWith(".png")?"image/png":"application/javascript; charset=utf-8"));
            };
            var cfg=core.Settings;
            cfg.AreDefaultContextMenusEnabled=false;cfg.AreDevToolsEnabled=false;cfg.AreHostObjectsAllowed=false;
            cfg.AreBrowserAcceleratorKeysEnabled=false;cfg.IsStatusBarEnabled=false;cfg.IsZoomControlEnabled=false;
            core.Profile.IsPasswordAutosaveEnabled=false;core.Profile.IsGeneralAutofillEnabled=false;
            core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
            bool initial=true;
            core.NavigationStarting+=(s,e)=>{
#if PREVIEW
                File.AppendAllText("nav.txt",Util.Clip(e.Uri,90)+"\n");
#endif
                if(!initial || !(e.Uri=="about:blank" || e.Uri.StartsWith("data:text/html")))e.Cancel=true;
                initial=false;
            };
            core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.WebMessageReceived+=OnMessage;
#if PREVIEW
            core.NavigationCompleted+=async(s,e)=>{
                File.AppendAllText("nav.txt","success "+e.IsSuccess+" "+e.WebErrorStatus+" "+Util.Clip(core.Source,90)+"\n");
                await Preview.Run(this,view);
            };
#endif
            core.NavigateToString(Template());
        }catch(Exception e){
#if PREVIEW
            File.WriteAllText("startup-error.txt",e.ToString());
#else
            MessageBox.Show("请检查 Microsoft Edge WebView2 运行时和应用目录中的 DLL 文件。\n\n"+e.Message,Text);
#endif
            Close();
        }
    }
    void Send(object obj){if(!dying && view.CoreWebView2!=null)view.CoreWebView2.PostWebMessageAsJson(Util.Json(obj));}
    async void OnMessage(object sender,CoreWebView2WebMessageReceivedEventArgs e){
#if PREVIEW
        File.AppendAllText("nav.txt","msg "+Util.Clip(e.Source,60)+"\n");
#endif
        if(e.Source!="about:blank" || dying)return;
        Map q;
        try {q=Util.Parse<Map>(e.WebMessageAsJson);}catch{return;}
        string op=q.Str("op"),id=q.Str("id");
        if(op=="cancelDownload"){work.cancelled=true;Send(new{id=id,value=true});return;}
        await mutex.WaitAsync();
        try {
            if(dying)return;
            running=op!="scan";work.cancelled=false;
            object result=null;
            if(op=="driverInstall"){
                var item=Bundle.Pick(q.Str("key"));
                Util.Check(item.kind=="driver" && q.Str("yes")=="yes","无效的驱动选择。");
                if(MessageBox.Show(this,"将核对 "+item.name+" "+item.v+" 并请求 Windows 将其加入系统驱动库，应用到匹配的硬件。系统将提示管理员确认，是否继续？","donghe · 安装驱动",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes){
                    q["uac"]="yes";result=await Task.Run(()=>work.Handle(op,q));
                }else result="已取消安装，未更改驱动。";
            }else if(op=="pick"){
                string type=q.Str("type"),path=null;
                using(var dlg=new OpenFileDialog{Filter=type=="apk"?"应用安装包|*.apk":type=="img"?"镜像文件|*.img;*.bin":type=="ota"?"OTA 更新包|*.zip":type=="xml"?"rawprogram XML|*.xml":type=="pack"?"刷机资源包|*.zip":type=="payload"?"OTA 完整包或 payload.bin|*.zip;*.bin":"所有文件|*.*",CheckFileExists=true,RestoreDirectory=true}){
                    if(dlg.ShowDialog(this)==DialogResult.OK)path=dlg.FileName;
                }
                if(path!=null)result=await Task.Run(()=>work.FileInfo(path));
            }else if(op=="folder"){
                using(var dlg=new FolderBrowserDialog{Description="选择来自 Android 官方的 platform-tools 文件夹。仅选择可信目录，将运行其中的工具。",ShowNewFolderButton=false})
                    if(dlg.ShowDialog(this)==DialogResult.OK)result=work.SetTools(dlg.SelectedPath);
            }else if(op=="save"){
                using(var dlg=new SaveFileDialog{Filter="文本|*.txt",FileName="东禾操作日志-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt",RestoreDirectory=true})
                    if(dlg.ShowDialog(this)==DialogResult.OK){File.WriteAllText(dlg.FileName,q.Str("text"),Encoding.UTF8);result=true;}
            }else if(op=="copy"){
                if(q.Str("text")!="")Clipboard.SetText(q.Str("text"));result=true;
            }else result=await Task.Run(()=>work.Handle(op,q));
            Send(new{id=id,value=result});
        }catch(Exception ex){Send(new{id=id,error=Util.Clip(ex.Message,1900)});}
        finally{running=false;mutex.Release();}
    }
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main(){
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        bool first;
#if PREVIEW
        string name="DonghePreview";
#else
        string name="DongheToolbox";
#endif
        using(var m=new Mutex(true,"Local\\"+name,out first)){
            if(!first){MessageBox.Show("工具箱已经在运行，请切换到已打开的窗口。","东禾工具箱");return;}
            Application.Run(new Window());
        }
    }
}
}
