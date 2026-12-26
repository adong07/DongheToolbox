using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
namespace Donghe {
static class Preview {
  public static async Task Run(Window app,WebView2 view){
    try{
      var core=view.CoreWebView2;
      await Task.Delay(2700);
      var report=await core.ExecuteScriptAsync("document.documentElement.outerHTML.slice(0,200)+' '+typeof s+' '+location.href.slice(0,45)")+"\n";
      report+="startup "+await core.ExecuteScriptAsync("s.auto=false;s.init.ready=true;s.logs=[];render();[s.init.roms.length,s.init.roms.filter(m=>m.factory).length]")+"\n";
      foreach(string page in new[]{"home","desk","hub-driver","hub-payload","hub-packages","hub-mirror","hub-community","deep-qcom","deep-mtk","deep-adb","rescue","firmware","unlock","root","ota","check","apps","files","phone","log","settings","home-dark","home-small","desk-small","deep-small","hub-small"}){
        string name=page.Split('-')[0];
        if(name=="hub")await core.ExecuteScriptAsync("s.hubTab='"+(page=="hub-small"?"driver":page.Split('-')[1])+"'");
        if(name=="deep")await core.ExecuteScriptAsync("s.deepTab='"+(page=="deep-small"?"qcom":page.Split('-')[1])+"';s.ports=[]");
        if(page=="deep-qcom")await core.ExecuteScriptAsync(@"(()=>{
          s.packsLoaded=true;
          s.packs={qc:[
            {id:'QC_1',type:'QC',brand:'小米红米',series:'通用',name:'870全系(DDR引导文件)',storage:'UFS',auth:'Xiaomi',loader:'/Xiaomi/XiaomiCommon870ddr_devprg',desc:'骁龙 870'},
            {id:'QC_2',type:'QC',brand:'联想ZUK小新拯救者',series:'拯救者',name:'拯救者 Y700',storage:'UFS',auth:'None',loader:'/Lenovo/Y700_devprg',desc:'骁龙 870'}
          ],mtk:[
            {id:'MTK_1',type:'MTK',brand:'OPPO一加真我',series:'通用',name:'MT6893_PreLoader',da1:'/DA/OPLUS/MT6893_DA1.bin',preloader:'',desc:'天玑 1200/1300'}
          ]};
          s.ports=[{family:'qcom',mode:'Qualcomm 9008 · EDL',id:'05C6:9008',port:'COM4',driver:'Windows 已枚举'}];
          s.qcomParts=[
            {lun:'0',index:1,name:'proinfo',start:'6',sectors:'768',sizeBytes:3145728,sizeText:'3.00 MiB',boot:false,critical:true,huge:false},
            {lun:'0',index:2,name:'persist',start:'904',sectors:'8192',sizeBytes:33554432,sizeText:'32.00 MiB',boot:false,critical:true,huge:false},
            {lun:'0',index:3,name:'misc',start:'9096',sectors:'256',sizeBytes:1048576,sizeText:'1.00 MiB',boot:false,critical:true,huge:false},
            {lun:'0',index:4,name:'super',start:'9608',sectors:'4980736',sizeBytes:20401094656,sizeText:'19.00 GiB',boot:false,critical:false,huge:true},
            {lun:'4',index:5,name:'boot_a',start:'256',sectors:'24576',sizeBytes:100663296,sizeText:'96.00 MiB',boot:true,critical:false,huge:false},
            {lun:'4',index:6,name:'init_boot_a',start:'24832',sectors:'2048',sizeBytes:8388608,sizeText:'8.00 MiB',boot:true,critical:false,huge:false},
            {lun:'5',index:7,name:'modemst1',start:'4',sectors:'512',sizeBytes:2097152,sizeText:'2.00 MiB',boot:false,critical:true,huge:false}
          ];
          s.qcomSel=['boot_a','persist','modemst1'];
          s.deepDrawer=true;s.deepStatus='读取 GPT 分区表成功 · 共 7 个分区 (Ufs)';s.deepPct=100;s.deepBad=false;
          s.deepLogs=[{time:'14:55:08',title:'读取 GPT 分区表成功 · 共 7 个分区 (Ufs)',body:'正在读取 LUN0 的 GPT… 成功 (4 项)\n正在读取 LUN4 的 GPT… 成功 (2 项)\n正在读取 LUN5 的 GPT… 成功 (1 项)',bad:false}];
          render();
        })()");
        if(page=="home-small")app.ClientSize=new System.Drawing.Size(920,635);
        await core.ExecuteScriptAsync("document.documentElement.classList.toggle('dark',"+(page=="home-dark"?"true":"false")+");goto('"+name+"')");
        if(page=="firmware")await core.ExecuteScriptAsync("f.queryRom='小米 13';f.regionRom='CN';s.romIndex=s.init.roms.find(m=>m.c==='fuxi'&&m.r==='CN').i;render()");
        if(page=="rescue"){
            report+="hint "+await core.ExecuteScriptAsync(@"(()=>{
                const d={serial:'DEMO-001',product:'',model:'2211133C',mode:'recovery'};
                applyScan({devices:[d],current:d,hits:[]});
                f.resBranch=String(hardwareRows().find(m=>m.r==='CN').i);render();
                return [s.modelHint,hardwareRows().length,!document.querySelector('[data-do^=guided]'),d.product===''];
            })()")+"\n";
            report+="fixture "+await core.ExecuteScriptAsync(@"(()=>{
                const d={serial:'DEMO-12345',product:'alioth',model:'',mode:'fastboot',userspace:'no',source:'Fastboot 变量 · 模拟设备',bootSku:'',region:'',locked:'0',slot:'a',loader:'',anti:''};
                const hits=s.init.roms.filter(m=>m.c===d.product).map(m=>m.i);
                applyScan({devices:[d],current:d,hits});render();
                const ambiguous=!f.resBranch&&!document.querySelector('[data-do^=guided]');
                f.resBranch=String(hits.find(i=>s.init.roms[i].r==='CN'));f.resRoute='factory';render();
                return [ambiguous,hits.length,!!document.querySelector('[data-do^=factoryGet]')];
            })()")+"\n";
        }
        await Task.Delay(370);
        if(name=="desk" || name=="hub" || name=="deep" || page=="home" || page=="rescue" || page=="home-small" || page=="settings" || page=="firmware" || page=="unlock" || page=="root" ||page=="home-dark"){
           using(var fs=File.Create(page+".png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,fs);
        }
        report+=page+" "+await core.ExecuteScriptAsync("JSON.stringify([document.querySelector('h1').textContent,document.querySelector('#screen').innerText.length,document.querySelector('main').scrollWidth-document.querySelector('main').clientWidth,document.querySelector('#modal').open,typeof s==='undefined'?'error':s.logs.map(x=>x.t)])")+"\n";
        if(page=="rescue"){
            foreach(var sample in new[]{"recovery","ports","rescue-small"}){
                if(sample=="recovery")await core.ExecuteScriptAsync(@"(()=>{
                    const d={serial:'DEMO-23456',product:'OP5551L1',model:'PGP110',mode:'recovery',source:'Recovery 属性 · 模拟设备',variant:'PGP110',brand:'OnePlus',Identified:true,increment:'PGP110_15.0.0.1500(CN01)',patch:'2026-05-01'};
                    const hits=s.init.roms.filter(m=>m.device===d.product).map(m=>m.i);
                    applyScan({devices:[d],current:d,hits});render();
                })()");
                if(sample=="ports")await core.ExecuteScriptAsync("applyScan({devices:[],current:null,hits:[]});s.rescueTab='ports';s.ports=[];s.portTime='--';f.chipModel='骁龙 870';render()");
                if(sample=="rescue-small"){app.ClientSize=new System.Drawing.Size(920,635);await core.ExecuteScriptAsync("s.rescueTab='device';render()");}
                await Task.Delay(300);
                using(var fs=File.Create(sample+".png"))await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,fs);
                report+=sample+" "+await core.ExecuteScriptAsync("[document.querySelector('main').scrollWidth-document.querySelector('main').clientWidth,document.querySelector('#screen').innerText.slice(0,140)]")+"\n";
            }
            app.ClientSize=new System.Drawing.Size(1240,820);
        }
      }
      app.ClientSize=new System.Drawing.Size(1240,820);
      await Task.Delay(220);
      report+="hub "+await core.ExecuteScriptAsync(@"(()=>{
          goto('home');const contact=document.querySelector('.supportStrip')?.innerText.includes('东禾OoO');
          goto('desk');document.querySelector('[data-do=""deskAction:manual""]').click();
          document.querySelector('#modal [data-do=""deskAction:insert:0""]').click();
          const line=document.querySelector('#cmdLine').value;
          goto('root');const count=document.querySelector('[data-key=manager]').options.length;
          s.hubTab='packages';goto('hub');const items=document.querySelectorAll('[data-do^=""hubAction:package:""]').length;
          s.dev={serial:'PRIVATE',mode:'device',product:'demo',model:'dummy',release:'15'};
          privacyCard();const privateOk=!modal.innerText.includes('PRIVATE')&&!s.card.includes('PRIVATE');modal.close();s.dev=null;
          f.brand='lenovo';goto('unlock');const lenovoUi=document.querySelector('#screen').innerText.includes('sn.img');
          f.brand='moto';goto('unlock');const motoUi=document.querySelector('#screen').innerText.includes('Unlock Data');
          return [contact,line,count,items,privateOk,s.init.bundles.length,lenovoUi,motoUi];
      })()")+"\n";
      report+="model "+await core.ExecuteScriptAsync("goto('home');[!!document.querySelector('#sprout canvas'), document.querySelector('.art img').naturalWidth, document.querySelector('.brand img').naturalWidth]")+"\n";
      report+="catalogue "+await core.ExecuteScriptAsync(@"(()=>{
          goto('home');document.querySelector('[data-do=catalog]').click();
          const box=document.querySelector('#lookup');box.value='小米 13';box.dispatchEvent(new Event('input',{bubbles:true}));
          const match=document.querySelector('#matches').innerText.includes('2211133');
          document.querySelector('#matches [data-do^=usemodel]').click();
          return [match,s.init.catalog.length,s.page,f.brand,document.querySelector('#screen').innerText.includes('小米社区教程')];
      })()")+"\n";
      report+="diagnose "+await core.ExecuteScriptAsync(@"(()=>{
          s.rescueTab='ai';goto('rescue');s.choice=null;f.phone='Pixel 8';
          return ['刷错 boot.img','OTA 更新失败','进水','驱动异常'].map(sym=>{f.symptom=sym;diagnose(false);return [s.plan.route,!!document.querySelector('[data-do=repair]')]});
      })()")+"\n";
      report+="firmware "+await core.ExecuteScriptAsync(@"(()=>{
          s.choice=null;const human=['小米 13 国行','红米 K40 国行','一加 12','小米 13','红米 Note 12 Turbo 国行'].map(x=>{f.phone=x;return fromDescription()?.sku||'manual'});
          const d={adbIdentity:true,variant:'fuxi',product:'fuxi',brand:'Xiaomi',region:'CN'};
          const hw=s.init.roms.filter(m=>exactHardware(m,d)).map(m=>m.sku);
          f.brand='oneplus';f.opSku='PJD110';goto('unlock');const direct=!!document.querySelector('[data-do=unlockNow]');
          goto('home');const el=document.querySelector('#sprout');const pre=document.querySelector('#petline').innerText;el.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter'}));const reacted=document.querySelector('#petline').innerText!==pre;
          return [human,hw,direct,reacted];
      })()")+"\n";
      report+="install "+await core.ExecuteScriptAsync(@"(()=>{
          const orig=s.init.ready;s.init.ready=false;s.list=[];s.dev=null;goto('home');let ok=document.querySelector('.hero').innerText.includes('开始配置');s.init.ready=orig;return ok;
      })()")+"\n";
      // UI-only mock. Neither the WebView bridge nor platform tools run during this sequence.
      await core.ExecuteScriptAsync(@"(async()=>{
          const saved=rpc, calls=[];
          try{
            const m=s.init.roms.find(x=>x.sku==='alioth'&&x.r==='CN');
            const fast={mode:'fastboot',serial:'UI-test',product:'alioth',slot:'a',userspace:'no',locked:'1'};
            const side={mode:'sideload',serial:'UI-test',product:'alioth',remembered:true};
            const scanData=d=>({devices:[d],current:d,hits:[m.i]});
            s.rescueTab='device';applyScan(scanData(fast));goto('rescue');f.current=m.v;
            rpc=async(op,q)=>{
              calls.push(op);
              if(op==='acquire')return {id:'demo',info:{product:m.c,hash:'test'},matched:true};
              if(op==='device'&&q.act==='recovery'&&q.single==='yes')return true;
              if(op==='scan')return scanData(side);
              if(op==='prepare'&&q.current===m.v&&q.serial===side.serial&&q.kind==='ota'&&q.hash==='test')
                return {token:'once',title:'模拟',product:m.c,mode:'sideload',phrase:'写入 alioth',serial:side.serial,warning:'测试'};
              if(op==='execute'&&q.consent==='yes'&&q.token==='once'&&q.phrase==='写入 alioth')return '模拟完成';
              throw Error('unexpected '+op);
            };
            await action('guided:'+m.i);
            if(calls.length||!modal.open)throw Error('download consent missing');
            await action('accept');
            const button=document.querySelector('[data-do=accept]');
            if(!button?.disabled||calls.includes('execute'))throw Error('write consent missing');
            const consent=document.querySelector('#consent'),phrase=document.querySelector('#phrase');
            consent.checked=true;consent.dispatchEvent(new Event('input',{bubbles:true}));
            if(!button.disabled)throw Error('missing phrase');
            phrase.value='写入 alioth';phrase.dispatchEvent(new Event('input',{bubbles:true}));
            if(button.disabled)throw Error('valid phrase rejected');
            await action('accept');
            window.flowResult=calls.join('>');
          }catch(e){window.flowResult='FAIL '+e.message+' '+calls.join('>')}
          finally{rpc=saved}
      })()");
      await Task.Delay(3000);
      report+="guided "+await core.ExecuteScriptAsync("window.flowResult")+"\n";
      await core.ExecuteScriptAsync(@"(async()=>{
          const saved=rpc, calls=[];
          try{
              modal.close();const d={serial:'DESK-TEST',mode:'fastboot',slot:'a',product:'fuxi',locked:'0',userspace:'no'};
              applyScan({devices:[d],current:d,hits:[]});s.files.cmd={id:'local',info:{type:'boot',name:'boot.img',size:16384,hash:'sample'}};
              f.part='init_boot';f.target='untouched';f.cmdKind='restore';f.line='fastboot flash boot @file';goto('desk');
              rpc=async(op,q)=>{
                calls.push(op);
                if(op==='console'&&q.line==='fastboot flash boot @file')return {route:'image',part:'boot',expected:''};
                if(op==='prepare'&&q.serial===d.serial&&q.product==='fuxi'&&q.file==='local'&&q.hash==='sample'&&q.part==='boot'&&q.kind==='restore')
                  return {token:'test',title:'模拟',product:d.product,mode:'fastboot',command:'mock flash',phrase:'写入 fuxi',serial:d.serial,warning:'测试'};
                if(op==='cancel')return true;
                if(op==='execute'&&q.token==='test'&&q.consent==='yes')return 'OK';
                throw Error('unexpected '+op);
              };
              await runLine();
              if(!modal.open||!modal.querySelector('[data-do=accept]')?.disabled)throw Error('missing confirmation');
              await action('close');await runLine();
              document.querySelector('#consent').checked=true;
              const field=document.querySelector('#phrase');field.value='写入 fuxi';field.dispatchEvent(new Event('input',{bubbles:true}));
              if(modal.querySelector('[data-do=accept]').disabled)throw Error('confirmation disabled');
              await action('accept');modal.close();
              if(f.part!=='init_boot'||f.target!=='untouched')throw Error('command overwrote independent panel');
              window.cmdFlow=calls.join('>');
          }catch(e){window.cmdFlow='FAIL '+e.message+' '+calls.join('>')}
          finally{rpc=saved}
      })()");
      await Task.Delay(400);
      report+="console "+await core.ExecuteScriptAsync("window.cmdFlow")+"\n";
      File.WriteAllText("views.txt",report);
    }catch(Exception ex){File.WriteAllText("startup-error.txt",ex.ToString());}
    finally{app.Close();}
  }
}
}
