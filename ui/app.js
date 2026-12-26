'use strict';
const $=s=>document.querySelector(s), $$=s=>[...document.querySelectorAll(s)];
const esc=v=>String(v??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const paths={
 home:'M3 4h7v8H3z M14 4h7v5h-7z M3 16h7v5H3z M14 13h7v8h-7z',
 phone:'M8 2h8q3 0 3 3v14q0 3-3 3H8q-3 0-3-3V5q0-3 3-3 M10 5h4 M11 19h2',
 apps:'M5 3h3q2 0 2 2v3q0 2-2 2H5q-2 0-2-2V5q0-2 2-2 M14 6.5l3.5-3.5L21 6.5 17.5 10z M5 14h3q2 0 2 2v3q0 2-2 2H5q-2 0-2-2v-3q0-2 2-2 M17.5 14a3.5 3.5 0 1 1-.01 0',
 files:'M2 7q0-3 3-3h5l3 3h6q3 0 3 3v7q0 3-3 3H5q-3 0-3-3z M2 10h20',
 rescue:'M10 3c1.1 6 2 7 8 8-6 1-7 2-8 8-1-6-2-7-8-8 6-1 7-2 8-8Z M19 2v5 M16.5 4.5h5 M19 16v5 M16.5 18.5h5',
 unlock:'M6 10h12q2 0 2 2v7q0 2-2 2H6q-2 0-2-2v-7q0-2 2-2 M7 10V7a5 5 0 0 1 9.8-1.5 M12 14v3',
 root:'M5 9h15 M4 15h15 M10 4 7 20 M17 4l-3 16',
 ota:'M13.5 2 4 14h7l-1 8 10-12h-7.5l1-8Z',
 check:'M12 2Q8 5 3.5 5.5v6Q4 18 12 22q8-4 8.5-10.5v-6Q16 5 12 2Z M8 12l3 3 5-6',
 log:'M3 11a9 9 0 1 1 2 7 M3 5v6h6 M12 7v6l3 2',
 settings:'M9 5 10 2h4l1 3 2 1 3-.4 2 3.4-2 2v2l2 2-2 3.4-3-.4-2 1-1 3h-4l-1-3-2-1-3 .4L2 15l2-2v-2L2 9l2-3.4 3 .4z M12 8.5a3.5 3.5 0 1 0 .01 0',
 moon:'M20.7 14A9 9 0 0 1 10 3.3 9 9 0 1 0 20.7 14Z',sun:'M12 7a5 5 0 1 0 .01 0 M12 2v1 M12 21v1 M2 12h1 M21 12h1 M5 5l1 1 M18 18l1 1 M5 19l1-1 M18 6l1-1',
 help:'M12 2a10 10 0 1 0 .01 0 M9 9a3 3 0 1 1 4 3q-1 .5-1 2 M12 17h.01',ok:'M12 2a10 10 0 1 0 .01 0 M7.5 12l3 3 6-6',
 info:'M12 2a10 10 0 1 0 .01 0 M12 11v5 M12 7h.01',refresh:'M20 10a8.2 8.2 0 0 0-14-4L3 9m0-5v5h5 M4 14a8.2 8.2 0 0 0 14 4l3-3m0 5v-5h-5',
 arrow:'M9 6l6 6-6 6',out:'M7 17 18 6M7 6h11v11',x:'M6 6l12 12 M6 18 18 6',usb:'M12 20V3 M9 6l3-3 3 3 M5 9v3l7 5 M19 8v3l-7 4 M4 8h2v2H4zM18 7h2v2h-2z M12 19a1.5 1.5 0 1 1-.01 0',
 download:'M12 3v12 M7 10l5 5 5-5 M4 15v4q0 2 2 2h12q2 0 2-2v-4',plus:'M5 12h14 M12 5v14',copy:'M8 8h13v13H8z M16 5V3H3v13h2',book:'M12 6Q6 3 2 5v14q5-2 10 1 5-3 10-1V5q-5-2-10 1v14'
};
const icon=(k,n=19)=>`<svg width="${n}" height="${n}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${paths[k]}"/></svg>`;
paths.firmware='M2 8q0-4 5-4h10q5 0 5 4v8q0 4-5 4H7q-5 0-5-4z M2 14h20 M6 17h.2 M12 6v5 M9 9l3 3 3-3';
const pages={firmware:'固件中心',home:'设备概览',phone:'设备工具',apps:'应用管理',files:'文件与备份',rescue:'智能救砖',unlock:'解锁 BL',root:'Root 助手',ota:'OTA 刷机',check:'镜像校验',log:'操作日志',settings:'工具箱设置'};
const s={page:'home',init:{},list:[],dev:null,serial:'',scanning:false,busy:false,logs:[],auto:true,last:'',first:true,tools:{},files:{},form:{brand:'mi',part:'init_boot',kind:'root',api:'https://api.deepseek.com',model:'deepseek-flash',provider:'deep'},models:[],apps:null,plan:null};
const f=s.form, modes={device:'ADB 已连接',fastboot:'Fastboot',unauthorized:'等待授权',offline:'设备离线',sideload:'Sideload',recovery:'Recovery',rescue:'Rescue',authorizing:'正在授权'};
const pending=new Map();let seq=0;
function rpc(op,params={}){return new Promise((resolve,reject)=>{const id=String(++seq);pending.set(id,{resolve,reject});window.chrome.webview.postMessage({...params,op,id})})}
window.chrome.webview.addEventListener('message',({data})=>{if(data.progress){$('#progress').textContent=data.progress;return}const t=pending.get(data.id);if(t){pending.delete(data.id);data.error?t.reject(new Error(data.error)):t.resolve(data.value)}});
const btn=(a,t,k='',cls='soft',extra='')=>`<button class="${cls}" data-do="${esc(a)}" ${extra}>${k?icon(k,17):''}${esc(t)}</button>`;
const ib=(a,k,title)=>`<button class="icon" data-do="${a}" title="${esc(title)}" aria-label="${esc(title)}">${icon(k)}</button>`;
const link=(k,t)=>btn('link:'+k,t,'out','link');
const go=(p,t,k='',cls='soft')=>btn('go:'+p,t,k,cls);
const notice=(t,w=false)=>`<div class="notice ${w?'warn':''}">${icon('info',18)}<div>${esc(t)}</div></div>`;
const steps=rows=>rows.map((t,i)=>`<div class="step"><span class="num">${i+1}</span><div>${esc(t)}</div></div>`).join('');
const facts=rows=>`<div class="facts">${rows.map(([a,b])=>`<span>${esc(a)}</span><span>${esc(b||'—')}</span>`).join('')}</div>`;
const panel=(title,body,add='',cls='')=>`<section class="panel ${cls}"><div class="split"><h2>${esc(title)}</h2>${add}</div>${body}</section>`;
const cols=(a,b)=>`<div class="columns"><div>${a}</div><div>${b}</div></div>`;
const row=(...v)=>'<div class="row">'+v.join('')+'</div>', actions=(...v)=>'<div class="actions">'+v.join('')+'</div>';
const input=(k,t,ph='',type='text',size=200)=>`<label class="field" for="${k}">${t}</label><input id="${k}" data-key="${k}" type="${type}" autocomplete="off" spellcheck="false" maxlength="${size}" placeholder="${esc(ph)}" value="${esc(f[k])}">`;
const options=(values,val)=>values.map(([id,t])=>`<option value="${esc(id)}" ${id===val?'selected':''}>${esc(t)}</option>`).join('');
const select=(k,t,values)=>`<label class="field" for="${k}">${t}</label><select id="${k}" data-key="${k}">${options(values,f[k])}</select>`;
const box=(k,t,checked=false)=>`<label class="option"><input type="checkbox" id="${k}" ${checked?'checked':''}><span>${esc(t)}</span></label>`;
const mask=v=>v?.length>5?'•••• '+v.slice(-5):v;
const nameOf=d=>d?.model||d?.display||d?.product||modes[d?.mode]||'Android 设备';
const deviceMode=d=>d?.userspace==='yes'?'Fastbootd':modes[d?.mode]||d?.mode;
function toast(t){let el=document.createElement('div');el.className='toast';el.textContent=t;$('#toasts').append(el);setTimeout(()=>el.remove(),3000)}
function log(t,bad=false){s.logs.unshift({time:new Date().toTimeString().slice(0,8),t,bad});s.logs.length=Math.min(s.logs.length,300);if($('#activity'))$('#activity').innerHTML=logs(s.page==='home'?3:300)}
const logs=n=>s.logs.slice(0,n).map(x=>`<div class="log ${x.bad?'bad':''}">${icon(x.bad?'info':'ok',16)}<time>${x.time}</time><span>${esc(x.t)}</span></div>`).join('')||'<p>本次会话暂无记录</p>';
const modal=$('#modal');
function modalOpen(title,html,foot='',fn=null){
 modal.oninput=null;modal.innerHTML=`<div class="split"><h2>${esc(title)}</h2>${ib('close','x','关闭')}</div>${html}${foot||actions(btn('close','知道了','','primary'))}`;
 if(!modal.open)modal.showModal();modal.scrollTop=0;s.accept=fn;
}
function output(title,t,extra=''){modalOpen(title,`<pre>${esc(t)}</pre>`,actions(extra,btn('close','关闭','','primary')))}
function ask(title,html,button,fn,danger=false){modalOpen(title,html,actions(btn('close','取消'),btn('accept',button,'',danger?'danger':'primary')),fn)}
async function job(title,fn,detail='请稍候，操作完成后会显示结果'){
 if(s.busy)return;s.busy=true;$('#busy').hidden=false;$('#task').textContent=title;$('#progress').textContent=detail;
 try{return await fn()}finally{$('#busy').hidden=true;s.busy=false}
}
function fail(e){log(pages[s.page]+' · 操作未完成，请检查错误提示',true);output('操作未完成',e.message||String(e))}
function goto(page){if(!pages[page])return;modal.close();s.page=page;$('main').scrollTop=0;render();if(page==='rescue'&&s.rescueTab==='ports')readPorts()}
function render(){
 $('#title').textContent=pages[s.page];
 const nav=p=>`<button title="${pages[p]}" data-do="go:${p}" class="${s.page===p?'on':''}">${icon(p)}<span>${pages[p]}</span>${p==='rescue'?'<b class="aitag">AI</b>':p==='settings'?'<small class="version">donghe</small>':''}</button>`;
 $('#nav').innerHTML='<div class="label">工作台</div>'+['home','desk','hub','phone','apps','files'].map(nav).join('')+'<div class="label">刷机与修复</div>'+['rescue','deep','firmware','unlock','root','ota','check'].map(nav).join('');
 $('#navbottom').innerHTML=nav('log')+nav('settings');header();
 $('#screen').innerHTML=views[s.page]();afterRender();
}
function header(){
 $('#headbuttons').innerHTML=ib('deskAction:openCmd','desk','独立 CMD 命令行')+ib('hubAction:privacy','check','隐私展示卡')+ib('theme',document.documentElement.classList.contains('dark')?'sun':'moon','切换主题')+ib('help','help','连接指南');
 $('#connection').innerHTML=`<i class="dot ${s.init.ready&&s.auto&&!s.error?'live':''}"></i>${s.list.length?btn('devices',s.dev?nameOf(s.dev)+' · '+deviceMode(s.dev):'请选择设备','','text'):esc(s.error?'检测异常':!s.init.ready?'等待配置':s.auto?'自动检测中':'已暂停检测')}`;
}
async function scan(manual=false){
 if(s.scanning||s.busy||!s.init.ready)return;
 s.scanning=true;
 try{
  const data=await rpc('scan',{serial:s.serial});
  s.list=data.devices;s.dev=data.current;s.error='';
  const d=s.dev;s.serial=d?.serial||'';
 const signature=JSON.stringify([s.list,data.warning]);
 applyScan(data);
  if(s.first||signature!==s.last){
   s.first=false;s.last=signature;s.apps=null;s.patches=null;
   log(d?'已识别 '+nameOf(d)+' · '+deviceMode(d):s.list.length?'检测到多台设备，请选择目标':'USB 检测完成，等待设备连接');
   if(d?.product && !f.target)f.target=d.product;
   if(d?.product && s.bound && s.bound!==d.serial){s.files.image=null;s.files.ota=null;s.files.original=null;s.files.cmd=null;s.files.unlock=null;s.motoData='';f.motoKey='';f.cmdHash='';s.env=null;f.opSku='';s.romIndex=null;s.plan=null;f.target=d.product;f.hash='';f.phone=d.model||d.product;s.choice=null;s.userBrand=false;f.pixel='';f.brandmodel=''}
   if(d?.product)s.bound=d.serial;
   if(d?.product && !f.phone)f.phone=d.model||d.product;
   if(d?.product && !s.userBrand){
    if(d.brand?.toLowerCase()==='oneplus' && s.init.oneplus.some(m=>m.ids.includes(d.model)))f.opSku=d.model;
    if(s.init.pixels.includes(d.product)){f.brand='pixel';f.pixel=d.product;f.part=partFor(d.product)}
    else if(candidates(d).length){const matches=candidates(d);f.brand=brandKey(matches[0]);s.choice=matches.length===1?matches[0]:null;f.brandmodel=s.choice?s.choice.brand+' '+s.choice.name:d.model;}
    else {const b=(d.brand+' '+d.model).toLowerCase();f.brand=brands.find(x=>x[2]&&x[2].test(b))?.[0]||'other'}
   }
   if(d?.product && s.page==='firmware' && !s.manualRom)matchRom(false);
   if(!$('#screen').contains(document.activeElement)||!['INPUT','TEXTAREA','SELECT'].includes(document.activeElement.tagName))render();
  }else if(manual||s.page==='phone'){if(!modal.open && !document.activeElement.matches('input,select,textarea'))render()}
  header();if(manual)toast(d?'已更新设备状态':s.list.length?'请指定目标设备':'尚未发现设备');
 }catch(e){if(!s.error)log('检测失败，请检查 Android 工具和驱动',true);s.error=e.message;s.dev=null;s.list=[];s.hits=[];s.first=true;header();if(['home','phone','rescue','firmware'].includes(s.page))render();if(manual)throw e}
 finally{s.scanning=false}
}
function devices(){
 modalOpen('切换目标设备',s.list.map((d,i)=>`<div class="split listitem"><div>${esc(nameOf(d))}<p>${esc(deviceMode(d))} · ${esc(d.serial)}</p></div>${btn('choose:'+i,d.serial===s.serial?'当前设备':'选择')}</div>`).join('')+notice('刷机和解锁时请仅连接目标手机，断开其他设备和模拟器。'));
}
function help(){
 modalOpen('连接指南',steps(['使用支持数据传输的 USB 线直接连接电脑。首次使用请安装 Android 平台工具和对应品牌的 USB 驱动。','手机正常开机时，开启开发者选项中的 USB 调试，解锁屏幕后核对并允许本机调试。','无法开机时，可按厂商说明进入 Bootloader 或 Recovery。刷 OTA 前先让工具识别代号，再切换到 Apply update from ADB。','如果 Windows 能识别但检测不到设备，检查设备管理器的驱动，关闭其他刷机软件并更换 USB 接口。'])+row(link('drivers','USB 驱动'),link('adb','ADB 文档'),link('keys','Pixel 按键表')),actions(hubBtn('tab:driver','安装驱动','usb'),go('settings','工具箱设置'),btn('close','完成','','primary')));
}
const shortcuts=[['rescue','免调试 · 9008 / MTK','#8065df'],['deep','9008 / MTK / 字库备份','#d46694'],['unlock','小米 / 一加 / 联想 / 国产','#159c85'],['root','面具与镜像','#dc8c2a'],['firmware','匹配官方版本','#4786e0'],['desk','独立 CMD · ADB / FB','#4786e0'],['hub','驱动 · 投屏 · 解包 · APK','#159c85'],['files','传输与导出','#e38740']];
function home(){
 let d=s.dev,ready=s.init.ready,err=s.error,multi=!d&&s.list.length;
 let title=err?'设备检测异常':!ready?'配置 Android 工具':multi?'选择目标设备':d?nameOf(d):'等待设备连接';
 let text=err?'请检查平台工具是否可用，或重新检测。':!ready?'首次使用，请安装或指定 ADB 与 Fastboot。':multi?'检测到多台设备，先选择要管理的手机。':!d?'无法开机？直接连接 Fastboot 或 Recovery，无需提前开启 USB 调试。':d.mode==='unauthorized'?'请解锁手机并允许这台电脑进行 USB 调试。':[d.product,d.release?'Android '+d.release:'',d.slot?'槽位 '+d.slot.toUpperCase():'',d.battery?d.battery+'% 电量':'',mask(d.serial)].filter(Boolean).join('  ·  ');
 return `<section class="hero">${$('#art').innerHTML}<div class="hero-copy">
 <div class="state">${icon(d?'phone':'usb',15)}${d?esc(deviceMode(d)):ready?'USB 连接':'首次使用'}</div>
 <h2>${esc(title)}</h2><p>${esc(text)}</p>
 ${actions(!ready?go('settings','开始配置','settings','primary'):multi?btn('devices','选择设备','phone','primary'):d&&['fastboot','sideload','recovery'].includes(d.mode)?go('rescue','进入救砖','rescue','primary'):d?go('phone','设备详情','phone','primary'):btn('scan','重新检测','refresh','primary'),d?btn('scan','重新检测','refresh'):btn('help','连接指南','book'))}
 </div></section>
 ${supportStrip()}
 <div class="split sectionhead"><h2>快捷功能</h2>${row(btn('catalog','机型库','book','text'),btn('sources','资源中心','download','text'))}</div>
 <div class="quick">${shortcuts.map(([page,desc,c])=>`<button class="tile" data-do="go:${page}"><span class="glyph" style="--c:${c}">${icon(page,24)}</span><div><b>${pages[page]}</b><small>${desc}</small></div></button>`).join('')}</div>
 <div class="homeBottom">${panel('最近记录','<div id="activity">'+logs(3)+'</div>',go('log','查看全部','arrow','text'),'recent')}${sproutCard()}</div>`;
}
function sources(){
 modalOpen('资源中心',[
 ['社区资料',[['community','萤火虫'],['mouzei','某贼的公开项目'],['coolapk','酷安'],['lian','可怜太可怜']]],
 ['Android 开发工具',[['sdk','平台工具'],['drivers','厂商 USB 驱动'],['bl','解锁规范']]],
 ['固件与官方恢复',[['pixel','Pixel 完整 OTA'],['factory','原厂镜像'],['flash','Android Flash Tool']]],
 ['恢复教程',[['vivoGuide','vivo 原厂恢复'],['oppoGuide','OPPO Recovery'],['sideload','Sideload 限制'],['fastbootSpec','Fastboot 协议']]],
 ['品牌支持',[['mi','小米解锁'],['oneplus','一加'],['lenovoUnlock','联想 ZUI 解锁'],['lenovo','联想支持'],['moto','摩托罗拉解锁'],['oppo','OPPO'],['realme','真我 realme'],['vivo','vivo'],['nubia','努比亚 / 红魔'],['zte','中兴'],['meizu','魅族'],['honor','荣耀'],['huawei','华为'],['samsung','三星']]],
 ['社区与文档',[['magisk','Magisk'],['guide','修补说明'],['payloadDumper','payload-dumper-go'],['lineage','LineageOS'],['flasher','PixelFlasher']]]
 ].map(([t,a])=>'<div class="divider"></div><h3>'+t+'</h3>'+actions(...a.map(x=>link(...x)))).join('')+notice('链接在系统浏览器中打开。按具体机型、地区与系统版本核对来源。'));
}


function summary(){
 let d=s.dev;
 return panel('当前设备',d?facts([['型号',nameOf(d)],['连接模式',deviceMode(d)],['产品代号',d.product],['序列号',mask(d.serial)],['Bootloader',d.locked==='0'?'已解锁':d.locked==='1'?'已锁定':'未知'],['当前槽位',d.slot?.toUpperCase()],['构建版本',d.build]])+(d.remembered?notice('产品代号来自本次连接中同一序列号的历史识别结果。'):''):`<p>${esc(s.error||(!s.init.ready?'尚未配置 Android 平台工具。':s.list.length?'检测到多台设备，点击右上角选择。':'尚未识别到设备，请通过 USB 连接手机。'))}</p>`,
 !s.init.ready?go('settings','配置','','text'):ib('scan','refresh','刷新设备'));
}
const deviceBtn=(a,t)=>btn('dev:'+a,t);
const opens=()=>btn('open:exports','打开导出目录','files','text');
function phonePage(){
 let d=s.dev;
 return cols(panel('设备信息',d?facts([['设备型号',nameOf(d)],['厂商',d.brand],['序列号',d.serial],['产品代号',d.product],['连接模式',deviceMode(d)],['系统版本',d.release?'Android '+d.release:''],['处理器架构',d.abi],['构建版本',d.increment||d.build||d.os],['Bootloader 版本',d.loader],['SKU',d.bootSku],['处理器',d.soc],['防回滚值',d.anti],['安全补丁',d.patch],['电池电量',d.battery?d.battery+'%':''],['启动槽位',d.slot],['BL 状态',d.locked==='0'?'已解锁':d.locked==='1'?'已锁定':'未知'],['OEM 解锁许可',d.ability==='1'?'允许':d.ability==='0'?'不允许':'未知']]):notice('连接后自动读取设备信息。不同连接模式能读取的字段有所不同。')+row(btn('help','查看连接指南','book')),btn('scan','重新检测','refresh','text'))+
 panel('快速查询',row(deviceBtn('battery','电池详情'),deviceBtn('storage','存储空间'),deviceBtn('display','屏幕参数'),hubBtn('env','设备环境'),btn('blInfo','查高通 / 联发科 BL 状态','unlock'))),
 panel('重启与槽位',`<p>请先保存手机上的工作。不同品牌支持的模式有所差异。</p>`+actions(deviceBtn('reboot','正常启动'),deviceBtn('loader','Bootloader'),deviceBtn('recovery','Recovery'),deviceBtn('fastbootd','Fastbootd'),deviceBtn('edl','9008 (EDL)'))+
  (d?.mode==='fastboot'?actions(deviceBtn('slotA','切换 A 槽'),deviceBtn('slotB','切换 B 槽')):'')+actions(deskBtn('openCmd','打开独立 CMD 窗口','desk','link')))+
 panel('本地采集',row(deviceBtn('shot','截取屏幕'),deviceBtn('logcat','导出系统日志'))+notice('截图和最近 500 行系统日志可能含有隐私信息。文件仅保存在本机，分享前请检查。')+opens()));
}
function fileInfo(k,type,label){
 const file=s.files[k],a=file?.info;
 return btn('pick:'+k+':'+type,a?a.name:label,a?'refresh':'plus','file')+(a?`<div class="split"><span class="muted">${(a.size/1048576).toFixed(2)} MB · ${esc(a.type==='file'?'普通文件':a.type)}${a.header>=0?' · v'+a.header:''}</span>${btn('copy:'+k,'复制 SHA-256','copy','text')}</div><div class="mono">${esc(a.hash)}</div>${a.product?facts([['目标代号',a.product],['目标构建',a.build],['安全补丁',a.patch]]):''}${a.problem?notice(a.problem,true):''}`:'');
}
function appList(){
 if(!s.apps)return '<p>读取已授权设备上安装的第三方应用，点击包名右侧按钮可在手机上管理权限和存储。</p>';
 const list=s.apps.filter(p=>p.toLowerCase().includes((f.search||'').toLowerCase()));
 return list.length?list.map(p=>`<div class="split listitem"><span>${esc(p)}</span>${btn('app:'+p,'在手机查看','out','text')}</div>`).join(''):'<p>未找到相关应用。</p>';
}
function apps(){
 return cols(panel('第三方应用',`<input data-key="search" value="${esc(f.search)}" placeholder="按包名搜索"><div id="packages" style="margin-top:12px">${appList()}</div>`,btn('dev:apps','读取应用','refresh','text')),
 panel('安装 APK',fileInfo('apk','apk','选择 APK 文件')+notice('仅安装来源可信的单个 APK。请在手机上检查安装提示。',true)+btn('dev:install','确认安装','apps','primary'))+summary());
}
function filesPage(){
 return cols(panel('备份到电脑','<p>将共享存储中的指定目录复制到独立的时间戳文件夹，原文件保留在手机上。请先检查电脑剩余空间。</p>'+[
 ['dcim','相机照片与视频','DCIM'],['pictures','图片与截图','Pictures'],['documents','文档','Documents'],['downloads','下载内容','Download']
 ].map(([k,t,p])=>`<div class="split listitem"><div>${t}<p>/sdcard/${p}</p></div>${btn('dev:'+k,'导出','download')}</div>`).join('')+notice('不包含应用私有数据、联系人或系统设置。解锁前请额外使用厂商备份，并在电脑上打开文件验证。',true),opens())+
 panel('发送到手机','<p>发送至 Download，自动添加 Donghe 和时间戳前缀，文件名中的特殊字符会替换为下划线。</p>'+fileInfo('push','all','选择本地文件')+btn('dev:push','发送文件','files','primary')),summary()+panel('备份位置','<div class="mono">'+esc(s.init.home)+'\\exports</div>'+opens()));
}
function checkPage(){
 return cols(panel('文件指纹',fileInfo('verify','all','选择 IMG、ZIP、APK 或其他文件')+input('expected','预期 SHA-256','粘贴来自可信发布页的 64 位十六进制值','text',64)+actions(btn('verify','比对校验值','check','primary'))+'<div id="verdict"></div>'),
 panel('能检查什么',steps(['计算整个文件的 SHA-256，与可信发布方给出的值逐字比对。','解析 Android 启动镜像头或 OTA 元数据，显示结构与目标代号。','相同校验值只能说明文件一致。设备匹配、来源可信和防回滚要求仍需分别核对。'])));
}
const brands=[['pixel','Google Pixel'],['mi','小米 / Redmi / POCO / 黑鲨',/xiaomi|redmi|poco|blackshark/],['oneplus','一加 OnePlus',/oneplus/],['lenovo','联想 / 拯救者 / 小新',/lenovo|zuk|legion|xiaoxin/],['moto','摩托罗拉 Motorola',/motorola|moto/],['oppo','OPPO / 真我 realme',/oppo|realme/],['vivo','vivo / iQOO',/vivo|iqoo/],['nubia','努比亚 / 红魔 / 中兴',/nubia|redmagic|zte/],['meizu','魅族 Meizu',/meizu/],['honor','荣耀 Honor',/honor/],['huawei','华为 Huawei',/huawei/],['samsung','三星 Galaxy',/samsung/],['other','其他 Android 设备']];
const pixelNames=['3a','3a XL','4','4 XL','4a','4a 5G','5','5a','6','6 Pro','6a','7','7 Pro','7a','Fold','Tablet','8','8 Pro','8a','9','9 Pro','9 Pro XL','9 Pro Fold','9a'];
const partFor=code=>s.init.pixels.indexOf(code)>=11?'init_boot':'boot';

const brandKey=m=>m.brand==='Google'&&s.init.pixels.includes(m.code)?'pixel':({Xiaomi:'mi',OnePlus:'oneplus',Lenovo:'lenovo',ZUK:'lenovo',Motorola:'moto',OPPO:'oppo',Realme:'oppo',Nubia:'nubia',ZTE:'nubia',Meizu:'meizu',Honor:'honor',Samsung:'samsung',Huawei:'huawei'})[m.brand]||'other';
const searchKey=t=>String(t||'').toLowerCase().replace(/小米/g,'xiaomi').replace(/一加/g,'oneplus').replace(/联想/g,'lenovo').replace(/拯救者/g,'legion').replace(/小新/g,'xiaoxin').replace(/摩托罗拉|摩托/g,'motorola').replace(/努比亚/g,'nubia').replace(/红魔/g,'redmagic').replace(/中兴/g,'zte').replace(/真我/g,'realme').replace(/荣耀/g,'honor').replace(/黑鲨/g,'blackshark').replace(/三星/g,'samsung').replace(/谷歌/g,'google').replace(/华为/g,'huawei').replace(/红米/g,'redmi').replace(/索尼/g,'sony').replace(/魅族/g,'meizu').replace(/锤子|坚果/g,'smartisan').replace(/[\s._-]/g,'');
function candidates(d){
 if(!d?.product)return [];
 const matches=s.init.catalog.filter(m=>m.code.toLowerCase()===d.product.toLowerCase());
 const exact=matches.find(m=>m.ids.split(' / ').includes(d.model)&&d.model);
 return exact?[exact]:matches;
}
function catalogResults(query){
 const key=searchKey(query),items=s.init.catalog.map((m,i)=>({...m,i})).filter(m=>searchKey([m.brand,m.name,m.code,m.ids].join(' ')).includes(key));
 if(!key&&s.dev?.product)items.sort((a,b)=>Number(b.code===s.dev.product)-Number(a.code===s.dev.product));
 if(key)items.sort((a,b)=>Number(searchKey(b.code)===key)-Number(searchKey(a.code)===key));
 return `<p>共 ${items.length} 条 · 机型资料仅供核对，收录不代表可解锁。</p>`+items.map(m=>`<div class="listitem split"><div><h3>${esc(m.brand+' '+m.name)}</h3><p>${esc(m.code)}${m.ab?' · A/B':''}${m.ids?' · '+esc(m.ids):''}</p></div><div class="row">${btn('wiki:'+m.code,'资料','out','text')}${btn('usemodel:'+m.i,'选择')}</div></div>`).join('');
}
function catalogue(){
 modalOpen('离线机型库',`<p>LineageOS Wiki · CC BY-SA 3.0 · ${s.init.catalog.length} 条设备记录</p><input id="lookup" autocomplete="off" placeholder="搜索品牌、型号、编号或代号，例如 小米 13、PJD110"><div id="matches">${catalogResults('')}</div>`,actions(btn('close','关闭')));
 $('#lookup').focus()
}
function useModel(i){
 const m=s.init.catalog[i];if(!m)return;
 s.userBrand=true;s.choice=m;f.brand=brandKey(m);f.pixel=f.brand==='pixel'?m.code:'';f.brandmodel=m.brand+' '+m.name;
 f.phone=f.brandmodel+' ('+m.code+')';s.plan=null;
 if(brandKey(m)==='oneplus'){const ids=m.ids.split(' / ');f.opSku=ids.includes(s.dev?.model)?s.dev.model:ids.length===1?ids[0]:''}
 if(s.page==='rescue'){s.rescueTab='ai';modal.close();render()}else goto('unlock');
}
function modelNote(){
 const m=s.choice;
 if(!m)return '';
 return notice(m.code+' · '+(m.ids||m.brand+' '+m.name)+(s.dev?.product&&s.dev.product!==m.code?' · 与当前设备不匹配，请核对型号。':''),!!(s.dev?.product&&s.dev.product!==m.code))+btn('wiki:'+m.code,'查看此机型的社区资料','out','link')
}
const target=()=>input('target','设备代号','需要与设备报告的产品代号完全相同','text',64);
function root(){
 const restore=f.kind==='restore';if(!restore&&f.manager==='apatch')f.part='boot';
 return managerStrip()+cols(panel('启动镜像写入',select('kind','操作',[['root','安装 Root · '+managerName()+' 修补镜像'],['restore','恢复原厂 boot / init_boot']])+`<div class="line"><div>${target()}</div><div>${select('part','目标分区',!restore&&f.manager==='apatch'?[['boot','boot']]:[['init_boot','init_boot'],['boot','boot']])}</div></div>`+
 fileInfo('image','img',restore?'选择同版本原厂 IMG':'选择在这台手机上修补的 IMG')+
 notice('仅支持已解锁的 A/B 设备。工具会检查镜像头、分区容量和当前槽位，无法仅凭文件判断固件版本。',true)+
 actions(btn('pre:'+f.kind,'写入预检','check','primary'),deviceBtn('loader','进入 Bootloader')))+
 panel('传送与取回',row(go('deep','9008 / MTK / ADB 提取镜像','deep'),hubBtn('tab:payload','从 OTA 解包提取镜像','firmware'),go('files','发送原厂镜像','files'),deviceBtn('patches','查找修补镜像'),hubBtn('env','检查设备环境'))+
 (s.patches?s.patches.map(n=>`<div class="split listitem">${esc(n)}${btn('pullpatch:'+n,'取回并选择','download','text')}</div>`).join('')||notice('未找到匹配的修补文件。可在上方直接选择本机镜像。'):'')+'<p>读取手机 Download 目录需要已授权的 ADB 连接。</p>'),
 summary()+panel(restore?'恢复前核对':'本机修补流程',steps(restore?['核实故障是否发生在修改启动镜像之后。','仅使用当前槽位所装固件的原始镜像。若改动过其他分区或版本不明，暂停并走官方恢复。']:['先完成官方解锁，取得本机当前版本的原厂镜像。','将原件发送到手机，在所选管理器中按项目文档修补。若机型不支持该镜像类型则停止。','取回修补结果，核对 boot 或 init_boot 分区后进入 Bootloader。写入后重启并在对应管理器中验证。'])+row(managerGuide(),link('factory','Pixel 固件'))));
}
function ota(){
 return cols(panel('完整 OTA 安装',btn('matchrom','自动匹配小米 / 红米 / 一加固件','firmware')+target()+fileInfo('ota','ota','选择官方完整 OTA ZIP')+otaTrust()+notice('仅接受带明确目标代号的完整 A/B 包。需使用原厂 Recovery，并核对地区、版本及防回滚要求。',true)+actions(btn('pre:ota','安装预检','check','primary'),deviceBtn('recovery','进入 Recovery')))+
 panel('下载 Pixel 完整包','<p>在 Google 发布页阅读并接受相关条款，复制目标版本的下载直链，同时将官方 SHA-256 填到上方。</p>'+input('otaurl','Google OTA 直链','https://dl.google.com/…','text',520)+actions(btn('download','下载并校验','download'),btn('open:downloads','下载目录','files','text')),link('pixel','官方发布页')),
 summary()+panel('恢复流程',steps(['在 Fastboot、Recovery 或系统中连接。无需预先开启系统 USB 调试。','切换至原厂 Recovery，选择 Apply update from ADB，等待识别为 Sideload。','选择匹配的完整包，确认后由工具执行传输。等待手机验证签名与安装完成，再按手机提示重启。'])+link('pixel','Pixel 恢复说明')));
}


const routeText={inspect:'检查连接与设备信息',ota:'进入完整 OTA 恢复',restore:'检查原厂启动镜像',service:'查看品牌支持渠道'};
function localPlan(){
 const text=f.symptom||'',mode=s.dev?.mode;
 if(/进水|摔|烧焦|鼓包|短路|冒烟|摔坏|异常发热|主板|9008|黑屏无反应|完全无反应/.test(text))return {route:'service',summary:'可能涉及硬件故障或底层故障，当前不适合自动刷写。',check:'停止反复上电。若有进液、鼓包或过热，断开供电并联系厂商检修。',stop:'未排除硬件异常前不要刷机、拆机或短接。'};
 if(/未授权|驱动|连不上|无法识别|找不到设备/.test(text)||['unauthorized','offline'].includes(mode))return {route:'inspect',summary:'连接或 ADB 授权可能尚未建立。',check:'查看电脑设备管理器，换数据线与 USB 接口。在手机上核准这台电脑的调试请求。',stop:'连接不稳定、设备身份不明时不要刷写。'};
 if(/模块|module|lsposed|zygisk/i.test(text))return {route:'inspect',summary:'新安装的模块可能与系统不兼容。',check:'若能安全启动，先备份，再用对应管理器停用最近安装的模块。记录模块名称和系统版本。',stop:'不要盲目重刷分区。无法进入安全模式时，先查机型文档或向厂商求助。'};
 if(/magisk|root|boot\.img|init_boot|修补|内核|启动镜像/i.test(text))return {route:'restore',summary:'启动镜像可能与当前固件不兼容。',check:'确认故障紧随启动镜像改动发生，并找到同版本未修改的原件。核对当前槽位及分区。',stop:'锁定、没有原件、版本不明或修改过多个分区时停止。不要重新上锁。'};
 if(/ota|更新|升级|系统包|sideload/i.test(text)||mode==='sideload')return {route:'ota',summary:'系统更新可能未完成，优先检查官方完整 OTA 恢复途径。',check:'核实原厂 Recovery 可用、代号与地区一致，下载官方同版或更新的完整包并核验哈希。',stop:'禁止降级。若只有增量包、没有可验证的完整包或设备代号不明，请暂停操作。'};
 return {route:'inspect',summary:'现有信息不足以确定故障分区。',check:'先记录能进的模式、系统构建号、最后一次改动及屏幕报错。能开机时先备份，无法开机时尝试查找原厂恢复说明。',stop:'无法识别型号或没有匹配的原厂包时，不要解锁、清空数据或反复试刷。'};
}

function repairCard(a){
 if(!a||!['ota','restore'].includes(a.route))return '';
 const d=s.dev,ota=a.route==='ota';
 const entry=ota?s.files.ota:s.files.original;
 const part=entry?.info.type,identified=!!(d?.product&&s.list.length===1);
 const correctMode=!!(d&&(ota?d.mode==='sideload':d.mode==='fastboot'&&d.userspace==='no'&&d.locked==='0'));
 const matching=!!(entry&&(ota?part==='ota'&&entry.info.product===d?.product:['boot','init_boot'].includes(part)));
 const indicators=[[identified,'单一设备与代号'],[correctMode,ota?'原厂 Recovery · Sideload':'解锁的 Bootloader'],[matching,ota?'完整 OTA 与代号':'启动镜像结构']];
 return panel('自动恢复',indicators.map(([ok,t])=>`<div class="row" style="margin:10px 0;font-size:13px;color:var(--${ok?'green':'muted'})">${icon(ok?'ok':'info',16)}${t}</div>`).join('')+
 (ota?suggestedRom()+fileInfo('ota','ota','选择官方完整 OTA ZIP')+otaTrust():
 fileInfo('original','img','选择未修改的原厂镜像')+select('part','核对目标分区',[['boot','boot'],['init_boot','init_boot']]))+
 notice(ota?'请先识别设备，再在原厂 Recovery 里选择 Apply update from ADB。':'必须是这台手机当前槽位、当前固件的原件。',true)+
 btn('repair','预检并确认恢复','check','primary'),'<span class="tag">确认后执行</span>');
}
function diagnosisPage(){
 const a=s.plan;
 const result=a?panel('诊断建议',`<h3>${esc(a.summary)}</h3><label class="field">先核实</label><p>${esc(a.check)}</p>${notice(a.stop,true)}${row(btn('route',routeText[a.route],'arrow','primary'),btn('sources','资源中心'))}`,`<span class="tag">${esc(a.engine)}</span>`):'';
 return cols(panel('描述故障',input('phone','手机品牌与型号','例如 红米 K40 国行、小米 13 国际版、一加 12','text',90)+
 `<label class="field" for="symptom">变砖前做了什么，现在有什么现象？</label><textarea rows="5" id="symptom" data-key="symptom" maxlength="1200" placeholder="写下系统版本、最后一次操作、屏幕提示和还能进入的模式。不要填写账号、密钥或 IMEI。">${esc(f.symptom)}</textarea><div class="chips">${['卡在开机画面','OTA 更新失败','刷入修补镜像后重启','仅能进 Fastboot','黑屏无反应'].map(t=>btn('chip:'+t,t,'','chip')).join('')}</div>`+
 actions(btn('matchrom','匹配固件','firmware'),btn('local','本地诊断','check',f.key||f.provider==='ollama'?'soft':'primary'),btn('ai','AI 分析','rescue',f.key||f.provider==='ollama'?'primary':'soft')),row(btn('catalog','机型库','book','text'),go('settings','模型设置','settings','text')))+result,
 summary()+(repairCard(a)||panel('诊断方式','<h3>本地规则</h3><p>无需联网，按故障描述和连接状态匹配恢复步骤。</p><div class="divider"></div><h3>AI 模型</h3><p>'+esc(f.model||'未选择模型')+' · '+(f.key?'已填入密钥':f.provider==='ollama'?'本机接口':'待配置')+'</p><p>发送前可核对内容。模型仅能建议恢复路线，工具会独立检查文件与设备，在你确认后执行。</p>')));
}
function settings(){
 return supportStrip()+cols(panel('AI 诊断接口',select('provider','服务商',[['deep','DeepSeek'],['ollama','Ollama · 本地'],['custom','自定义兼容接口']])+
 input('api','API 基址','https://…/v1')+input('key','API Key · 本次会话有效','本机模型可留空','password',1024)+
 (s.models.length?select('model','可用模型',s.models.map(m=>[m,m])):input('model','模型名称','可手动填写，或获取模型列表'))+
 actions(btn('models','获取模型列表','refresh','primary'),f.provider==='deep'?link('deep','申请密钥'):f.provider==='ollama'?link('ollama','获取 Ollama'):'')+
 notice('使用兼容 Chat Completions 的 JSON 输出接口。密钥不写入设置或日志。模型服务可能计费，切换地址会清空密钥。')),
 panel('Android 平台工具',(s.init.ready?'<div class="tag">已就绪</div><div class="mono">'+esc(s.init.folder)+'</div>':notice('缺少 ADB 和 Fastboot。可从 Google 安装或指定现有目录。',true))+
 row(btn('folder','指定目录','files'),btn('sdk','安装 37.0.3','download'),s.init.ready?btn('versions','版本信息','','text'):'')+actions(link('sdk','官方下载'),hubBtn('tab:driver','安装 USB 驱动','usb','link'))+box('auto','每 5 秒自动检测设备',s.auto))+
 panel('donghe','<p>Windows x64 · 内部版本 1.7.0</p><p>本地运行，不包含统计或遥测。操作记录只保留在本次会话。</p>'+actions(deskBtn('openCmd','独立 CMD','desk'),btn('sources','资源中心','book'),btn('theme','切换主题','moon'))));
}
const views={home,firmware,phone:phonePage,apps,files:filesPage,rescue,unlock,root,ota,check:checkPage,settings,log:()=>panel('本次会话','<div id="activity">'+logs(300)+'</div>',row(btn('save','导出日志','download'),btn('clear','清空','','text')))};
const tasks={reboot:'重启系统',loader:'进入 Bootloader',recovery:'进入 Recovery',fastbootd:'进入 Fastbootd',edl:'进入 9008 (EDL)',slotA:'切换到 A 槽',slotB:'切换到 B 槽',storage:'存储空间',display:'屏幕参数',battery:'电池详情',rootstate:'Root 状态',apps:'读取应用',app:'打开手机应用详情',install:'安装 APK',push:'发送文件',logcat:'导出系统日志',shot:'截取屏幕',dcim:'备份相机目录',pictures:'备份图片目录',documents:'备份文档目录',downloads:'备份下载目录',patches:'查找修补镜像',pullpatch:'取回修补镜像'};
function deviceOp(act,extra={},cmdFile=null){
 const d=s.dev;if(!d)throw Error('请先连接并选择设备。');
 const params={serial:d.serial,mode:d.mode,act,manager:f.manager,...extra},title=tasks[act],file=cmdFile||(act==='install'?s.files.apk:act==='push'?s.files.push:null);
 if(['install','push'].includes(act)&&!file)throw Error('请先选择本地文件。');
 if(file)Object.assign(params,{file:file.id,hash:file.info.hash});
 const run=async()=>{
  const result=await job(title,()=>rpc('device',{...params,yes:'yes'}));
  log(title+' · 命令完成');
  if(s.page==='desk')deskPrint(title,result);
  if(act==='apps'){s.apps=result;render()}
  else if(act==='patches'){s.patches=result;render()}
  else if(act==='pullpatch'){s.files.image=result;f.kind='root';render();toast('修补镜像已取回')}
  else if(act==='app')toast('请查看手机屏幕');
  else output(title,result,['dcim','pictures','documents','downloads','shot','logcat'].includes(act)?opens():'');
 };
 if(['install','push','reboot','loader','recovery','fastbootd','edl','slotA','slotB','logcat','dcim','pictures','documents','downloads'].includes(act))
  ask(title,facts([['设备',nameOf(d)],['序列号',d.serial],...(file?[['文件',file.info.name],['SHA-256',file.info.hash]]:[])])+notice(file?'请核对文件来源与目标设备。':act==='logcat'?'日志可能包含个人信息，仅保存到本机。':act==='edl'?'将请求设备重启至 9008 底层端口模式。进入后屏幕可能黑屏，需长按电源键或用官方工具退出。':act==='slotA'||act==='slotB'?'将切换当前活动启动槽位。切错未刷入系统的槽位可能导致无法开机。':['dcim','pictures','documents','downloads'].includes(act)?'将复制整个目录到电脑。请检查磁盘空间与隐私。':'将切换手机运行状态，请先保存工作。',true),'继续',run);
 else return run();
}
async function prepare(kind,rescue=false,cmdFile=null,cmdPart='',unlockBrand=''){
 const d=s.dev;if(!d)throw Error('需要已识别的设备，请先连接手机。');
 const file=cmdFile||(kind==='unlock'&&unlockBrand==='lenovo'?s.files.unlock:kind==='ota'?s.files.ota:rescue?s.files.original:s.files.image);
 const q={serial:d.serial,kind,part:cmdFile?cmdPart:f.part,manager:cmdFile?'':f.manager,product:cmdFile?d.product:kind==='unlock'?(unlockBrand||f.brand==='oneplus'?d.product:f.pixel):f.target,opSku:kind==='unlock'&&!unlockBrand&&f.brand==='oneplus'?f.opSku:'',unlockBrand:kind==='unlock'?unlockBrand:'',motoKey:kind==='unlock'&&unlockBrand==='moto'?(f.motoKey||'').trim():'',current:f.current||'',file:file?.id,hash:kind==='ota'&&!file?.matched?(cmdFile?f.cmdHash:f.hash):file?.info.hash};
 if(!q.product)throw Error('请先选定具体型号或核对设备代号。');
 const p=await job('重新识别设备并校验文件',()=>rpc('prepare',q));
 log('预检通过 · '+p.title+' · '+p.product);
 const content=notice(p.warning,true)+facts([['设备代号',p.product],['序列号',p.serial],['模式',p.mode],...(p.filename?[['文件名',p.filename],['SHA-256',p.hash]]:[]),...(p.build?[['目标版本',p.build]]:[])])+'<pre>'+esc(p.command)+'</pre>'+
 box('consent','我有权操作此设备，已核对型号、版本、文件及电量。我已备份或接受全部数据丢失，刷机变砖风险自负。')+
 `<label class="field">输入「${esc(p.phrase)}」确认 · 3 分钟内有效</label><input autocomplete="off" id="phrase">`;
 ask(p.title,content,'确认执行',async()=>{
  const result=await job('正在'+p.title,()=>rpc('execute',{token:p.token,phrase:$('#phrase').value,consent:$('#consent').checked?'yes':'no'}),'请留意手机提示。不要退出、断电或拔线。');
  if(s.page==='desk')deskPrint(p.command,result);log(p.title+' · 命令完成，请在手机上核实');output('核实手机端结果',result);
 },true);
 const confirm=$('[data-do="accept"]');confirm.disabled=true;
 modal.oninput=()=>{confirm.disabled=!$('#consent')?.checked||$('#phrase')?.value!==p.phrase};
}
function diagnose(useAI){
 if(!f.phone?.trim()||!f.symptom?.trim())throw Error('请填写手机型号和故障经过。');
 const local=localPlan();if(s.choice&&s.dev?.product&&s.choice.code!==s.dev.product)throw Error('机型库选择与当前设备不一致，请先核对。');
 if(!useAI){s.plan={...local,engine:'本地规则'};render();log('已生成本地诊断建议');revealPlan();return}
 if(!f.key&&f.provider==='deep'){goto('settings');toast('请先填写自己的 API Key');return}
 const d=s.dev, state=d?[deviceMode(d),d.product,d.increment||d.os||d.build,d.patch,d.locked==='0'?'已解锁':d.locked==='1'?'已锁定':'锁状态未知'].filter(Boolean).join(' · '):'未连接';
 const q={url:f.api,key:f.key,model:f.model,phone:f.phone,symptom:f.symptom,state};
 ask('发送前确认',facts([['接口',q.url],['模型',q.model],['手机型号',q.phone],['状态',state]])+'<pre>'+esc(q.symptom)+'</pre>'+notice('以上信息将发送至所选服务，可能产生费用。请移除个人信息。',true),'发送并分析',async()=>{
  let answer;
  try{answer=await job('正在请求诊断模型',()=>rpc('diagnose',q),'超时或不兼容时将使用本地规则')}
  catch(e){diagnose(false);throw Error(e.message+' 已生成本地建议。')}
  if(local.route==='service')answer=local;
  else if(answer.route==='restore'&&local.route!=='restore')answer.route='inspect';
  s.plan={...answer,engine:answer===local?'本地安全提示':'AI 建议'};log('已生成诊断建议');render();revealPlan();
 });
}


function revealPlan(){
 const result=$('#screen .columns>div:first-child')?.lastElementChild;
 if(!result)return;
 if(result.getBoundingClientRect().bottom>innerHeight+60)result.scrollIntoView({block:'center'});
}
async function action(raw){
 let [a,b,c,d]=raw.split(':');
 switch(a){
 case 'deepAction':return deepAction(b,c,d);
 case 'hubAction':return hubAction(b,c);
 case 'deskAction':return deskAction(b,c);
 case 'resTab':case 'getPorts':case 'portReport':case 'factoryGet':case 'factoryProbe':case 'stockRestore':case 'guided':case 'rescueGuide':case 'rescueMatch':return rescueAction(a,b);
 case 'close':if($('#phrase')&&modal.open)await rpc('cancel');modal.close();s.accept=null;return;
 case 'accept':{let fn=s.accept;modal.close();s.accept=null;return fn?.()}
 case 'go':if(b==='firmware'&&!s.manualRom)matchRom(false);goto(b);return;
 case 'quickGet':case 'matchrom':case 'rom':case 'romProbe':case 'romGet':case 'romInstall':case 'romPush':case 'unlockNow':case 'miLaunch':case 'miBoot':case 'direct':case 'resetRom':case 'motoData':case 'blInfo':case 'copySn':case 'copyMotoData':case 'lenovoUnlock':case 'motoUnlock':case 'oemUnlock':return domesticAction(a,b);
 case 'link':return rpc('link',{name:b});
 case 'open':return rpc('open',{name:b});
 case 'scan':if(!s.init.ready){goto('settings');return}return scan(true);
 case 'help':return help();
 case 'theme':document.documentElement.classList.toggle('dark');header();return;
 case 'sources':return sources();
 case 'catalog':return catalogue();
 case 'wiki':return rpc('wiki',{code:b});
 case 'usemodel':return useModel(Number(b));
 case 'devices':return devices();
 case 'choose':s.serial=s.list[Number(b)].serial;s.first=true;s.userBrand=false;f.target='';modal.close();return scan(true);
 case 'dev':return deviceOp(b);
 case 'app':return deviceOp('app',{pkg:b});
 case 'pullpatch':return deviceOp('pullpatch',{name:b});
 case 'pick':{
  const file=await job('选择并校验文件',()=>rpc('pick',{type:c}),'大文件计算 SHA-256 可能需要一些时间');
  if(file){s.files[b]=file;if(b==='ota')f.hash='';if(b==='cmd'){f.cmdHash='';f.cmdKind='restore'}if(b==='payload'){s.payloadParts=null;s.payloadOut=null}if(b==='qcomLoader'){s.qcomModelId='';f.qcomMem='AUTO';if(modal.open)modal.close()}if(b==='mtkDa'){s.mtkModelId='';if(modal.open)modal.close()}if(b==='original'&&['boot','init_boot'].includes(file.info.type))f.part=file.info.type;render();log('完成文件校验 · '+file.info.type)}return;
 }
 case 'copy':await rpc('copy',{text:s.files[b].info.hash});toast('已复制 SHA-256');return;
 case 'verify':{
  if(!s.files.verify)throw Error('请先选择文件。');
  if(!/^[a-f\d]{64}$/i.test(f.expected?.trim()))throw Error('请填入 64 位 SHA-256。');
  const ok=f.expected.trim().toLowerCase()===s.files.verify.info.hash;
  $('#verdict').innerHTML=notice(ok?'校验一致':'文件不一致，请停止使用。',!ok);log(ok?'文件校验值一致':'文件校验不一致',!ok);return;
 }
 case 'pre':return prepare(b);
 case 'repair':{
  if(!s.plan||!['ota','restore'].includes(s.plan.route))throw Error('请重新诊断。');
  if(!s.dev?.product)throw Error('请先连接可识别产品代号的目标设备。');
  if(s.choice&&s.choice.code!==s.dev.product)throw Error('所选机型与当前设备不一致，请重新选择。');
  if(f.target&&f.target!==s.dev.product)throw Error('之前核对的代号与当前设备不符，请到对应刷机页确认。');
  f.target=s.dev.product;return prepare(s.plan.route,true);
 }
 case 'local':return diagnose(false);
 case 'ai':return diagnose(true);
 case 'chip':f.symptom=((f.symptom?f.symptom+'，':'')+b).slice(0,1200);s.plan=null;render();return;
 case 'route':{
  const route=s.plan.route;if(route==='service')return sources();
  if(route==='restore'){f.kind='restore';s.files.image=null}
  goto(route==='inspect'?'phone':route==='restore'?'root':'ota');return;
 }
 case 'models':{
  const list=await job('正在获取可用模型',()=>rpc('models',{url:f.api,key:f.key}));
  s.models=list;if(!list.includes(f.model))f.model=list[0];render();toast('已获取 '+list.length+' 个模型');return;
 }
 case 'download':{
  const file=await job('下载 OTA 并校验',()=>rpc('download',{url:f.otaurl,hash:f.hash}));
  if(file){s.files.ota=file;render();log('OTA 下载及 SHA-256 比对完成')}return;
 }
 case 'versions':{
  const r=await rpc('versions');output('Android 平台工具',r.adb+'\n\n'+r.fastboot);return;
 }
 case 'folder':{
  const r=await job('选择可信工具目录',()=>rpc('folder'));if(r)await init();return;
 }
 case 'sdk':return ask('安装 Android 平台工具',notice('将从 dl.google.com 下载 Windows 平台工具 37.0.3，核验 SHA-256 后安装到当前用户目录。')+row(link('terms','阅读 Android SDK 条款'))+box('terms','我已阅读并接受 Android SDK 许可条款。'),'下载并安装',async()=>{
  if(!$('#terms').checked)throw Error('请先阅读并接受条款。');await job('下载 Android 平台工具',()=>rpc('sdk',{accept:'yes'}));await init();toast('平台工具已就绪');
 });
 case 'clear':s.logs=[];render();return;
 case 'save':if(await rpc('save',{text:s.logs.map(x=>x.time+'  '+x.t).join('\r\n')}))toast('日志已保存');return;
 }
}
document.addEventListener('click',e=>{const b=e.target.closest('[data-do]');if(b&&!s.busy&&!b.disabled)action(b.dataset.do).catch(fail)});
document.addEventListener('input',e=>{
 if(e.target.id==='lookup'){$('#matches').innerHTML=catalogResults(e.target.value);return}
 let k=e.target.dataset.key;if(!k)return;f[k]=e.target.value;
 if(k==='phone')s.choice=null;
 if(['queryRom','regionRom','makerRom'].includes(k)){s.romIndex=null;s.manualRom=true;$('#romResults').innerHTML=romResults();$('#romDetail').innerHTML=romDetail()}
 if(k==='api'){s.models=[];f.key='';$('#key').value=''}
 if(k==='search')$('#packages').innerHTML=appList();
 if(k==='expected')$('#verdict').innerHTML='';
 if((k==='phone'||k==='symptom')&&s.plan){s.plan=null;$('.columns>div:first-child .panel:nth-child(2)')?.remove();$('.columns>div:last-child .panel:nth-child(2)')?.remove()}
});
document.addEventListener('change',e=>{
 let k=e.target.dataset.key;
 if(e.target.id==='auto'){s.auto=e.target.checked;header();if(s.auto)scan();return}
 if(!k)return;
 if(k==='provider'){f.key='';s.models=[];f.api=f.provider==='deep'?'https://api.deepseek.com':f.provider==='ollama'?'http://127.0.0.1:11434/v1':'';f.model=f.provider==='deep'?'deepseek-flash':''}
 if(k==='brand'&&f.brand==='oneplus'&&s.dev?.brand?.toLowerCase()==='oneplus')f.opSku=s.dev.model;
 if(k==='brand'||k==='pixel'||k==='opSku'){s.userBrand=true;s.choice=null;f.brandmodel=''}
 
 if(k==='manager'||k==='kind'){if(f.manager==='apatch'&&f.kind==='root')f.part='boot';s.files.image=null;s.patches=null;if(k==='manager')render()}
 if(k==='driverChoice')render();
 if(k==='chipFamily'){f.chipModel='';s.chipChosen=true}
 if(k==='resBranch'||k==='resRoute'){f.current='';f.stockPart=''}
 if(k==='resBranch')f.resRoute='';
 if(['chipFamily','chipModel','serviceBrand','resBranch','resRoute','stockPart'].includes(k))render();
 if(['brand','provider','kind','pixel','opSku'].includes(k))render();
});
async function init(){
 s.init=await rpc('init');s.hits=[];s.first=true;s.dev=null;s.list=[];s.serial='';s.error='';render();
 if(s.init.ready){
  try{s.tools=await rpc('versions');log('Android 平台工具已就绪 · ADB 与 Fastboot')}catch(e){s.error=e.message;log('平台工具启动失败',true)}
  await scan();
 }else log('未找到平台工具，可在设置中安装',true)
}
log('donghe 已启动');
setInterval(()=>{if(s.auto&&!modal.open&&!s.busy&&!document.hidden)scan()},5000);
