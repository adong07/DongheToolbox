s.rescueTab='device';
s.hits=[];
s.ports=null;
s.portHistory=[];
f.serviceBrand='mi';
f.chipFamily='qcom';
const chips={
 qcom:['骁龙 8 至尊版','骁龙 8 Gen 3','骁龙 8 Gen 2','骁龙 8+ Gen 1','骁龙 8 Gen 1','骁龙 888','骁龙 870','骁龙 865','骁龙 855','骁龙 845','骁龙 7+ Gen 3','骁龙 7+ Gen 2','骁龙 778G','骁龙 695','骁龙 680'],
 mtk:['天玑 9400','天玑 9300','天玑 9200','天玑 9000','天玑 8400','天玑 8300','天玑 8200','天玑 8100','天玑 8000','天玑 7300','天玑 7200','天玑 1200','天玑 1100','天玑 900','天玑 810','天玑 700','Helio G99','Helio G95','Helio G90T'],
 unisoc:['紫光展锐 T820','紫光展锐 T770','紫光展锐 T760','紫光展锐 T618','紫光展锐 T616','紫光展锐 T606','紫光展锐 SC9863A']
};
const serviceLinks={mi:[['mios','小米支持'],['miRepair','官方送修']],oneplus:[['oneplus','一加支持'],['coloros','升级助手']],lenovo:[['lenovo','联想支持'],['lenovoUnlock','ZUI 解锁页']],moto:[['moto','摩托罗拉解锁'],['lenovo','联想/Moto 支持']],vivo:[['vivoGuide','固件升级教程'],['vivo','vivo 服务']],oppo:[['oppoGuide','恢复模式教程'],['oppo','OPPO 支持'],['realme','真我支持'],['coloros','升级助手']],nubia:[['nubia','努比亚支持'],['zte','中兴支持']],meizu:[['meizu','Flyme 支持']],honor:[['honor','荣耀支持']]};
function vendorLinks(v){return actions(...(serviceLinks[v]||[['drivers','USB 驱动'],['sideload','恢复说明']]).map(([k,t])=>link(k,t)))}
function branchName(m){return [m.n,geoNames[m.r]||m.r,m.sku].join(' · ')}
function hardwareRows(){return (s.hits||[]).map(i=>s.init.roms[i]).filter(Boolean)}
function applyScan(data){
 const d=data.current;
 s.list=data.devices;s.dev=d;s.serial=d?.serial||'';s.warning=data.warning||'';s.hits=data.hits||[];
 // A printed model number can narrow the read-only catalogue, never substitute for pre-device.
 s.modelHint='';
 if(d&&!d.conflict&&['fastboot','recovery','sideload'].includes(d.mode)){
  const ids=[d.model,d.bootSku].filter(x=>x&&/^[a-z0-9_-]{4,32}$/i.test(x));
  const matches=s.init.catalog.filter(x=>x.ids?.split(' / ').some(id=>ids.includes(id))&&(!d.product||x.code===d.product));
  if(matches.length===1){
   const found=matches[0];
   s.modelHint=found.brand+' '+found.name+' · '+found.code;
   if(!d.product&&!s.hits.length&&['Xiaomi','OnePlus'].includes(found.brand)){
    s.hits=s.init.roms.filter(m=>m.c===found.code&&(!d.region||d.region===m.r)&&
     (found.brand==='Xiaomi'?m.o==='mi':m.o==='op'&&ids.includes(m.sku))).map(m=>m.i);
   }
  }
 }
 const rows=hardwareRows();
 const key=d?[d.serial,d.product,d.bootSku,d.region].join('|'):'';
 if(key&&s.deviceKey!==key){
  f.resBranch='';f.current='';f.resRoute='';f.stockPart='';s.plan=null;
  if(s.deviceKey)s.stock=null;
  s.deviceKey=key;
 }
 if(!d)return;
 const names=[...new Set(rows.map(m=>m.n.replace(/ (China|Global|EEA|Europe|Russia|Taiwan|India|Indonesia|Turkey|Japan)$/i,'')))];
 if(names.length===1)d.display=names[0];
 else if(names.length>1)d.display=d.product+' · '+rows.length+' 个分支';
 if(rows.length===1)f.resBranch=String(rows[0].i);
 else if(!rows.some(m=>String(m.i)===f.resBranch))f.resBranch='';
}
function rescue(){
 const tabs=[['device','设备救援','phone'],['ports','9008 / MTK','usb'],['ai','故障诊断','rescue']];
 return `<div class="resTabs">${tabs.map(([k,title,i])=>btn('resTab:'+k,title,i,s.rescueTab===k?'active':'')).join('')}${btn('rescueGuide','恢复教程','book','link')}</div>`+
   (s.rescueTab==='ports'?portPage():s.rescueTab==='ai'?diagnosisPage():deviceRescue());
}
function rescueGuide(){
 modalOpen('开不了机，怎样连接？',steps([
 '只连接一台手机。检查 Windows 驱动，在工具箱设置安装 Android 平台工具。Fastboot 本身不要求先在系统开启 USB 调试。',
 '按厂商说明进入 Fastboot 或原厂 Recovery。先识别代号，再进入 Apply update from ADB。部分 Recovery 不提供此菜单，也可能不公开型号。',
 '核对原销售地区和完整系统版本。不要把 Bootloader 版本、防回滚值或 Android 大版本当作完整固件版本。没有确切原版本时，禁止照抄候选包版本。',
 '完整 OTA 交给原厂恢复环境验证签名。只有明确刷错 boot 或 init_boot 且已解锁时，才恢复同版启动镜像。不要尝试清空数据或回锁来排错。',
 '如果仅出现 9008 或 MTK 端口，请导出检测报告，联系品牌服务。进液、异常发热或鼓包时停止通电。'
 ])+actions(link('sideload','Sideload 说明'),link('drivers','USB 驱动'),link('vivoGuide','vivo 固件升级'),link('oppoGuide','OPPO 恢复模式'),link('mios','小米支持'),link('oneplus','一加服务')));
}
function deviceRescue(){
 const d=s.dev, rows=hardwareRows(), one=s.list.length===1;
 const m=rows.find(x=>String(x.i)===f.resBranch);
 const fast=d?.mode==='fastboot', canStock=fast&&d.locked==='0'&&d.userspace==='no'&&['a','b'].includes(d.slot);
 const channel=m?.factory&&fast&&f.resRoute==='factory'?'factory':'ota';
 const stock=channel==='factory';
 const label=!s.init.ready?'先配置 Android 平台工具':!d&&s.list.length?'请选择需要检查的手机':!d?'连接无法开机的手机':d.conflict?'设备信息有冲突':m?m.n:s.modelHint||nameOf(d);
 const caption=!d?'直接连接 Fastboot 或原厂 Recovery，无需提前开启系统 USB 调试。':[deviceMode(d),d.product||'未报告代号',mask(d.serial),d.source].filter(Boolean).join('  ·  ');
 const hero=`<div class="resHero"><div class="rSymbol">${icon(d?'phone':'usb',26)}</div><div><h2>${esc(label)}</h2><p>${esc(caption)}</p></div>${s.list.length>1?btn('devices','选择手机','phone','soft'):btn('scan',s.init.ready?'重新检测':'开始配置',s.init.ready?'refresh':'settings','primary')}</div>`;
 const status=(!one&&s.list.length?notice('操作前只保留一台真机，并断开模拟器。',true):'')+(s.warning||s.error?notice(s.warning||s.error,true):'');
 const factsPanel=panel('识别依据',d?facts([['连接模式',deviceMode(d)],['设备代号',d.product],['型号 / SKU',d.model||d.bootSku],['产品分支',d.variant||d.listedProduct],['系统版本',d.increment||d.os||d.build],['安全补丁',d.patch],['BL 版本',d.loader],['BL 状态',d.locked==='0'?'已解锁':d.locked==='1'?'已锁定':'未知'],['当前槽位',d.slot?.toUpperCase()],...(d.anti?[['防回滚值',d.anti]]:[])])+
 (d.remembered?notice('部分字段来自本次会话相同序列号的前序模式。'):'')+row(go('phone','设备详情','arrow','link')):
 steps(['进入 Fastboot 或原厂 Recovery 后连接电脑。','检查 USB 驱动和数据线。仅出现高通或联发科端口时切换到上方端口检测。'])+actions(link('drivers','驱动说明'),btn('resTab:ports','检测底层端口','usb','link')));
 const right=factsPanel+panel('官方恢复渠道',row(link('mios','小米 / 红米'),link('oneplus','一加'),link('vivoGuide','vivo'),link('oppo','OPPO'))+'<p>原厂恢复菜单因机型而异。缺少安装入口时，请使用品牌支持渠道。</p>');
 let body='';
 if(!rows.length){
  const tip=!d?'连接后自动读取设备代号，匹配小米、红米及一加的固件分支。也可先查看离线版本库。':
    d.conflict?'设备代号、型号或版本记录冲突。停止刷写，断开其他设备后重新识别。':
    !d.product?'设备没有返回产品代号。若仅显示 Sideload，先退出该模式，在 Fastboot 或可读取属性的原厂 Recovery 里重新检测。':
    '未找到可核对的固件分支。请核对原厂机型资料，不要选择相近的型号。';
  body=notice(tip,!!d)+steps(['按实机代号、SKU 和地区查找官方版本。','检查包头、文件完整性和安装条件。','预检通过后，核对目标设备并确认风险。'])+
     actions(btn('matchrom','浏览官方固件','firmware','primary'),btn('resTab:ai','分析故障','rescue'),btn('resTab:ports','9008 / MTK','usb'));
 }else{
  body=(!d.product?notice('仅识别到型号线索。可浏览或下载固件，不能替代实机代号进行刷写。',true):'')+
   select('resBranch','实机候选 · 核对销售地区',[['','请选择原机分支'],...rows.map(x=>[String(x.i),branchName(x)])]);
  if(!m)body+=notice('同一代号可能对应多个机型或地区。工具没有替你选择国行版。请根据包装标签、原系统记录或官方信息核对。',true);
  else{
   if(fast&&m.factory&&d.product)body+=select('resRoute','恢复方式',[['ota','完整 OTA  ·  转入原厂 Recovery'],['factory','Fastboot  ·  恢复同版启动镜像']]);
   const file=stock?m.factory:m;
   body+=`<div class="resVersion"><div><b>${esc(file.v)}</b><p>${esc([stock?'Fastboot · TGZ':'Recovery · ZIP',file.d,file.s].filter(Boolean).join('  ·  '))}</p></div><span class="tag">${esc(geoNames[m.r]||m.r)}</span></div>`;
   if(!d.product)body+=actions(btn('rescueMatch:'+m.i,'查看固件与来源','firmware','primary'));
   else if(stock)body+=stockControls(m,canStock,one);
   else if(!m.direct)body+=notice('该版本需要厂商授权。可通过 ColorOS 升级助手查询，已持有官方完整包时可进入 OTA 页核对。',true)+actions(link('coloros','ColorOS 升级助手'),go('ota','导入完整包','ota'));
   else{
    const ready=s.files.ota?.index===m.i&&s.files.ota.matched;
    body+=notice(fast?'Fastboot 无法直接安装 OTA。确认后可尝试重启至原厂 Recovery，手机必须提供 Apply update from ADB。':'请确认原厂 Recovery 支持 Apply update from ADB。传输结束后，在手机上核对签名和安装结果。');
    if(!d.Identified)body+=originalVersion();
    body+=actions(btn('guided:'+m.i,ready?'预检并恢复':'下载并引导恢复',ready?'check':'download','primary',(!one||!d.product||s.warning)?'disabled':''),btn('rescueMatch:'+m.i,'查看固件','firmware'));
    if(ready)body+=actions(btn('open:downloads','下载目录','files','link'));
   }
  }
 }
 return hero+status+cols(panel('匹配与恢复',body,`<span class="tag">${rows.length?rows.length+' 个候选':'先识别，再写入'}</span>`)+
  panel('刷写前须知','<p>请保证电量充足、连接稳定。刷写可能导致数据丢失或设备无法启动。请仅操作本人或已获授权的设备，确认风险后再继续。</p>'+row(btn('resTab:ai','不确定故障原因？先诊断','rescue','link'))),right);
}
function originalVersion(){
 return input('current','独立核实的原机完整系统版本','请查原机记录，切勿照抄候选版本','text',96)+'<p>原机信息不足时仅允许同版恢复。找不到原版本请停止，不要猜测。</p>'
}
function stockControls(m,canStock,one){
 const ready=s.stock?.index===m.i;
 const blocked=!canStock||!one||!!s.warning;
 let out=notice(canStock?'仅用于刷错启动镜像后的恢复。只写入当前槽位的指定分区，不执行包内脚本，不清空或回锁。':'设备需明确处于已解锁的 Bootloader，并能读取 A/B 槽位。当前仅可下载，不能写入。',!canStock);
 if(ready){
  out+=facts([['归档 SHA-256',s.stock.sha]])+actions(btn('open:downloads','下载目录','files','link'));
  if(!blocked)out+=select('stockPart','曾经修改的分区',[['','请核对后选择'],...s.stock.images.map(x=>[x.part,x.info.name+'  ·  '+Math.round(x.info.size/1048576)+' MiB'])])+originalVersion()+actions(btn('stockRestore:'+m.i,'预检同版恢复','check','primary'));
 }else out+=actions(btn('factoryGet:'+m.i,'下载并提取启动镜像','download','primary',one?'':'disabled'),btn('factoryProbe:'+m.i,'核对包头','check'));
 return out;
}

function portDetails(){
 if(s.portError)return notice('Windows 设备枚举失败。'+s.portError,true);
 if(!s.ports)return '<p>正在查询 Windows 即插即用设备…</p>';
 const live=s.ports;
 const cards=live.map(p=>`<div class="resVersion"><div><b>${esc(p.mode)}</b><p>${esc(p.id+' · '+p.driver)}</p></div><span class="tag">${esc(p.port||'未分配 COM')}</span></div>`).join('');
 const mismatch=live.length>1?'检测到多个接口，请仅连接一台目标设备。':live.length===1&&f.chipFamily!==live[0].family?'端口与所选芯片平台不一致，请重新核实。':'';
 return (cards||notice('未发现 9008 或 MTK 接口。请检查 USB 数据线、接口和厂商驱动。'))+
   (mismatch?notice(mismatch,true):'')+`<p>最近扫描 ${esc(s.portTime)} · ${s.auto?'页面停留时自动刷新':'自动刷新已暂停'}</p>`+
   (s.portHistory.length?'<div class="divider"></div><h3>本次连接记录</h3>'+s.portHistory.slice(0,5).map(v=>'<p>'+esc(v)+'</p>').join(''):'');
}
async function readPorts(force=false){
 if(s.portBusy||s.busy||s.page!=='rescue'||s.rescueTab!=='ports'||(document.hidden&&!force))return;
 s.portBusy=true;
 try{
  const ports=await rpc('ports');s.portError='';s.portTime=new Date().toTimeString().slice(0,8);
  const prior=s.ports||[];
  for(const p of ports)if(!prior.some(x=>x.id===p.id&&x.port===p.port&&x.driver===p.driver)){
   s.portHistory.unshift([s.portTime,p.mode,p.port,p.driver].filter(Boolean).join(' · '));
  }
  s.portHistory=s.portHistory.slice(0,16);s.ports=ports;
  if(ports.length===1&&!f.chipModel&&!s.chipChosen&&f.chipFamily!==ports[0].family&&!document.activeElement.matches('input,select,textarea')){
    f.chipFamily=ports[0].family;if($('#servicePorts'))render();
  }
 }catch(e){s.portError=e.message;s.ports=null}
 finally{s.portBusy=false;if($('#servicePorts'))$('#servicePorts').innerHTML=portDetails()}
}
setInterval(()=>{if(s.auto&&!modal.open)readPorts()},2200);
function portPage(){
 const chipsHere=chips[f.chipFamily]||[];
 return `<div class="resHero"><div class="rSymbol">${icon('usb',26)}</div><div><h2>底层端口检测</h2><p>从 Windows 读取 USB 设备状态，无需 ADB 或系统授权。</p></div>${btn('getPorts','重新扫描','refresh','primary')}</div>`+
 cols(panel('USB 接口',`<div id="servicePorts">${portDetails()}</div>`,'<span class="tag">只读</span>')+
 panel('送修前核对',steps(['端口可能只出现几秒。请保留检测记录，检查有无驱动错误。','用机身标签或官方规格核对完整型号和处理器。不要按端口或处理器猜测固件。','需要深度刷写时，将报告交给有厂商授权的维修人员。'])+vendorLinks(f.serviceBrand)),
 panel('处理器与机型',select('serviceBrand','设备品牌',[['mi','小米 / 红米 / POCO'],['oneplus','一加'],['lenovo','联想 / 拯救者 / 小新'],['moto','摩托罗拉'],['vivo','vivo / iQOO'],['oppo','OPPO / 真我 realme'],['nubia','努比亚 / 红魔 / 中兴'],['meizu','魅族'],['honor','荣耀']])+
 select('chipFamily','芯片平台',[['qcom','高通 · 9008'],['mtk','联发科 · MTK'],['unisoc','紫光展锐 · SPD']])+select('chipModel','处理器型号 · 手动记录',[['','待核实'],...chipsHere.map(c=>[c,c]),['other','其他型号']])+
 (f.chipModel==='other'?input('otherChip','其他处理器型号','按官方规格填写','text',50):'')+
 input('repairSku','完整机型编号','请勿填写 IMEI 或序列号','text',50)+input('repairBuild','系统版本号','无法确定可留空','text',96)+
 notice('处理器选择仅用于维修记录。工具不发送底层指令，不代办授权。')+
 actions(btn('portReport','导出检测报告','download','primary'),link('drivers','驱动说明'))));
}
function reportText(){
 const lines=['东禾工具箱 1.4.0 · 端口检测报告',new Date().toLocaleString(),'仅供诊断，未执行刷写。','',
 '品牌  '+$('#serviceBrand').selectedOptions[0].text,'平台  '+$('#chipFamily').selectedOptions[0].text,'处理器（手填）  '+((f.chipModel==='other'?f.otherChip:f.chipModel)||'待核实'),
 '机型（手填）  '+(f.repairSku||'待核实'),'原版本（手填）  '+(f.repairBuild||'未知'),'',
 '最近一次枚举  '+(s.portTime||'未完成'),...(s.portError?['扫描失败']:s.ports?.length?s.ports.map(p=>[p.mode,p.id,p.port,p.driver].join('  ')):['无匹配端口']),
 '','近期出现过的端口',...s.portHistory];
 return lines.join('\r\n');
}
function factoryEntry(m){
 const pack=m.factory;
 if(!pack)return '';
 return '<div class="divider"></div><h3>Fastboot 线刷包</h3>'+facts([['系统版本',pack.v],['发布日期',pack.d],['容量',pack.s]])+
   '<p>仅提取 boot / init_boot。恢复前需核实同版，禁止整包脚本刷写。</p>'+
   actions(btn('factoryProbe:'+m.i,'核对线刷包头','check'),btn('factoryGet:'+m.i,'下载并提取','download'));
}
async function factoryAction(a,m){
 const factory=m?.factory;
 if(!factory)throw Error('该分支没有线刷包。');
 if(a==='factoryProbe'){
  const bytes=await job('检查线刷包',()=>rpc('factoryProbe',{index:String(m.i)}),'从厂商读取前 64 KiB 并比对产品及版本');
  output('线刷包目录匹配',[m.n,factory.v,factory.file,(bytes/1073741824).toFixed(2)+' GiB','尚未下载完整文件。'].join('\n'));return;
 }
 const d=s.dev;
 if(d&&d.product&&!s.hits.includes(m.i))throw Error('实机报告与当前分支不符。');
 ask('下载 Fastboot 原厂包',facts([['分支',branchName(m)],['版本',factory.v],['来源','cdnorg.d.miui.com'],['容量',factory.s],['校验',factory.digest.length===32?'索引 MD5 + 本地 SHA-256':'文件名摘要前缀 + 本地 SHA-256']])+
 notice('仅保存到电脑，提取启动镜像。摘要用于检查传输，不能证明厂商签名。请预留额外 1.5 GiB。不会执行归档中的脚本。',true),'开始下载',async()=>{
  const data=await withDownload('下载并提取原厂启动镜像',()=>rpc('factory',{index:String(m.i),yes:'yes',serial:d?.product?d.serial:''}));
  s.stock={...data,index:m.i};f.stockPart='';f.resBranch=String(m.i);f.resRoute='factory';f.current='';s.rescueTab='device';
  log('线刷包已提取 · '+data.version);goto('rescue');
  modalOpen('已提取原厂镜像',facts([['原厂版本',data.version],['归档 SHA-256',data.sha],...data.images.map(x=>[x.info.name,x.info.hash])])+notice('尚未操作手机。仅在明确刷错启动镜像、持有原版本记录时，才在设备救援页继续。')+actions(btn('open:downloads','打开目录','files')));
 });
}
async function rescueAction(a,b){
 const m=s.init.roms[Number(b)];
 switch(a){
  case 'resTab':s.rescueTab=b;goto('rescue');return;
  case 'getPorts':return readPorts(true);
  case 'portReport':{
   const text=reportText();
   ask('核对维修记录','<pre>'+esc(text)+'</pre>'+notice('只保存到本机。分享前请检查手填内容，删除个人信息。'),'另存为',async()=>{if(await rpc('save',{text}))toast('报告已保存')});return;
  }
  case 'rescueGuide':return rescueGuide();
  case 'rescueMatch':s.romIndex=m.i;f.queryRom=m.sku;f.regionRom=m.r;f.makerRom=m.o;s.manualRom=true;goto('firmware');return;
  case 'factoryGet':case 'factoryProbe':return factoryAction(a,m);
  case 'stockRestore':{
   const d=requiredDevice(),file=s.stock?.images.find(x=>x.part===f.stockPart);
   if(!file||s.stock.index!==m.i||!s.hits.includes(m.i))throw Error('请重新核对机型、线刷包和曾经修改的分区。');
   if(f.current?.trim()!==m.factory.v)throw Error('缺少可独立核实的同版记录或版本不一致。请停止刷写。');
   f.target=d.product;f.part=file.part;s.files.original=file;return prepare('restore',true);
  }
  case 'guided':{
   const d=requiredDevice();
   if(!d.product||d.conflict||!s.hits.includes(m.i))throw Error('未取得实机代号或设备信息有冲突。');
   if(!d.Identified&&f.current?.trim()!==m.v)throw Error('原机版本未核实或与候选不同。请根据原系统记录核对，禁止猜测版本。');
   s.romIndex=m.i;
   if(s.files.ota?.index===m.i&&s.files.ota.matched)return domesticAction('romInstall');
   return domesticAction('romGet',null,true);
  }
 }
}
