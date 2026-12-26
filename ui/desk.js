// donghe command desk and project hub.
Object.assign(paths,{
 desk:'M3 5h18v14H3z M6 9l3 3-3 3 M12 15h5',
 hub:'M4 3h6v6H4z M14 3h6v6h-6z M4 14h6v6H4z M14 17h6 M17 14v6',
 screen:'M3 4h18v13H3z M8 21h8 M12 17v4 M7 8h5 M7 11h3',
 headset:'M4 13v-2a8 8 0 0 1 16 0v5q0 5-7 5 M4 11h3v7H5a1 1 0 0 1-1-1z M20 11h-3v7h2 M11 21h2'
});
Object.assign(pages,{desk:'CMD 命令台',hub:'工具中心'});
Object.assign(views,{desk:commandDesk,hub:toolHub});
Object.assign(s,{transcript:[],previous:[],histIndex:0,hubTab:'driver',packages:{},usbRows:null,payloadParts:null,payloadSel:['boot','init_boot'],payloadOut:null});
Object.assign(f,{line:'',cmdKind:'restore',driverChoice:'miusb',scale:'1600',manager:'magisk'});
const packBy=id=>s.init.bundles.find(x=>x.id===id);
const managers=[['magisk','Magisk'],['ksu','KernelSU · KSU'],['next','KernelSU Next'],['apatch','APatch'],['alpha','Magisk Alpha · 阿尔法']];
const managerName=()=>managers.find(x=>x[0]===f.manager)?.[1]||'管理器';
function managerGuide(){
 if(f.manager==='apatch')return link('apatchGuide','APatch 官方文档');
 if(f.manager==='ksu')return link('ksuGuide','KernelSU 安装说明');
 if(f.manager==='magisk')return link('guide','Magisk 安装说明');
 return f.manager==='alpha'?hubBtn('alpha','导入本地 APK','apps','link'):hubBtn('project:next','KernelSU Next 发布页','out','link')
}
const hubBtn=(a,t,i='',type='soft')=>btn('hubAction:'+a,t,i,type);
const deskBtn=(a,t,i='',type='soft')=>btn('deskAction:'+a,t,i,type);
function supportStrip(){
 return `<div class="supportStrip"><span class="supportIcon">${icon('headset',20)}</span><div><b>温馨提示</b> 不会使用工具箱？可在闲鱼搜索 <strong>东禾OoO</strong> 下单。<span>请勿透露密码或验证码。</span></div>${hubBtn('copyShop','复制昵称','copy','link')}</div>`
}
function privacyCard(){
 const d=s.dev;
 const clean=t=>String(t||'').replace(/[^a-zA-Z0-9._-]/g,'').slice(0,48);
 const lines=[['平台工具',s.init.ready?'已配置':'未配置'],['连接模式',d?deviceMode(d):'未选择设备'],['产品代号',clean(d?.product)],['Android 版本',clean(d?.release)],['系统补丁',clean(d?.patch)],['架构',clean(d?.abi)]];
 modalOpen('隐私展示卡',notice('只展示下方信息。已遮住工作台、命令、序列号和路径。分享前请再次检查内容。')+facts(lines),actions(hubBtn('copyCard','复制卡片','copy'),btn('close','返回工具箱','','primary')));
 s.card=lines.map(([k,v])=>k+'  '+(v||'—')).join('\r\n');
 modal.classList.add('privateCard');
}
modal.addEventListener('close',()=>modal.classList.remove('privateCard'));
function managerStrip(){
 const pack=packBy(f.manager),alpha=f.manager==='alpha';
 const status=pack?pack.name+' '+pack.v:'Alpha · 本地文件';
 const env=s.env&&s.env.serial===s.dev?.serial&&s.dev?.mode==='device'?s.env:null;
 return panel('Root 管理器',`<div class="managerRow"><select aria-label="管理器" data-key="manager">${options(managers,f.manager)}</select>${alpha?hubBtn('alpha','导入可信 APK','plus','primary'):hubBtn('package:'+f.manager,s.packages[f.manager]?'查看安装包':'获取管理器','download','primary')}${hubBtn('env','一键环境检查','check')}${alpha?'':hubBtn('project:'+f.manager,'原项目','out','link')}</div>`+
   '<p>'+esc(alpha?'没有可核实的 Alpha 直链。请自行核对来源、签名和 SHA-256，再选择本地安装包。':
    '安装管理器不会自动获得 Root 权限。请先核对机型、内核与管理器的兼容性，使用对应项目的修补方式。')+'</p>'+
   (env?environmentDetails(env):''),`<span class="tag">${esc(status)}</span>`)
}
function environmentDetails(v){
 return '<div class="divider"></div>'+facts([['设备',v.model||v.product],['系统 / 架构',[v.android,v.abi].filter(Boolean).join(' · ')],['内核',v.kernel],['系统补丁',v.patch],['锁状态',v.locked==='0'?'已解锁':v.locked==='1'?'锁定':'未知'],['可见管理器及工具',v.apps.join('、')||'未检出已知包名']])+
   '<p>仅查询系统属性和已知包名，不请求超级用户权限。检测到管理器不能证明已获得 Root。</p>'
}
const examples=[
 ['识别与平台工具',['adb devices -l','fastboot devices','adb version','fastboot --version','adb get-state']],
 ['ADB 查询',['adb shell getprop ro.product.model','adb shell getprop ro.build.version.sdk','adb shell dumpsys battery','adb shell wm size','adb shell wm density','adb shell df -h /data','adb shell uname -r','adb shell getenforce','adb shell pm list packages -3','adb shell cat /proc/meminfo','adb shell uptime','adb shell dumpsys thermalservice','adb logcat -d -t 100']],
 ['Fastboot 查询',['fastboot getvar product','fastboot getvar serialno','fastboot getvar version-bootloader','fastboot getvar unlocked','fastboot getvar is-userspace','fastboot getvar current-slot','fastboot getvar has-slot:boot','fastboot getvar partition-size:boot_a','fastboot getvar anti','fastboot oem lks','fastboot oem device-info','fastboot oem get_unlock_data']],
 ['重启与槽位 · 执行前确认',['adb reboot','adb reboot bootloader','adb reboot recovery','adb reboot fastboot','adb reboot edl','fastboot reboot','fastboot reboot recovery','fastboot oem edl','fastboot set_active a','fastboot set_active b']],
 ['文件操作 · 预检后确认',['fastboot flash boot @file','fastboot flash init_boot @file','adb sideload @file','adb install @file','adb push @file']]
];
const commands=examples.flatMap(x=>x[1]);
const insertExample=line=>deskBtn('insert:'+commands.indexOf(line),line,'','cmdChip');
function consoleLog(){
 return s.transcript.map(t=>`<div class="cmdEntry"><div><span>${esc(t.time)}  ›</span> ${esc(t.line)}</div><pre class="${t.bad?'failed':''}">${esc(t.text)}</pre></div>`).join('')||`<div class="cmdHello"><b>donghe  /  Android USB</b><p>输入一条指令，按 Enter 执行。↑ ↓ 可翻看本次历史。</p><p>文件用 @file 引用。刷写前会显示目标、校验值和确认窗口。</p></div>`
}
function deskPrint(line,text,bad=false){
 s.transcript.push({line,text:String(text),bad,time:new Date().toTimeString().slice(0,8)});
 if(s.transcript.length>32)s.transcript.shift();
 const out=$('#cliOut');if(out){out.innerHTML=consoleLog();out.scrollTop=out.scrollHeight}
}
function commandDesk(){
 const device=s.dev, file=s.files.cmd;
 const samples=(device?.mode==='fastboot'?['fastboot devices','fastboot oem device-info','fastboot oem lks','fastboot getvar current-slot','fastboot flash boot @file']:['adb devices -l','fastboot devices','adb shell dumpsys battery','adb sideload @file']);
 return `<div class="cliBox"><div class="cliTop"><span>${icon('desk')} donghe &nbsp; / &nbsp; ${esc(device?deviceMode(device)+' · '+mask(device.serial):'未选择设备')}</span>${row(deskBtn('openCmd','打开独立 CMD 窗口','desk','primary'),deskBtn('export','导出','download','text'),deskBtn('clear','清空','x','text'))}</div>
 <div id="cliOut" role="log">${consoleLog()}</div>
 <div class="cliInput"><b>›</b><input data-key="line" id="cmdLine" spellcheck="false" autocomplete="off" maxlength="400" placeholder="adb devices -l" aria-label="命令" value="${esc(f.line)}">${deskBtn('run','执行','arrow','primary')}</div></div>
 <div class="cmdExamples">${samples.map(insertExample).join('')}${deskBtn('manual','指令手册','book','link')}</div>`+
 cols(panel('本次指令文件',fileInfo('cmd','all','选择 IMG、OTA ZIP、APK 或待发送文件')+
   (file?.info.type==='ota'?input('cmdHash','官方 SHA-256','从可信发布方独立取得','text',64):file?.info.name.toLowerCase().endsWith('.img')?select('cmdKind','镜像用途',[['restore','恢复原厂启动镜像'],['root','写入本机修补镜像']]):'')+
   '<p>可输入文件名或 @file。例如 fastboot flash boot @file。发送文件时自动放入手机 Download 目录。</p>'),
 panel('独立 CMD 与执行范围',row(deskBtn('openCmd','独立彩色 CMD 窗口','desk','primary'),btn('scan','检测设备','refresh'),hubBtn('tab:driver','驱动','usb'))+
   notice('点击「独立彩色 CMD 窗口」可弹出带常用 ADB / Fastboot 速查表与 [命令] 提示符的独立命令行，自动注入平台工具环境变量，支持直接拖入文件、刷写任意分区或执行全部原生命令。本页内置命令台仅执行已收录的安全指令。')+actions(link('adb','ADB 说明'),link('fastbootSpec','Fastboot 协议'))))
}
async function runLine(){
 const line=f.line||'';
 if(!line.trim())throw Error('请输入一条指令。');
 if(s.previous.at(-1)!==line)s.previous.push(line);
 if(s.previous.length>50)s.previous.shift();s.histIndex=s.previous.length;
 const d=s.dev;
 try{
  const result=await job('正在检查指令',()=>rpc('console',{line,serial:d?.serial||'',mode:d?.mode||''}));
  if(result.route==='output'){deskPrint(line,result.text);$('#cmdLine')?.focus();return}
  requiredDevice();
  if(d?.serial!==s.dev?.serial||d?.mode!==s.dev?.mode)throw Error('设备已变化，请重新检测。');
  if(result.route==='reboot'){
   if(result.fast!==(d.mode==='fastboot'))throw Error('当前连接模式不符合重启指令。');
   deskPrint(line,'等待重启确认');return deviceOp(result.act,{exclusive:'yes'})
  }
  const file=s.files.cmd;
  if(!file)throw Error('请先在下方选择指令文件，再次执行指令。');
  if(result.expected&&file.info.name!==result.expected)throw Error('指令中的文件名与所选文件不一致。请使用 @file 或准确的文件名。');
  const mode=d.mode;
  if(result.route==='image'||result.route==='ota'){
   const ota=result.route==='ota';
   if(mode!==(ota?'sideload':'fastboot'))throw Error(ota?'请先在原厂 Recovery 选择 Apply update from ADB。':'请在 Bootloader Fastboot 下操作。');
   if(!d.product||d.conflict)throw Error('无法核对实机代号。');
   if(file.info.type!==(ota?'ota':result.part))throw Error('所选文件结构与目标不匹配。');
   if(ota&&!/^[a-f0-9]{64}$/i.test(f.cmdHash?.trim()||''))throw Error('请先填写官方的 64 位 SHA-256。');
   deskPrint(line,'已送交刷写预检。最终确认前不会写入。');
   await prepare(ota?'ota':f.cmdKind,false,file,result.part);return;
  }
  if(mode!=='device')throw Error('请连接已授权的系统设备。');
  if(result.route==='install'&&!file.info.name.toLowerCase().endsWith('.apk'))throw Error('安装需要 APK 文件。');
  if(!['push','install'].includes(result.route))throw Error('不支持的文件操作。');
  deskPrint(line,'等待确认');return deviceOp(result.route,{exclusive:'yes'},file);
 }catch(e){deskPrint(line,e.message,true);log('命令台 · 未执行或返回错误，请查看输出',true)}
}
async function deskAction(a,b){
 if(a==='openCmd'){
  const msg=await job('启动独立命令行窗口',()=>rpc('openCmd'));
  log('已打开独立 ADB / Fastboot 命令行窗口');toast('已打开独立 CMD 窗口');return
 }
 if(a==='run')return runLine();
 if(a==='clear'){s.transcript=[];s.previous=[];s.histIndex=0;f.line='';render();return}
 if(a==='manual'){
  modalOpen('指令手册','<p>点击示例只会填入输入框，不会执行。可以更改属性、分区或文件名。文件操作需在本页选择对应的文件。</p>'+examples.map(([group,rows])=>'<div class="divider"></div><h3>'+group+'</h3><div class="cmdExamples">'+rows.map(insertExample).join('')+'</div>').join(''));return
 }
 if(a==='insert'){modal.close();f.line=commands[+b]||'';$('#cmdLine').value=f.line;$('#cmdLine').focus();return}
 if(a==='export'){
  if(!s.transcript.length)throw Error('暂无命令记录。');
  const text=s.transcript.map(t=>t.time+'  '+t.line+'\r\n'+t.text).join('\r\n\r\n');
  ask('导出命令记录',notice('输出可能包含设备序列号、应用列表或日志隐私。请先检查，文件仅保存在本机。',true),'保存到电脑',async()=>{if(await rpc('save',{text}))toast('记录已保存')})
 }
}
document.addEventListener('keydown',e=>{
 if(e.target.id!=='cmdLine'||e.isComposing||s.busy||modal.open)return;
 if(e.key==='Enter'){e.preventDefault();if(!e.repeat)runLine().catch(fail);return}
 if(!['ArrowDown','ArrowUp'].includes(e.key))return;
 e.preventDefault();s.histIndex=Math.min(s.previous.length,Math.max(0,s.histIndex+(e.key==='ArrowUp'?-1:1)));
 f.line=s.previous[s.histIndex]||'';e.target.value=f.line;
});

function driverPage(){
 const pack=packBy(f.driverChoice),mi=pack.id==='miusb';
 const rows=s.usbRows;
 const devices=rows===null?'<p>检查 Windows 当前识别到的手机接口、驱动服务及错误码。未开启 USB 调试也能检测。</p>':
  rows.length?rows.map(r=>`<div class="drvRow"><div><b>${esc(r.name||'未知 USB 接口')}</b><p>${esc(r.id)} · ${esc(r.service||'无服务信息')}</p></div><span class="tag ${r.error==='0'?'':'warn'}">${esc(r.error==='0'?'已枚举':r.error==='28'?'缺少驱动':'错误 '+(r.error||'未知'))}</span></div>`).join(''):notice('未检测到相关 USB 接口。请检查数据线，然后在目标模式下重新扫描。');
 return cols(panel('安装 USB 驱动',select('driverChoice','驱动来源',[['miusb','小米 / Redmi / POCO · 官方 WinUSB'],['googleusb','Google · 官方 USB Driver']])+
 facts([['来源',new URL(pack.url).hostname],['原包版本',pack.v],['下载大小',(pack.size/1048576).toFixed(1)+' MiB']])+
 notice(mi?'只提取小米官方解锁包内的 Windows 10 驱动，不打开解锁程序，不要求登录。':'用于匹配的 Google 设备。其他品牌请优先使用厂商驱动。')+
 actions(hubBtn('installDriver:'+pack.id,'一键安装驱动','usb','primary'),hubBtn('package:'+pack.id,'仅下载','download'),hubBtn('project:'+pack.id,'来源','out','link'))+
 '<p>添加驱动需要 Windows 管理员确认。系统只会应用匹配的驱动，不会强制覆盖。无法用于 9008 或 MTK 深度刷机。</p>')+
 panel('Windows 接口',devices,hubBtn('scanDrivers','扫描驱动','refresh','link')),
 panel('Android 平台工具',`<p>${s.init.ready?'已配置 ADB 与 Fastboot，可前往命令台查看版本。':'平台工具和 USB 驱动需要分别配置。'}</p>`+actions(s.init.ready?btn('versions','查看版本','check'):btn('sdk','安装平台工具','download','primary'),btn('folder','指定目录','files')))+
 panel('更多品牌',steps(['按品牌查找与 Windows 版本相符的驱动。','切换到 Fastboot 或 Recovery 后再次扫描。','驱动仍异常时检查设备管理器，不要关闭签名验证。'])+row(link('drivers','厂商驱动列表'),link('oneplus','一加'),link('lenovo','联想 / 拯救者'),link('moto','摩托罗拉'),link('oppo','OPPO'),link('realme','真我'),link('vivo','vivo'),link('nubia','努比亚 / 红魔'),link('meizu','魅族'),link('honor','荣耀'),link('windowsDriver','Windows 文档'))+actions(btn('resTab:ports','9008 / MTK / 展锐检测','usb'))))
}
function mirrorPage(){
 const p=packBy('scrcpy');
 return cols(panel('USB 投屏与录制',`<div class="mirrorBanner">${icon('screen',40)}<div><b>scrcpy ${p.v} · Windows x64</b><p>通过 USB 显示手机屏幕，支持键鼠与本地 MKV 录制。</p></div></div>`+
 select('scale','最长边分辨率',[['1024','1024 px · 流畅'],['1600','1600 px · 推荐'],['1920','1920 px · 高清'],['2560','2560 px · 高分辨率']])+
 box('controlMirror','允许电脑键鼠控制手机',!!s.mirrorControl)+box('soundMirror','转发手机音频（设备需支持）',!!s.mirrorSound)+box('recordMirror','录制本次投屏到电脑',!!s.mirrorRecord)+
 actions(hubBtn('mirror','开始投屏','screen','primary'),hubBtn('package:scrcpy','仅下载','download'),opens())+notice('默认只显示画面。请先关闭敏感通知，结束时关闭投屏窗口。')) ,
 summary()+panel('使用说明',steps(['在正常系统中授权 USB 调试，只连接一台目标手机。','首次使用从 GitHub 下载并核对 SHA-256。','如设备不允许控制或录音，先以默认模式尝试。'])+actions(link('scrcpyDoc','项目文档'),hubBtn('project:scrcpy','正式发布页','out','link'))))
}
const descriptions={magisk:'原项目发布的管理器与本机镜像修补工具。',ksu:'KernelSU 管理器，需核对设备内核支持。',next:'KernelSU Next 标准管理器，注意分支兼容性。',apatch:'APatch 管理器，使用前核实内核和启动镜像。',shizuku:'为兼容的应用提供 Android 系统接口。',libchecker:'查看 APK 架构、组件和原生库信息。'};
function packagePage(){
 return notice('固定版本均从原项目发布页下载，核对内置 SHA-256 后才可安装。安装 APK 和刷写分区需分别确认。')+
 `<div class="packageGrid">${s.init.bundles.filter(x=>x.kind==='apk').map(p=>`<section class="panel"><div class="split"><h2>${esc(p.name)}</h2><span class="tag">${esc(p.v)}</span></div><p>${esc(descriptions[p.id])}</p>${actions(hubBtn('package:'+p.id,s.packages[p.id]?'查看并安装':'获取 · '+(p.size/1048576).toFixed(1)+' MiB',s.packages[p.id]?'check':'download'),hubBtn('project:'+p.id,'原项目','out','link'))}</section>`).join('')}${panel('Magisk Alpha','<p>仅支持手动导入可信的本地 APK，未内置第三方分发链接。</p>'+actions(hubBtn('alpha','导入本地 APK','plus')))}${panel('设备环境','<p>查看内核、锁状态和已知的管理器。不会申请 Root 权限。</p>'+actions(hubBtn('env','一键检查','check'),go('root','Root 助手','root','link')))}</div>`
}
function communityPage(){
 const list=[['社区资料','可浏览公开资料。第三方站点可能需要账号或访问密码，请自行核实发布者。',[['community','萤火虫资源站'],['mouzei','某贼的公开项目'],['coolapk','酷安'],['lian','可怜太可怜']]],['开源工具参考','可进一步了解项目的兼容性、文档和更新记录。',[['catbox','Cat Android Box'],['droidSpark','DroidSpark'],['flasher','PixelFlasher'],['scrcpyDoc','scrcpy']]],['修补资料','核对完整机型、当前版本与启动镜像布局。',[['guide','Magisk 教程'],['ksuGuide','KernelSU 文档'],['bl','Android 解锁机制']]],['系统恢复','官方恢复入口及对应设备支持渠道。',[['mios','小米'],['oneplus','一加'],['vivoGuide','vivo'],['oppo','OPPO'],['pixel','Google']]]];
 return `<div class="packageGrid">${list.map(([t,p,links])=>panel(t,'<p>'+p+'</p>'+actions(...links.map(a=>link(...a))))).join('')}</div>`+notice('社区页面在系统浏览器中打开。不要在陌生网站输入账号密码，也不要导入来历不明的脚本、驱动或刷机包。',true)+supportStrip()
}
function payloadPage(){
 const file=s.files.payload, parts=s.payloadParts, out=s.payloadOut;
 const quick=['boot','init_boot','vendor_boot','recovery','dtbo','vbmeta'];
 const list=parts||quick;
 const picks=list.map(p=>`<button class="chip ${s.payloadSel.includes(p)?'active':''}" data-do="hubAction:togglePart:${esc(p)}">${esc(p)}</button>`).join('');
 const outHtml=out?`<div class="divider"></div><h3>已提取镜像</h3><p class="mono">${esc(out.dir)}</p>`+
  out.images.map((img,idx)=>`<div class="split listitem"><div><b>${esc(img.info.name)}</b><p>${(img.info.size/1048576).toFixed(2)} MiB · ${esc(img.info.type)} · ${esc(img.info.hash.slice(0,16))}…</p></div>${['boot','init_boot'].includes(img.info.type)?hubBtn('usePayloadImg:'+idx,'载入 Root 助手','root','primary'):''}</div>`).join('')+
  actions(opens()):'';
 return cols(panel('全品牌 OTA / payload.bin 镜像解包',`<p>内置开源 payload-dumper-go 2.1.0，支持小米、一加、联想、摩托罗拉、OPPO、真我、努比亚、Pixel 等任意 A/B 机型官方卡刷包（.zip）或 payload.bin，一键提取 boot.img / init_boot.img，无需切换外部工具。</p>`+
  fileInfo('payload','payload','选择官方完整包 ZIP 或 payload.bin')+
  actions(hubBtn('payloadList','读取分区列表','refresh'),hubBtn('payloadExtract','提取选中分区','download','primary',file?'':'disabled'))+
  `<label class="field">选择要提取的分区（最多 8 个）</label><div class="chips">${picks}</div>`+outHtml),
  panel('使用说明',steps(['选择手机对应版本的官方完整 OTA 包（.zip）或已解出的 payload.bin。','点「读取分区列表」可查看包内全部真实分区，或直接勾选 boot / init_boot。','提取完成后保存在 exports 目录，可直接点「载入 Root 助手」或发到手机修补。'])+
   notice('首次使用如本地未附带解包程序，将自动从 GitHub 官方发布页下载并核对 SHA-256。')+
   actions(link('payloadDumper','payload-dumper-go 项目'),go('root','前往 Root 助手','root','link'))));
}
function toolHub(){
 const tabs=[['driver','驱动安装','usb',driverPage],['payload','镜像解包','firmware',payloadPage],['mirror','投屏录制','screen',mirrorPage],['packages','应用下载','apps',packagePage],['community','社区与教程','book',communityPage]];
 return `<div class="resTabs hubTabs">${tabs.map(([id,t,i])=>hubBtn('tab:'+id,t,i,id===s.hubTab?'active':'')).join('')}</div>`+tabs.find(x=>x[0]===s.hubTab)[3]()
}
function readyApk(file,title){
 s.files.apk=file;
 modalOpen(title,facts([['文件',file.info.name],['大小',(file.info.size/1048576).toFixed(2)+' MiB'],['SHA-256',file.info.hash]])+
 notice(file.key?'文件已核对。安装前请检查手机和版本。':'本地导入仅计算了摘要。请先与可信发布者给出的值核对，无法确认来源请停止。',!file.key),
 actions(btn('open:downloads','下载目录','files','link'),btn('close','暂不安装'),btn('dev:install','安装到手机','apps','primary')))
}
function packagePrompt(key,install=false){
 const p=packBy(key),google=key==='googleusb',apk=p.kind==='apk';
 if(apk&&s.packages[key])return readyApk(s.packages[key],p.name+' · '+p.v);
 const prompt=install?'将核对原包，仅提取驱动所需文件。随后调用 Windows PnPUtil 将驱动加入系统并应用到匹配的设备。':'下载到本机并检查文件大小及 SHA-256，不自动运行或安装。';
 ask((install?'安装 · ':'下载 · ')+p.name,facts([['版本',p.v],['发布地址',p.url],['SHA-256',p.sha],['大小',(p.size/1048576).toFixed(2)+' MiB']])+notice(prompt,install)+
   (google?link('terms','Google SDK 条款')+box('googleAccept','已阅读并接受 Android SDK 许可条款。'):''),
   install?'继续安装':'下载并校验',async()=>{
    if(google&&!$('#googleAccept').checked)throw Error('请先接受 Android SDK 许可条款。');
    const result=await withDownload(install?'准备驱动安装':'获取 '+p.name,()=>rpc(install?'driverInstall':'bundle',{key,yes:'yes',accept:google?'yes':'no'}));
    log(p.name+' · '+(install?'安装流程结束':'包校验通过'));
    if(install){s.usbRows=null;render();output('驱动处理结果',result,hubBtn('scanDrivers','刷新设备','refresh'));return}
    if(apk){s.packages[key]=result;render();readyApk(result,p.name+' · '+p.v)}
    else output('文件已核对',result.name+'\nSHA-256  '+result.hash,btn('open:downloads','下载目录','files'));
   });
}
document.addEventListener('change',e=>{
 const option={controlMirror:'mirrorControl',soundMirror:'mirrorSound',recordMirror:'mirrorRecord'}[e.target.id];
 if(option)s[option]=e.target.checked;
});
async function hubAction(a,b){
 switch(a){
  case 'tab':s.hubTab=b;goto('hub');return;
  case 'privacy':return privacyCard();
  case 'copyCard':await rpc('copy',{text:s.card});modal.close();toast('已复制卡片信息');return;
  case 'copyShop':await rpc('copy',{text:'东禾OoO'});toast('已复制闲鱼昵称 · 东禾OoO');return;
  case 'project':return rpc('project',{key:b});
  case 'scanDrivers':modal.close();s.usbRows=await job('读取 Windows USB 接口',()=>rpc('driverScan'));render();log('已枚举 '+s.usbRows.length+' 个相关 USB 接口');return;
  case 'installDriver':case 'package':return packagePrompt(b,a==='installDriver');
  case 'env':{
   const d=requiredDevice();
   s.env=await job('检查 Android 环境',()=>rpc('environment',{serial:d.serial}));
   log('已完成只读环境检查');render();modalOpen('设备环境',environmentDetails(s.env));return;
  }
  case 'alpha':{
   const result=await job('选择本地 APK',()=>rpc('pick',{type:'apk'}));
   if(result)readyApk(result,'本地 APK · 请核实来源');return
  }
  case 'togglePart':{
   if(s.payloadSel.includes(b))s.payloadSel=s.payloadSel.filter(x=>x!==b);
   else if(s.payloadSel.length<8)s.payloadSel=[...s.payloadSel,b];
   else toast('单次最多选择 8 个分区');
   render();return
  }
  case 'payloadList':{
   const file=s.files.payload;if(!file)throw Error('请先选择官方 OTA ZIP 或 payload.bin 文件。');
   const res=await withDownload('读取 payload 分区列表',()=>rpc('payloadList',{file:file.id}));
   s.payloadParts=res.partitions;
   const defaults=res.partitions.filter(x=>['boot','init_boot'].includes(x));
   if(defaults.length)s.payloadSel=defaults;
   log('已解析 '+res.partitions.length+' 个 payload 分区');render();toast('共发现 '+res.partitions.length+' 个分区');return
  }
  case 'payloadExtract':{
   const file=s.files.payload;if(!file)throw Error('请先选择官方 OTA ZIP 或 payload.bin 文件。');
   if(!s.payloadSel.length)throw Error('请至少勾选一个要提取的分区。');
   const res=await withDownload('正在提取分区镜像',()=>rpc('payloadExtract',{file:file.id,parts:s.payloadSel.join(',')}));
   s.payloadOut=res;log('已提取 '+res.images.length+' 个分区镜像');render();toast('提取完成，已保存至导出目录');return
  }
  case 'usePayloadImg':{
   const img=s.payloadOut?.images?.[Number(b)];if(!img)return;
   s.files.image=img;f.kind='restore';if(['boot','init_boot'].includes(img.info.type))f.part=img.info.type;
   goto('root');toast('已载入 '+img.info.name+' 到 Root 助手');return
  }
  case 'mirror':{
   const d=requiredDevice();if(d.mode!=='device')throw Error('投屏需要系统已启动并授权 USB 调试。');
   const args={serial:d.serial,scale:f.scale,control:s.mirrorControl?'yes':'no',sound:s.mirrorSound?'yes':'no',record:s.mirrorRecord?'yes':'no',yes:'yes'};
   ask('启动 scrcpy',facts([['手机',nameOf(d)],['序列号',d.serial],['来源',packBy('scrcpy').url],['模式',s.mirrorControl?'键鼠控制':'仅查看'],['音频',s.mirrorSound?'开启':'关闭'],['录制',s.mirrorRecord?'保存 MKV':'关闭']])+notice('启动会将临时服务推送到选中的手机，手机屏幕会显示在电脑上。录制时请留意个人隐私。',true),'确认启动',async()=>{
    const result=await withDownload('准备 USB 投屏',()=>rpc('mirror',args));log('已启动投屏进程');output('投屏',result,opens())
   });return
  }
 }
}
init().catch(fail);
