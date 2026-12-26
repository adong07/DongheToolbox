const geoNames={CN:'中国大陆',MI:'国际版',EU:'欧洲',TW:'中国台湾',IN:'印度',ID:'印度尼西亚',TR:'土耳其',RU:'俄罗斯',JP:'日本',KR:'韩国',CM:'运营商 CM'};
const romById=()=>Number.isInteger(s.romIndex)?s.init.roms[s.romIndex]:null;
const profile=m=>m.o==='op'?'一加':/redmi/i.test(m.n)?'红米':/poco/i.test(m.n)?'POCO':'小米';
const cleanModel=t=>searchKey(t).replace(/china$|global$|europe$|eea$/,'').replace(/^xiaomi(mi)?/,'').replace(/^oneplus/,'');
function romMatches(m,q){
 if(!q)return true;
 const key=searchKey(q),name=searchKey(m.n);
 return [m.sku,m.n,m.v,m.factory?.v,m.c,m.device,profile(m)+m.n].some(t=>searchKey(t).includes(key))||
    (key.length>=2&&cleanModel(q).length>0&&cleanModel(m.n).startsWith(cleanModel(q))&&(!key.startsWith('oneplus')||m.o==='op')&&(!key.startsWith('xiaomi')||m.o==='mi'))
}
function romFilter(){
 return s.init.roms.filter(m=>(!f.regionRom||f.regionRom===m.r)&&(!f.makerRom||f.makerRom===m.o)&&romMatches(m,f.queryRom)).sort((a,b)=>
   Number(b.r==='CN')-Number(a.r==='CN')||b.d.localeCompare(a.d));
}
function exactHardware(m,d){
 if(!(d?.Identified||d?.adbIdentity)||d.conflict)return false;
 if(m.o==='op')return /^oneplus$/i.test(d.brand)&&m.sku===d.model&&m.sku===d.variant;
 return /^(xiaomi|redmi|poco)$/i.test(d.brand)&&m.sku===d.variant&&[m.c,m.sku].includes(d.product)&&m.r===d.region
}

function fromDescription(){
 const hardware=s.init.roms.filter(m=>exactHardware(m,s.dev));
 if(hardware.length===1)return hardware[0];
 if(s.dev?.product||s.dev?.listedProduct)return hardwareRows().length===1?hardwareRows()[0]:null;
 const raw=(f.phone||'').trim();
 const area=/国行|大陆|中国版|中国区|CNXM/i.test(raw)?'CN':/国际版|全球版|MIXM/i.test(raw)?'MI':/欧洲版|欧版|EUXM/i.test(raw)?'EU':'';
 const name=searchKey(raw.replace(/国行|大陆|中国版|中国区|国际版|全球版|欧洲版|欧版/g,'').split(/[（(,，]/)[0]);
 if(name.length<3)return null;
 const hits=s.init.roms.filter(m=>(!area||m.r===area)&&(searchKey(m.sku)===name&&m.o==='op'||searchKey(m.n.replace(/ (China|Global|Europe|EEA)$/i,''))===name||searchKey(m.c)===name));
 return hits.length===1?hits[0]:null
}
function suggestedRom(){
 const m=fromDescription();
 if(!m)return btn('matchrom','选择地区并匹配官方包','firmware');
 if(s.files.ota?.index===m.i)return '';
 return `<div class="suggestion"><b>${esc(m.n)}</b><p>${esc(m.v)} · ${esc(geoNames[m.r])}</p>${m.direct?btn('quickGet:'+m.i,'下载匹配包','download','primary'):link('coloros','需授权 · 打开 ColorOS 升级助手')}</div>`
}
function matchRom(fromForm){
 s.manualRom=false;s.romIndex=null;f.regionRom='';f.makerRom='';
 const d=s.dev, exact=s.init.roms.filter(m=>exactHardware(m,d));
 const rows=hardwareRows();
 if(rows.length){
  const item=rows.length===1?rows[0]:rows.find(m=>String(m.i)===f.resBranch);
  if(item){s.romIndex=item.i;f.queryRom=item.sku;f.regionRom=item.r;f.makerRom=item.o;return}
  f.queryRom=rows[0].c;f.makerRom=rows[0].o;return;
 }
 if(fromForm&&!exact.length){const guessed=fromDescription();if(guessed){s.romIndex=guessed.i;f.queryRom=guessed.sku;f.regionRom=guessed.r;f.makerRom=guessed.o;return}}
 let q=fromForm&&s.choice?s.choice.code:fromForm&&f.phone?f.phone:d?.model||d?.product||'';
 if(exact.length===1){
   const rom=exact[0];s.romIndex=rom.i;f.queryRom=rom.sku;f.regionRom=rom.r;f.makerRom=rom.o;return;
 }
 if(!fromForm&&d?.product&&s.init.roms.some(m=>m.c===d.product))q=d.product;
 if(s.choice&&fromForm&&s.choice.brand==='OnePlus')q='一加'+s.choice.name;
 f.queryRom=q;
 const candidates=romFilter().filter(m=>[m.sku,m.n,m.c].some(t=>searchKey(t)===searchKey(q))||cleanModel(m.n)===cleanModel(q));
 if(q&&candidates.length===1)s.romIndex=candidates[0].i;
}
function sproutCard(){
 return `<section class="panel mascot"><div class="petText"><div class="row"><h2>小禾</h2><span class="tag">3D 助手</span></div><p id="petline">${esc(s.dev?'发现设备啦，先核对型号和当前版本。':'你好呀！我来帮你检查设备连接。')}</p>${btn('matchrom','匹配固件','firmware','link')}</div><div id="sprout" role="button" tabindex="0" aria-label="点击挥手，拖动旋转" title="点击挥手 · 拖动旋转"></div></section>`
}
let petIndex=0;
function afterRender(){
 if(s.page!=='home')return;
 const lines=['先备份照片和聊天记录，再考虑解锁。','拖动我可以转圈，再点一下我会挥手！','同一型号也有地区差异，记得检查版本。','安装完成后，记得在手机上确认结果。','别忘了用支持数据传输的 USB 线哦。'];
 window.mountSprout($('#sprout'),s.dev?.serial||'',()=>{$('#petline').textContent=lines[petIndex++%lines.length]})
}
function firmware(){
 const total=s.init.roms.length;
 return `<div class="romBanner"><div><h2>小米 · 红米 · 一加</h2><p>${total} 条 OTA · ${s.init.roms.filter(m=>m.factory).length} 条线刷包 · 2026.12 快照 · 仅从厂商域名下载</p></div>${btn('matchrom','按设备匹配','refresh','primary')}</div>
 <div class="fwgrid"><section class="panel"><div class="split"><h2>选择系统版本</h2>${btn('resetRom','重置','','text')}</div>
 <input data-key="queryRom" id="queryRom" value="${esc(f.queryRom)}" placeholder="手机名、型号或代号，例如 红米 K40、PJD110">
 <div class="line"><div>${select('makerRom','品牌',[['','全部'],['mi','小米 / 红米 / POCO'],['op','一加']])}</div><div>${select('regionRom','销售地区',[['','全部地区'],...Object.entries(geoNames)])}</div></div><div id="romResults">${romResults()}</div></section>
 <div><div id="romDetail">${romDetail()}</div>${summary()}</div></div>`
}
function romResults(){
 const list=romFilter();
 return `<p class="matchCount">${list.length} 条匹配${list.length>80?'，先显示前 80 条':''}</p><div class="romList">${list.slice(0,80).map(m=>`<button class="romRow ${s.romIndex===m.i?'selected':''}" data-do="rom:${m.i}">
 <div><b>${esc(m.n)}</b><small>${esc(m.sku+'  ·  '+m.v)}</small></div><span class="tag ${!m.direct?'warn':''}">${esc(m.direct?geoNames[m.r]||m.r:'需授权')}</span></button>`).join('')||notice('未找到匹配项，请尝试精确的设备代号或型号编号。不要选择名字相似的其他机型。')}</div>`
}
function romDetail(){
 const m=romById();
 if(!m)return panel('固件匹配',steps(['连接手机时自动比对零售型号、产品分支和销售地区。','离线可按手机名称搜索。相同代号的地区版本不能混刷。','选择版本后，先在线核对包头。下载后会检查升级载荷，再由原厂恢复环境核验签名。'])+notice('目录包含历史版本，不保证最新。下载入口不等于此设备可自动安装。')+row(link('mios','小米官方支持'),link('coloros','ColorOS 升级助手')));
 const match=exactHardware(m,s.dev),probe=s.probe?.index===m.i?s.probe.data:null;
 const conflict=s.dev?.conflict||((s.dev?.Identified||s.hits.length>0)&&!s.hits.includes(m.i));
 let status=conflict?'信息冲突':match?'分支匹配':s.hits.includes(m.i)?'实机候选':'待核实实机';
 let table=[['产品分支',m.sku],['地区',geoNames[m.r]||m.r],['系统版本',m.v],['发布日期',m.d],['固件来源',m.host||'ColorOS 官方渠道']];
 if(probe)table.push(['在线包头',probe.product+' · '+probe.patch],['实际大小',(probe.size/1073741824).toFixed(2)+' GiB']);
 else if(m.s)table.push(['预估大小',m.s]);
 return panel(m.n,facts(table)+(!m.direct?
 notice('厂商端需要下载授权。已匹配国行版本，可在官方渠道获取完整包后导入。',true)+row(link('coloros','ColorOS 升级助手'),go('ota','导入完整包','ota')):
 (conflict?notice('当前设备与该分支不匹配，禁止自动安装。',true):notice(probe?'厂商服务器返回了完整 A/B 包头。下载后仍需检查文件和版本。':'仅下载到电脑。刷机前需重新核对原机、系统时间、地区及安全补丁。'))+
 actions(btn('romProbe','核对包头','check'),btn('romGet','下载并校验','download','primary',conflict?'disabled':'')))+
 (s.files.ota?.index===m.i?downloaded():'')+(!conflict?factoryEntry(m):''),
 `<span class="tag ${conflict?'warn':''}">${status}</span>`)
}
function downloaded(){
 return `<div class="divider"></div><h3>下载完成</h3><p>ZIP 与升级载荷已核对。请根据手机支持的模式选择下一步。</p>${actions(btn('romInstall','恢复安装','ota','primary'),s.dev?.mode==='device'?btn('romPush','传到手机','phone'):'')}${actions(btn('open:downloads','下载目录','files','text'),go('ota','查看校验详情','arrow','text'))}`
}
function otaTrust(){
 return s.files.ota?.matched?notice('来自已匹配的厂商直链。已检查载荷和文件完整性。最终签名由原厂 Recovery 校验。')+actions(btn('romInstall','开始恢复流程','ota'),s.dev?.mode==='device'?btn('romPush','传到手机','phone'):''):
 input('hash','厂商发布的 SHA-256','从厂商发布页独立复制 64 位校验值','text',64)
}
function unlock(){
 const mi=f.brand==='mi',op=f.brand==='oneplus',pixel=f.brand==='pixel',lenovo=f.brand==='lenovo',moto=f.brand==='moto',oemBrand=['oppo','nubia','meizu','other'].includes(f.brand);
 const rule=s.init.oneplus.find(m=>m.ids.includes(f.opSku));
 let selector=btn('catalog','从 '+s.init.catalog.length+' 条机型中选择','book')+select('brand','设备品牌',brands);
 if(pixel)selector+=select('pixel','具体型号',[['','请选择型号'],...s.init.pixels.map((p,i)=>[p,`Pixel ${pixelNames[i]}  ·  ${p}`])]);
 if(op)selector+=select('opSku','一加完整型号编号',[['','选择与手机一致的型号编号'],...s.init.oneplus.flatMap(m=>m.ids.map(id=>[id,'一加 '+m.name+' · '+id])).filter(([id],i,arr)=>arr.findIndex(a=>a[0]===id)===i)]);
 const warning=notice('解锁会清空个人数据，降低设备安全性。请验证备份，仅操作已获授权的设备。',true);
 const state=s.dev;
 let details='';
 if(mi){
  details=steps(['先在手机上完成官方资格申请和账号绑定。工具箱不读取账号。','可用下方按钮切换到 Bootloader。工具箱会下载并核对原版 Mi Unlock 的 SHA-256。','在小米官方窗口中登录并完成最终确认。等待时间和授权结果由小米决定。'])+
   actions(btn('miBoot','切换到 Fastboot','phone'),btn('miLaunch','下载并打开 Mi Unlock','unlock','primary'))+actions(link('mi','官方发布页'),link('mihelp','小米社区教程'));
 }else if(lenovo){
  details=steps(['打开手机/平板「开发者选项」启用 OEM 解锁与 USB 调试，记录设备 SN 与 IMEI。','前往联想 ZUI 官方解锁页提交申请，获取官方下发的 sn.img 解锁文件。','点击下方切换到 Fastboot，选择 sn.img 后执行官方两步解锁（flash unlock + oem unlock-go）。'])+
   (state?.serial?`<div class="row" style="margin:10px 0"><span class="tag">当前 SN · ${esc(state.serial)}</span>${btn('copySn','复制 SN','copy','link')}</div>`:'')+
   fileInfo('unlock','img','选择联想官方下发的 sn.img 解锁文件')+
   actions(btn('miBoot','切换到 Fastboot','phone'),btn('lenovoUnlock','验证并执行联想解锁','unlock','primary'))+
   actions(link('lenovoUnlock','联想 ZUI 官方解锁页'),link('lenovo','联想官方支持'));
 }else if(moto){
  details=steps(['打开手机「开发者选项」启用 OEM 解锁与 USB 调试，进入 Bootloader 模式。','点击「读取 Unlock Data」，自动拼接为单行字符串，前往摩托罗拉官网提交获取官方解锁码。','将官网邮箱收到的 20 位官方解锁码填在下方，点击一键预检并解锁。'])+
   actions(btn('miBoot','切换到 Fastboot','phone'),btn('motoData','读取 Unlock Data','check'))+
   (s.motoData?`<div class="mono">${esc(s.motoData)}</div>`+actions(btn('copyMotoData','复制 Unlock Data','copy','link')):'')+
   input('motoKey','摩托罗拉官方解锁码','粘贴官网邮件收到的 20 位字母数字解锁码','text',32)+
   actions(btn('motoUnlock','使用官方解锁码解锁','unlock','primary'),link('moto','摩托罗拉官方解锁页'));
 }else if(pixel||op){
  details=steps([op?'先用正常系统的 ADB 读取一加品牌和零售型号，工具只接受名单中的准确编号。':'选择设备对应的 Pixel 型号，核对代号。','工具可自动切换到 Bootloader，检查原机序列号、锁状态及 OEM 解锁许可。','请在电脑及手机上分别确认。未授权或关键变量缺失时停止，不尝试其他解锁命令。'])+
   actions(btn('unlockNow','一键发起解锁','unlock','primary'),btn('scan','刷新状态','refresh'))+
   (op&&rule?notice('匹配一加 '+rule.name+' · '+f.opSku+'，将走'+(rule.standard?'标准 Fastboot':'旧版 OEM')+' 流程。是否允许取决于设备当前固件。')+btn('wiki:'+rule.code,'社区机型资料','out','link'):'');
 }else if(oemBrand){
  const tips={
   oppo:'OPPO / 真我 realme 需先安装厂商「深度测试」APK 并通过审核，进入 Fastboot 且设备报告允许 OEM 解锁（get_unlock_ability=1）后，方可执行标准 Fastboot 解锁。',
   nubia:'努比亚 / 红魔 / 中兴不同机型与固件版本的 BL 政策差异较大。请先进入 Fastboot 查询锁状态与 OEM 许可，仅在设备明确允许时执行标准解锁。',
   meizu:'魅族设备可先查询 Fastboot 锁状态与 OEM 解锁许可；如厂商未开放解锁，请通过 Flyme 官方渠道获取支持。',
   other:'其他国产或国际 Android 机型请先开启开发者选项中的「OEM 解锁」，进入 Fastboot 核实 get_unlock_ability=1 后再发起标准解锁。'
  }[f.brand];
  const extraLinks=f.brand==='oppo'?[link('oppo','OPPO 支持'),link('realme','真我支持'),link('coloros','ColorOS 助手')]:
   f.brand==='nubia'?[link('nubia','努比亚支持'),link('zte','中兴支持')]:
   f.brand==='meizu'?[link('meizu','Flyme 官网')]:[link('lineage','机型资料')];
  details=notice(tips)+
   actions(btn('miBoot','切换到 Fastboot','phone'),btn('blInfo','查高通 / 联发科 BL 状态','check'),btn('oemUnlock','标准 Fastboot 解锁','unlock','primary'))+
   row(...extraLinks,link('lineage','机型资料'));
 }else{
  const policy={
   vivo:'vivo / iQOO 官方目前不面向普通用户开放 Bootloader 解锁接口，请通过官方系统升级或售后网点进行维护。',
   honor:'荣耀官方已关闭常规 Bootloader 解锁码申请通道，请通过荣耀官方支持与荣耀手机助理进行恢复。',
   huawei:'华为官方已关闭 Bootloader 解锁码通道，请通过华为官方支持与华为手机助手进行恢复。',
   samsung:'三星国行/海外版解锁策略因地区与芯片而异，需在 Download 模式按官方指引处理，不走标准 Fastboot。'
  }[f.brand]||'此品牌没有接入可核实的官方解锁接口。请按完整机型和系统版本查询官方支持。';
  details=notice(policy)+actions(btn('blInfo','查当前 BL 状态','check'),f.brand==='other'?'':link(f.brand,'品牌官方支持'),link('lineage','机型资料'));
 }
 const tagText=mi?'厂商工具':lenovo?'ZUI 官方 sn.img':moto?'官网解锁码':op||pixel?'设备端授权':oemBrand?'官方许可 / 标准 FB':'官方支持';
 return cols(panel('选择设备',selector+modelNote()+warning+details,`<span class="tag">${tagText}</span>`),
 summary()+panel('版本与许可',facts([['OEM 许可',state?.ability==='1'?'允许':state?.ability==='0'?'不允许':'未确认'],['系统型号',state?.model],['系统分支',state?.variant],['系统版本',state?.increment||state?.os||state?.build],['BL 版本',state?.loader],['安全补丁',state?.patch]])+'<p>支持小米、一加、联想/拯救者/小新、摩托罗拉、Pixel 以及已取得官方 OEM 许可的国产机型标准 Fastboot 解锁。工具箱严格使用官方与标准协议，不内置破解版商业工具或漏洞绕过脚本，确保分享给他人使用时安全可靠、不触发杀软误报。</p>'+actions(btn('blInfo','查询高通 / 联发科 BL 状态','check'),link('bl','Android 解锁规范'))+vendorLinks(f.brand)))
}

async function withDownload(title,call){
 const cancel=$('#cancelDownload');cancel.hidden=false;cancel.disabled=false;
 cancel.onclick=()=>{cancel.disabled=true;$('#progress').textContent='正在结束下载…';rpc('cancelDownload').catch(()=>{})};
 try{return await job(title,call,'正在连接厂商服务器…')}finally{cancel.hidden=true;cancel.onclick=null}
}
function requiredDevice(){
 if(!s.dev||s.list.length!==1)throw Error('请仅连接一台目标设备。');
 return s.dev
}
async function bootThen(d,family,sku){
 const result=await job('进入 Bootloader',()=>rpc('bootUnlock',{serial:d.serial,product:d.product,family,sku,yes:'yes'}),'只向原序列号发送重启请求，最长等待约 48 秒。');
 s.dev=result;s.serial=result.serial;s.list=[result];render();log('已重新识别 Bootloader 设备');
}
async function domesticAction(a,b,guided=false){
 const m=romById();
 switch(a){
 case 'quickGet':{const exact=fromDescription();if(!exact||exact.i!==Number(b))throw Error('已识别的设备或型号变化，请重新匹配。');s.romIndex=exact.i;return domesticAction('romGet')}
 case 'matchrom':matchRom(s.page==='rescue');goto('firmware');return;
 case 'resetRom':f.queryRom='';f.regionRom='';f.makerRom='';s.manualRom=true;s.romIndex=null;render();return;
 case 'rom':s.romIndex=+b;s.manualRom=true;$$('.romRow').forEach(x=>x.classList.toggle('selected',x.dataset.do==='rom:'+b));$('#romDetail').innerHTML=romDetail();if(innerWidth<990)$('#romDetail').scrollIntoView({block:'start'});return;
 case 'romProbe':{
  const data=await job('正在核对官方包头',()=>rpc('probe',{index:String(m.i)}),'仅从厂商服务器读取前 8 KiB');
  s.probe={index:m.i,data};render();log(m.n+' · 已核对官方包头');toast('已验证包内型号与分支');return
 }
 case 'romGet':{
  const d=s.dev?.product&&(s.hits.includes(m.i)||s.dev.Identified)?s.dev:null;
  const guide=guided&&d;
  const note=guide?((d.mode==='fastboot'||d.mode==='device')?'下载校验通过后，将请求这台手机重启到原厂 Recovery。':'下载后会核对同一台手机。')+'请在手机上选择 Apply update from ADB。写入前还需单独确认风险。':
   d?'下载后会在本地核对载荷。此步骤不会操作手机。':'仅下载。安装前需从实机独立核实代号和版本。';
  ask(guide?'下载并引导恢复':'下载官方系统包',facts([['机型',m.n],['版本',m.v],['地区',geoNames[m.r]],['来源',m.host],['大小',m.s||'以厂商返回为准'],...(guide?[['原机序列号',d.serial],['当前模式',deviceMode(d)]]:[])])+notice(note,!d||!!guide),guide?'下载并继续':'开始下载',async()=>{
    const file=await withDownload('正在下载并验证完整固件',()=>rpc('acquire',{index:String(m.i),serial:d?.serial||'',yes:'yes'}));
    s.files.ota={...file,index:m.i};f.hash='';f.target=file.info.product;log('完成固件下载与校验 · '+m.n);render();
    if(guide){
     if(d.serial!==s.dev?.serial||d.product!==s.dev.product||d.mode!==s.dev.mode)throw Error('设备信息已改变，请重新识别。');
     return domesticAction('romInstall',null,true);
    }
    modalOpen('固件已就绪',facts([['型号',m.n],['设备代号',file.info.product],['构建',file.info.build],['SHA-256',file.info.hash]])+downloaded())
  });return;
 }
 case 'romPush':{
  const d=requiredDevice(),file=s.files.ota;
  if(!file?.matched||d.mode!=='device')throw Error('请先下载匹配的固件，并在正常系统中授权 USB 调试。');
  ask('复制到 Download',facts([['目标',d.model],['系统包',file.description]])+notice('完成后请在手机的官方系统更新器中选择本地安装。此步骤仅传送 ZIP，不会启动刷写。'),'确认传送',async()=>{
   const outputText=await job('正在核对并复制 ZIP',()=>rpc('device',{serial:d.serial,mode:d.mode,act:'push',file:file.id,hash:file.info.hash,yes:'yes'}),'请保持 USB 连接');
   output('传输完成',outputText)
  });return;
 }
 case 'romInstall':{
  const d=requiredDevice(),file=s.files.ota;
  const pkg=s.init.roms[file?.index];
  if(!file?.matched||!pkg||!s.hits.includes(file.index)||d.conflict||d.product!==file.info.product)throw Error('原机代号与包内目标不符，或信息不足。请回到设备救援重新检测，核对代号及地区。');
  if(!d.Identified&&f.current?.trim()!==pkg.v){
   f.resBranch=String(pkg.i);f.resRoute='ota';s.rescueTab='device';goto('rescue');toast('请先独立核对并填写原机完整系统版本');return
  }
  f.target=d.product;
  if(d.mode==='sideload'){modal.close();return prepare('ota')}
  if(!['device','recovery','fastboot'].includes(d.mode))throw Error('请先进入 Fastboot 或原厂 Recovery。');
  const enter=async()=>{
   const back=$('#cancelDownload');let cancelled=false;
   back.hidden=false;back.disabled=false;back.textContent='停止等待';
   back.onclick=()=>{cancelled=true;back.disabled=true};
   try{await job('等待原机进入 Sideload',async()=>{
    if(d.mode!=='recovery')await rpc('device',{act:'recovery',serial:d.serial,mode:d.mode,product:d.product,single:'yes',yes:'yes'});
    const end=Date.now()+120000;
    while(Date.now()<end){
     $('#progress').textContent='在原厂 Recovery 选择 Apply update from ADB · '+Math.ceil((end-Date.now())/1000)+' 秒';
     await new Promise(resolve=>setTimeout(resolve,2000));
     if(cancelled)return;
     const scan=await rpc('scan',{serial:d.serial});
     if(!scan.devices.length)continue;
     if(scan.devices.length!==1||scan.current?.serial!==d.serial)throw Error('设备或串号变化，已停止。');
     if(scan.warning||scan.current.conflict||(scan.current.product&&scan.current.product!==file.info.product))throw Error('设备枚举异常或产品代号变化，请重新检测。');
     if(scan.current.mode==='sideload'){
      const original=f.current;applyScan(scan);
      if(!s.hits.includes(file.index))throw Error('原机分支无法复核。请重新识别。');
      f.current=original;f.resBranch=String(file.index);render();return
     }
    }
    throw Error('未检测到 Sideload。未写入设备。若原厂不支持，请使用系统更新器或厂商服务。')
   })}finally{back.hidden=true;back.textContent='取消下载';back.onclick=null}
   if(cancelled){toast('已停止等待，未发送刷写命令');return}
   await prepare('ota')
  };
  if(guided)return enter();
  ask('进入原厂恢复流程',facts([['设备',nameOf(d)],['序列号',d.serial],['版本',file.description]])+notice('请在原厂 Recovery 选择 Apply update from ADB，工具会等待原序列号的 Sideload，再显示写入确认。当前在 Fastboot 或系统内时将请求重启到 Recovery。缺少此菜单请联系厂商。',true),'继续',enter);return;
 }
 case 'miLaunch':{
  ask('打开小米官方解锁工具',facts([['版本','Mi Unlock 7.6.727.43'],['下载','约 114 MiB · 小米官方 CDN'],['来源','cdn.cnbj1.fds.api.mi-img.com']])+notice('程序将核验并解压到本机用户目录，然后启动官方 EXE。解锁会清空手机，账号登录和最终决定由小米官方工具处理。',true),'校验并打开',async()=>{
   const message=await withDownload('准备小米官方工具',()=>rpc('miStart',{yes:'yes'}));log('已启动小米官方工具');output('Mi Unlock',message)
  });return;
 }
 case 'copySn':{
  const d=requiredDevice();await rpc('copy',{text:d.serial});toast('已复制设备 SN · '+d.serial);return
 }
 case 'copyMotoData':{
  if(!s.motoData)throw Error('请先读取 Unlock Data。');await rpc('copy',{text:s.motoData});toast('已复制 Unlock Data');return
 }
 case 'motoData':{
  const d=requiredDevice();
  const res=await job('读取摩托罗拉 Unlock Data',()=>rpc('motoUnlockData',{serial:d.serial}));
  s.motoData=res.data;log('已读取摩托罗拉 Unlock Data');render();toast('已读取并拼接为单行字符串');return
 }
 case 'blInfo':{
  const d=requiredDevice();
  const text=await job('查询高通 / 联发科 BL 状态',()=>rpc('blInfo',{serial:d.serial}));
  log('已完成 Fastboot BL 状态查询');output('Bootloader 锁状态检测',text);return
 }
 case 'lenovoUnlock':{
  const d=requiredDevice();
  if(!s.files.unlock)throw Error('请先选择联想 ZUI 官方下发的 sn.img 解锁文件。');
  if(d.mode!=='fastboot')throw Error('请先点击「切换到 Fastboot」进入 Bootloader 模式。');
  return prepare('unlock',false,null,'','lenovo');
 }
 case 'motoUnlock':{
  const d=requiredDevice();
  if(!/^[A-Za-z0-9]{16,32}$/.test((f.motoKey||'').trim()))throw Error('请先粘贴从摩托罗拉官网获取的 16-32 位字母数字解锁码。');
  if(d.mode!=='fastboot')throw Error('请先点击「切换到 Fastboot」进入 Bootloader 模式。');
  return prepare('unlock',false,null,'','moto');
 }
 case 'oemUnlock':{
  const d=requiredDevice();
  if(d.mode!=='fastboot')throw Error('请先切换到 Bootloader Fastboot 模式，确认设备已开启 OEM 解锁许可。');
  return prepare('unlock',false,null,'','oem');
 }
 case 'miBoot':case 'unlockNow':{
  const d=requiredDevice();
  const family=f.brand==='oneplus'?'op':(['mi','pixel','lenovo','moto'].includes(f.brand)?f.brand:'oem');
  const sku=family==='op'?f.opSku:f.pixel;
  if(family==='op'&&(!sku||!d.adbIdentity||sku!==d.model))throw Error('需要先在正常系统中识别原机，选择与 ADB 报告一致的一加型号编号。');
  if(family==='pixel'&&(!sku||sku!==d.product))throw Error('请选择与当前设备一致的 Pixel 型号。');
  if(family==='mi'&&s.choice&&s.choice.code!==d.product)throw Error('所选小米型号与当前设备不符。');
  if(d.mode==='fastboot'){
   if(family==='mi')return toast('已在 Fastboot，请打开 Mi Unlock');
   if(a==='miBoot')return toast('设备已处于 Fastboot 模式');
   return prepare('unlock');
  }
  if(d.mode!=='device')throw Error('请授权 USB 调试，并确认设备正常连接。');
  ask('切换到 Bootloader',facts([['设备',nameOf(d)],['序列号',d.serial],['产品代号',d.product]])+notice('请保存手机上的工作。工具会自动重启并等待同一设备返回。解锁前还需要单独确认。'),'重启并检查',async()=>{
   await bootThen(d,family,sku);
   if(family==='mi')return domesticAction('miLaunch');
   if(a==='miBoot')return toast('已进入 Fastboot 模式');
   await prepare('unlock');
  });return
 }
 }
}
