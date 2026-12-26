// donghe Pro Flash & Deep Extraction Workbench (FlashBox-style compact studio).
Object.assign(paths,{
 deep:'M4 6h16v4H4z M4 14h16v4H4z M8 8h.01 M8 16h.01 M12 10v4 M15 8h2 M15 16h2'
});
Object.assign(pages,{deep:'深度提取'});
Object.assign(views,{deep:deepPage});
Object.assign(s,{
 deepTab:'qcom',deepLogs:[],deepDrawer:false,deepStatus:'就绪',deepPct:0,deepBad:false,
 packs:null,packsLoaded:false,lunFold:{},
 qcomMode:'gpt',qcomParts:[],qcomSel:[],qcomQuery:'',qcomOut:null,qcomXmlOnly:false,
 qcomPackSearch:'',qcomBrand:'',qcomSeries:'',qcomModelId:'',
 mtkParts:[],mtkSel:[],mtkQuery:'',mtkOut:null,
 mtkPackSearch:'',mtkBrand:'',mtkSeries:'',mtkModelId:'',
 adbParts:[],adbSel:[],adbQuery:'',adbOut:null,adbRootMode:''
});
Object.assign(f,{
 qcomMem:'AUTO',qcomLun:'',qcomSkip:'userdata,super',qcomStart:'',qcomSectors:'',qcomWritePart:'',
 mtkBackend:'auto',mtkSkip:'userdata,super',mtkAddr:'',mtkLen:'',mtkWritePart:''
});
const deepBtn=(a,t,i='',cls='soft',extra='')=>btn('deepAction:'+a,t,i,cls,extra);

function logDeep(title,body='',bad=false,pct=100,open=false){
 const t=new Date().toTimeString().slice(0,8);
 s.deepStatus=title;s.deepBad=bad;s.deepPct=pct;
 if(open||bad)s.deepDrawer=true;
 s.deepLogs.push({time:t,title,body:String(body||'').trim(),bad});
 if(s.deepLogs.length>30)s.deepLogs.shift();
}

async function ensurePacks(){
 if(s.packsLoaded)return;
 s.packsLoaded=true;
 try{s.packs=await rpc('resourcePacks')}
 catch(e){s.packs={qc:[],mtk:[]}}
}

function packList(type){return (type==='mtk'?s.packs?.mtk:s.packs?.qc)||[]}
function activePackModel(type){
 const id=type==='mtk'?s.mtkModelId:s.qcomModelId;
 return packList(type).find(x=>x.id===id)||null;
}

function selectedBadgeText(type){
 if(type==='mtk'){
  if(s.files.mtkDa)return '[手动: '+s.files.mtkDa.info.name+']-['+f.mtkBackend.toUpperCase()+']';
  const m=activePackModel('mtk');
  return m?'['+m.brand+' · '+m.name+']-['+f.mtkBackend.toUpperCase()+']':'[通用内置DA]-['+f.mtkBackend.toUpperCase()+']';
 }
 const memLabel=f.qcomMem==='Sdcc'?'EMMC':f.qcomMem==='Ufs'?'UFS':f.qcomMem||'AUTO';
 if(s.files.qcomLoader)return '[手动: '+s.files.qcomLoader.info.name+']-['+memLabel+']';
 const m=activePackModel('qcom');
 return m?'['+m.brand+' · '+m.name+']-['+memLabel+']':'[通用]-['+memLabel+']';
}

const qcChipChips=['888','870','865','855','845','778G','765','710','680','665','660','625','MSM8953'];
const mtkChipChips=['MT6983','MT6895','MT6893','MT6885','MT6877','MT6873','MT6853','MT6833','MT6771','MT6768'];

function openConfigModal(type){
 const isMtk=type==='mtk', list=packList(type);
 const search=isMtk?s.mtkPackSearch:s.qcomPackSearch;
 const brand=isMtk?s.mtkBrand:s.qcomBrand;
 const series=isMtk?s.mtkSeries:s.qcomSeries;
 const modelId=isMtk?s.mtkModelId:s.qcomModelId;
 const kw=(search||'').trim().toLowerCase();
 const filtered=kw?list.filter(m=>[m.brand,m.series,m.name,m.desc,m.loader,m.da1].join(' ').toLowerCase().includes(kw)):list;
 const brands=[...new Set(filtered.map(m=>m.brand))];
 const curBrand=brands.includes(brand)?brand:(brands[0]||'');
 const byBrand=filtered.filter(m=>m.brand===curBrand);
 const seriesList=[...new Set(byBrand.map(m=>m.series))];
 const curSeries=seriesList.includes(series)?series:(seriesList[0]||'');
 const models=byBrand.filter(m=>m.series===curSeries);
 const chips=isMtk?mtkChipChips:qcChipChips;
 const manualFile=isMtk?s.files.mtkDa:s.files.qcomLoader;
 const storageRow=isMtk
  ?`<div class="line"><div><label class="miniLbl">通信后端</label><select data-key="mtkBackend">${options([['auto','自动识别 (推荐)'],['serial','COM 串口'],['usb','WinUSB'],['libusb','libusb']],f.mtkBackend)}</select></div><div><label class="miniLbl">Preloader 文件 (可选)</label>${btn('pick:mtkPl:all',s.files.mtkPl?s.files.mtkPl.info.name:'选择 Preloader (.bin)','files','fileCompact')}</div></div>`
  :`<div class="line"><div><label class="miniLbl">存储芯片类型</label><select data-key="qcomMem">${options([['AUTO','AUTO · 自动识别 UFS / eMMC（推荐）'],['Ufs','UFS（主流新机）'],['Sdcc','eMMC / SDCC（老机型）'],['Spinor','SPI NOR'],['Nand','NAND'],['Nvme','NVMe']],f.qcomMem)}</select></div><div><label class="miniLbl">目标 LUN</label><select data-key="qcomLun">${options([['','全部 LUN（自动扫描）'],['0','仅 LUN 0'],['1','仅 LUN 1'],['2','仅 LUN 2'],['3','仅 LUN 3'],['4','仅 LUN 4'],['5','仅 LUN 5']],f.qcomLun)}</select></div></div>`;

 const html=`<div class="cfgModal">
  <div class="cfgQuickBar">
   ${deepBtn('useGeneric:'+type,'使用通用自动 [通用]-[AUTO]','check','soft')}
   ${btn('pick:'+(isMtk?'mtkDa':'qcomLoader')+':all',manualFile?'手动引导：'+manualFile.info.name:'手动选择本地引导文件 (.elf/.melf/.mbn/.bin)','files','primary')}
   ${deepBtn('importPack','导入外部资源包 (.zip)','plus','soft')}
  </div>
  ${storageRow}
  <div class="divider" style="margin:12px 0"></div>
  <div class="split" style="margin-bottom:8px"><h3>内置${isMtk?'联发科 MTK':'高通 9008'}资源包（${list.length} 套配置）</h3><input class="packSearch" id="ps_${type}" data-packq="${type}" value="${esc(search)}" placeholder="搜索机型或处理器，如 ${isMtk?'天玑1200、MT6893':'拯救者、K40、870'}"></div>
  <div class="chipRow"><span class="chipLbl">处理器快选：</span>${chips.map(c=>`<button class="chip ${kw===c.toLowerCase()?'active':''}" data-do="deepAction:chipPick:${type}:${esc(c)}">${esc(c)}</button>`).join('')}${kw?deepBtn('chipPick:'+type+':','全部','','chip'):''}</div>
  ${list.length?`<div class="packGrid" style="margin-bottom:10px">
   <div><label class="miniLbl">品牌 (${brands.length})</label><select data-packsel="${type}:brand">${brands.map(b=>`<option value="${esc(b)}" ${b===curBrand?'selected':''}>${esc(b)}</option>`).join('')}</select></div>
   <div><label class="miniLbl">系列 (${seriesList.length})</label><select data-packsel="${type}:series">${seriesList.map(x=>`<option value="${esc(x)}" ${x===curSeries?'selected':''}>${esc(x)}</option>`).join('')}</select></div>
   <div><label class="miniLbl">当前筛选结果</label><div class="tag" style="margin-top:4px">${models.length} 个机型</div></div>
  </div>
  <div class="modelList">${models.map(m=>{
   const on=!manualFile&&m.id===modelId;
   const auth=!isMtk&&m.auth&&m.auth!=='None'?`<span class="miniTag crit">需 ${esc(m.auth)} 授权</span>`:!isMtk?'<span class="miniTag okTag">免授权</span>':'';
   return `<button class="modelRow ${on?'on':''}" data-do="deepAction:pickModel:${type}:${esc(m.id)}"><div><b>${esc(m.name)}</b>${m.desc?` <small>${esc(m.desc)}</small>`:''}<div class="monoSmall">${esc(isMtk?(m.da1||'内置 DA'):m.loader)}</div></div><div class="row">${auth}${m.storage?`<span class="miniTag boot">${esc(m.storage)}</span>`:''}</div></button>`;
  }).join('')||'<p style="padding:14px;text-align:center">没有匹配的机型或处理器。</p>'}</div>`:notice('尚未发现内置资源包，请点击上方「导入外部资源包 (.zip)」或「手动选择本地引导文件」。',true)}
 </div>`;
 modalOpen(isMtk?'选择联发科 MTK 设备 / DA 引导 / 配置':'选择高通 9008 设备 / 引导 / 配置',html,actions(btn('close','确定','','primary')));
 modal.classList.add('wideModal');
}
modal.addEventListener('close',()=>modal.classList.remove('wideModal'));

function portStatusHtml(family){
 const live=(s.ports||[]).filter(p=>p.family===family);
 if(!live.length)return `<span class="portPill idle"><i class="dot"></i>${family==='qcom'?'未检测到 9008 端口':'未检测到 MTK 端口'}</span>`;
 return live.map(p=>`<span class="portPill online"><i class="dot live"></i>${esc((p.port||'USB')+' · '+(family==='qcom'?'9008':'MTK'))}</span>`).join(' ');
}

function groupedPartTable(rows,sel,query,prefix,showBlock=false){
 const q=(query||'').trim().toLowerCase();
 const shown=rows.filter(r=>!q||r.name.toLowerCase().includes(q)||(r.file||'').toLowerCase().includes(q)||(r.block||'').toLowerCase().includes(q));
 const badges=r=>(r.boot?'<span class="miniTag boot">启动</span>':'')+(r.critical?'<span class="miniTag crit">字库/基带</span>':'')+(r.huge?'<span class="miniTag huge">大分区</span>':'');
 const head=`<thead><tr><th style="width:48px">${showBlock?'来源':'LUN'}</th><th style="width:38px">#</th><th style="width:34px">选</th><th>标签（分区名）</th><th>${showBlock?'块设备路径':'起始扇区'}</th><th style="width:86px">大小</th><th style="width:118px">属性 / 文件</th></tr></thead>`;
 let body='';
 if(!shown.length){
  body=`<tr><td colspan="7" class="emptyRow">${rows.length?'没有匹配的分区名':showBlock?'暂无分区表。连接已授权 Root 权限的手机或 TWRP / OrangeFox Recovery，点击上方「扫描设备分区表」。':'暂无分区表。点击上方「读取设备分区表」读取真实分区，或切换「使用 XML」加载分区表。'}</td></tr>`;
 }else if(showBlock){
  body=shown.map((r,i)=>{
   const on=sel.includes(r.name);
   return `<tr class="${on?'selRow':''}" data-do="deepAction:toggle:${prefix}:${esc(r.name)}"><td>ADB</td><td>${i+1}</td><td><input type="checkbox" ${on?'checked':''} tabindex="-1"></td><td><b>${esc(r.name)}</b></td><td class="monoCell">${esc(r.block||'—')}</td><td>${esc(r.sizeText||'—')}</td><td>${badges(r)}</td></tr>`;
  }).join('');
 }else{
  // Group by LUN just like 刷机匣!
  const luns=[...new Set(shown.map(r=>r.lun||'0'))];
  let seq=0;
  for(const lun of luns){
   const grp=shown.filter(r=>(r.lun||'0')===lun);
   const foldKey=prefix+':'+lun, folded=!!s.lunFold[foldKey];
   const allChecked=grp.every(r=>sel.includes(r.name));
   body+=`<tr class="lunRow"><td colspan="7"><div class="lunHdr"><button class="lunFoldBtn" data-do="deepAction:foldLun:${prefix}:${esc(lun)}">${folded?'▸':'⌄'} LUN ${esc(lun)} (${grp.length} 项)</button><button class="lunSelBtn" data-do="deepAction:selLun:${prefix}:${esc(lun)}">${allChecked?'取消本 LUN':'全选本 LUN'}</button></div></td></tr>`;
   if(!folded){
    body+=grp.map(r=>{
     seq++;
     const on=sel.includes(r.name);
     return `<tr class="${on?'selRow':''}" data-do="deepAction:toggle:${prefix}:${esc(r.name)}"><td>${esc(r.lun)}</td><td>${seq}</td><td><input type="checkbox" ${on?'checked':''} tabindex="-1"></td><td><b>${esc(r.name)}</b></td><td class="monoCell">${esc(r.start||'—')}</td><td>${esc(r.sizeText||'—')}</td><td>${badges(r)}${r.file?`<small class="fileCell">${esc(r.file)}</small>`:''}</td></tr>`;
    }).join('');
   }
  }
 }
 return `<div class="fbFilterBar">
  <span class="fbLbl">搜索分区:</span>
  <input id="q_${prefix}" data-deepq="${prefix}" value="${esc(query)}" placeholder="请输入分区名（如 boot、modemst1、persist）">
  <span class="fbCount">已选择: <b>${sel.length}</b> / ${rows.length}</span>
  <div class="row">${deepBtn('selPreset:'+prefix+':boot','启动镜像','','chip')}${deepBtn('selPreset:'+prefix+':crit','字库/基带','','chip')}${deepBtn('selPreset:'+prefix+':safe','全选(去大分区)','','chip')}${deepBtn('selPreset:'+prefix+':none','清空','','chip')}</div>
 </div>
 <div class="partWrap tall"><table class="partTbl">${head}<tbody>${body}</tbody></table></div>`;
}

function deepOutStrip(out){
 if(!out)return '';
 const imgs=out.images||[], files=out.files||[];
 return `<div class="outStrip"><div class="split"><b>✔ 提取 / 备份完成：${esc(out.dir||'')}</b>${opens()}</div>`+
  (imgs.length?`<div class="outChips">${imgs.map(img=>`<span class="outChip"><b>${esc(img.info.name)}</b> (${(img.info.size/1048576).toFixed(1)} MiB)${['boot','init_boot'].includes(img.info.type)?' '+deepBtn('loadRoot:'+img.id+':'+img.info.type,'载入Root','','link'):''}</span>`).join('')}</div>`:'')+
  (files.length?`<div class="monoSmall">已导出 ${files.length} 个文件：${esc(files.slice(0,18).join('、')+(files.length>18?' 等…':''))}</div>`:'')+'</div>';
}

function floatingLogCard(){
 const pct=Math.max(0,Math.min(100,s.deepPct||0));
 const body=s.deepLogs.length?s.deepLogs.map(x=>`<div class="flItem ${x.bad?'bad':'ok'}"><div class="flTitle">[${x.time}] ${x.bad?'✖':'✔'} ${esc(x.title)}</div>${x.body?`<pre class="flPre">${esc(x.body)}</pre>`:''}</div>`).join(''):'<div class="flEmpty">等待操作。所有底层握手、LUN 读取进度和错误信息都会实时显示在这里。</div>';
 if(!s.deepDrawer){
  return `<div class="floatBar"><button class="floatToggle ${s.deepBad?'bad':pct===100&&s.deepLogs.length?'ok':''}" data-do="deepAction:toggleDrawer"><span>${s.deepBad?'✖':'●'} ${esc(s.deepStatus)}</span><span>点击此处展开日志 ▴</span></button></div>`;
 }
 return `<div class="floatCard"><div class="floatHead ${s.deepBad?'bad':''}"><span>${s.deepBad?'✖':'✔'} ${esc(s.deepStatus)}</span><div class="row">${deepBtn('copyLog','复制','copy','text')}${deepBtn('clearLog','清空','x','text')}${deepBtn('toggleDrawer','收起 ▾','','text')}</div></div><div class="floatBody">${body}</div><div class="floatProg"><div class="progTrack"><div class="progFill ${s.deepBad?'bad':''}" style="width:${pct}%"></div></div><span>${pct}%</span></div></div>`;
}

function deepQcomPage(){
 const xml=s.files.qcomXml, wimg=s.files.qcomWriteImg;
 const bar1=`<div class="fbBar">
  ${deepBtn('openCfg:qcom','选择设备 / 引导 / 配置','settings','soft')}
  <button class="cfgSummary" data-do="deepAction:openCfg:qcom" title="点击修改机型、处理器引导或存储类型">已选择: <b>${esc(selectedBadgeText('qcom'))}</b></button>
  <div class="fbRight">${portStatusHtml('qcom')}${deepBtn('scanPorts','刷新端口','refresh','soft')}</div>
 </div>`;
 const bar2=`<div class="fbBar sub">
  <div class="modeRadio">
   <button class="${s.qcomMode==='xml'?'on':''}" data-do="deepAction:qcomMode:xml"><i></i>使用 XML</button>
   ${btn('pick:qcomXml:xml',xml?xml.info.name:'选择 XML','files','soft')}
   ${xml?deepBtn('parseXml','解析 XML','check','soft'):''}
   <button class="${s.qcomMode==='gpt'?'on':''}" data-do="deepAction:qcomMode:gpt"><i></i>使用设备分区表</button>
   ${deepBtn('edlGpt','读取设备分区表','refresh','primary')}
   <button class="${s.qcomMode==='sector'?'on':''}" data-do="deepAction:qcomMode:sector"><i></i>自定义地址</button>
  </div>
 </div>`;
 const left=s.qcomMode==='sector'
  ?`<div class="fbPanel"><div class="line"><div>${input('qcomStart','起始扇区 (Start LBA)','例如 0 或 0x1000','text',32)}</div><div>${input('qcomSectors','扇区数量','例如 2048','text',24)}</div></div><p>将从目标 LUN（默认 0）读取原始扇区并保存至导出目录。</p>${actions(deepBtn('edlReadSector','开始扇区回读','download','primary'))}</div>`
  :`<div class="fbPanel">${groupedPartTable(s.qcomParts,s.qcomSel,s.qcomQuery,'qcom',false)}</div>`;
 const right=`<aside class="fbDock">
  <div class="dockGroup"><h4>基础操作</h4>
   ${deepBtn('edlInfo','读信息','info','soft')}
   ${deepBtn('edlGpt','读取设备分区表','refresh','btnEm')}
   ${deepBtn('edlReadParts','回读提取 (已选 '+s.qcomSel.length+')','download','btnVi',s.qcomSel.length?'':'disabled')}
   ${deepBtn('edlBackup',s.qcomXmlOnly?'生成 rawprogram XML':'一键字库备份','files','btnAm')}
   <label class="miniLbl" style="margin-top:4px">跳过大分区</label>
   <input data-key="qcomSkip" value="${esc(f.qcomSkip)}" placeholder="userdata,super">
   ${box('qcomXmlOnlyBox','仅生成 XML',!!s.qcomXmlOnly)}
  </div>
  <div class="dockGroup"><h4>刷入与控制</h4>
   <input data-key="qcomWritePart" value="${esc(f.qcomWritePart)}" placeholder="刷入分区名，如 boot_a">
   ${btn('pick:qcomWriteImg:img',wimg?wimg.info.name:'选择待刷入镜像','plus','fileCompact')}
   ${deepBtn('edlWritePart','刷入指定分区','ota','btnRo',wimg?'':'disabled')}
   ${deepBtn('edlRawProgram','XML 线刷','ota','soft',xml?'':'disabled')}
   <div class="dockRow">${deepBtn('edlReset:Reset','重启','refresh')}${deepBtn('edlReset:Off','关机','x')}</div>
  </div>
 </aside>`;
 return bar1+bar2+`<div class="fbWorkspace"><div class="fbMain">${left}${deepOutStrip(s.qcomOut)}</div>${right}</div>`+floatingLogCard();
}

function deepMtkPage(){
 const wimg=s.files.mtkWriteImg, scatter=s.files.mtkScatter;
 const bar1=`<div class="fbBar">
  ${deepBtn('openCfg:mtk','选择 MTK 设备 / DA / 配置','settings','soft')}
  <button class="cfgSummary" data-do="deepAction:openCfg:mtk">已选择: <b>${esc(selectedBadgeText('mtk'))}</b></button>
  <div class="fbRight">${portStatusHtml('mtk')}${deepBtn('scanPorts','刷新端口','refresh','soft')}</div>
 </div>`;
 const bar2=`<div class="fbBar sub">
  ${deepBtn('mtkGpt','读取设备分区表 (PGPT)','refresh','primary')}
  ${deepBtn('mtkInfo','读取芯片与存储信息','info','soft')}
  <div class="fbRight" style="gap:6px"><input style="width:130px;padding:6px 8px" data-key="mtkAddr" value="${esc(f.mtkAddr)}" placeholder="偏移地址 0x0"><input style="width:130px;padding:6px 8px" data-key="mtkLen" value="${esc(f.mtkLen)}" placeholder="字节数 0x100000">${deepBtn('mtkReadOffset','按地址回读','download','soft')}</div>
 </div>`;
 const left=`<div class="fbPanel">${groupedPartTable(s.mtkParts,s.mtkSel,s.mtkQuery,'mtk',false)}</div>`;
 const right=`<aside class="fbDock">
  <div class="dockGroup"><h4>基础操作</h4>
   ${deepBtn('mtkInfo','读存储信息','info','soft')}
   ${deepBtn('mtkGpt','读取分区表 (PGPT)','refresh','btnEm')}
   ${deepBtn('mtkReadParts','回读提取 (已选 '+s.mtkSel.length+')','download','btnVi',s.mtkSel.length?'':'disabled')}
   ${deepBtn('mtkBackup','一键 MTK 字库备份','files','btnAm')}
   <label class="miniLbl" style="margin-top:4px">跳过大分区</label>
   <input data-key="mtkSkip" value="${esc(f.mtkSkip)}" placeholder="userdata,super">
  </div>
  <div class="dockGroup"><h4>刷入与控制</h4>
   <input data-key="mtkWritePart" value="${esc(f.mtkWritePart)}" placeholder="刷入分区名，如 boot_a">
   ${btn('pick:mtkWriteImg:img',wimg?wimg.info.name:'选择待刷入镜像','plus','fileCompact')}
   ${deepBtn('mtkWritePart','刷入指定分区','ota','btnRo',wimg?'':'disabled')}
   ${btn('pick:mtkScatter:all',scatter?scatter.info.name:'选择 Scatter 文件','files','fileCompact')}
   ${deepBtn('mtkScatter','Scatter 线刷','ota','soft',scatter?'':'disabled')}
   <div class="dockRow">${deepBtn('mtkReboot:normal','重启','refresh')}${deepBtn('mtkReboot:fastboot','FB','phone')}${deepBtn('mtkReboot:shutdown','关机','x')}</div>
  </div>
 </aside>`;
 return bar1+bar2+`<div class="fbWorkspace"><div class="fbMain">${left}${deepOutStrip(s.mtkOut)}</div>${right}</div>`+floatingLogCard();
}

function deepAdbPage(){
 const d=s.dev;
 const est=s.adbParts.filter(r=>s.adbSel.includes(r.name)).reduce((acc,r)=>acc+(r.sizeBytes||0),0);
 const estText=est>0?(est>=1073741824?(est/1073741824).toFixed(2)+' GiB':(est/1048576).toFixed(2)+' MiB'):'0 MiB';
 const bar1=`<div class="fbBar">
  ${deepBtn('adbScan','扫描设备分区表','refresh','primary')}
  ${btn('scan','刷新 ADB 设备','phone','soft')}
  <span class="portPill ${d&&(d.mode==='device'||d.mode==='recovery')?'online':'idle'}"><i class="dot ${d&&(d.mode==='device'||d.mode==='recovery')?'live':''}"></i>${esc(d?nameOf(d)+' · '+deviceMode(d):'未连接 ADB 设备')}</span>
  ${s.adbRootMode?`<span class="miniTag okTag">${s.adbRootMode==='direct'?'Recovery Root':'su Root 已授权'}</span>`:''}
  <div class="fbRight"><span class="muted">支持已 Root 系统或 TWRP / OrangeFox，流式直存电脑不占手机空间</span></div>
 </div>`;
 const left=`<div class="fbPanel">${groupedPartTable(s.adbParts,s.adbSel,s.adbQuery,'adb',true)}</div>`;
 const right=`<aside class="fbDock">
  <div class="dockGroup"><h4>ADB Shell 提取</h4>
   ${facts([['已选分区',s.adbSel.length+' 个'],['预计大小',estText]])}
   ${deepBtn('adbScan','扫描设备分区表','refresh','btnEm')}
   ${deepBtn('adbDump','流式提取已选 ('+s.adbSel.length+')','download','btnVi',s.adbSel.length?'':'disabled')}
  </div>
  <div class="dockGroup"><h4>快捷入口</h4>
   ${opens()}
   ${go('root','前往 Root 助手','root','soft')}
  </div>
 </aside>`;
 return bar1+`<div class="fbWorkspace"><div class="fbMain">${left}${deepOutStrip(s.adbOut)}</div>${right}</div>`+floatingLogCard();
}

function deepPage(){
 ensurePacks();
 const tabs=[['qcom','QC / 高通 9008','usb',deepQcomPage],['mtk','MTK / 联发科','firmware',deepMtkPage],['adb','ADB Shell 提取与字库备份','desk',deepAdbPage]];
 return `<div class="studioHeader"><div class="studioTabs">${tabs.map(([id,t,i])=>deepBtn('tab:'+id,t,i,s.deepTab===id?'on':'')).join('')}</div><div class="studioMeta">${deepBtn('guide','使用教程','book','text')}</div></div>`+tabs.find(x=>x[0]===s.deepTab)[3]();
}

function qcomPayload(extra={}){
 return {loader:s.files.qcomLoader?.id||'',packModel:s.files.qcomLoader?'':(s.qcomModelId||''),memory:f.qcomMem||'AUTO',lun:f.qcomLun,...extra};
}
function mtkPayload(extra={}){
 return {backend:f.mtkBackend,da:s.files.mtkDa?.id||'',pl:s.files.mtkPl?.id||'',packModel:s.files.mtkDa?'':(s.mtkModelId||''),...extra};
}

async function deepAction(a,b,c){
 const prefixMap={qcom:['qcomParts','qcomSel'],mtk:['mtkParts','mtkSel'],adb:['adbParts','adbSel']};
 switch(a){
  case 'tab':s.deepTab=b;if(b!=='adb'&&s.ports===null)rpc('ports').then(p=>{s.ports=p;if(s.page==='deep')render()}).catch(()=>{});goto('deep');return;
  case 'openCfg':await ensurePacks();openConfigModal(b);return;
  case 'toggleDrawer':s.deepDrawer=!s.deepDrawer;render();return;
  case 'qcomMode':s.qcomMode=b;render();return;
  case 'clearLog':s.deepLogs=[];s.deepStatus='就绪';s.deepPct=0;s.deepBad=false;render();return;
  case 'copyLog':{
   const txt=s.deepLogs.map(x=>`[${x.time}] ${x.title}\r\n${x.body}`).join('\r\n\r\n');
   if(!txt)throw Error('暂无日志可复制。');
   await rpc('copy',{text:txt});toast('已复制底层日志');return
  }
  case 'useGeneric':{
   if(b==='mtk'){s.mtkModelId='';s.files.mtkDa=null;f.mtkBackend='auto'}
   else{s.qcomModelId='';s.files.qcomLoader=null;f.qcomMem='AUTO';f.qcomLun=''}
   modal.close();render();toast('已切换为 [通用]-[AUTO]');return
  }
  case 'pickModel':{
   const m=packList(b).find(x=>x.id===c);if(!m)return;
   if(b==='mtk'){s.mtkBrand=m.brand;s.mtkSeries=m.series;s.mtkModelId=m.id;s.files.mtkDa=null}
   else{
    s.qcomBrand=m.brand;s.qcomSeries=m.series;s.qcomModelId=m.id;s.files.qcomLoader=null;
    const map={UFS:'Ufs',EMMC:'Sdcc',SDCC:'Sdcc',SPINOR:'Spinor',NAND:'Nand',NVME:'Nvme',AUTO:'AUTO'};
    f.qcomMem=map[(m.storage||'AUTO').toUpperCase()]||'AUTO';
   }
   modal.close();render();toast('已选择 '+m.brand+' · '+m.name);return
  }
  case 'chipPick':{
   if(b==='mtk')s.mtkPackSearch=c||'';else s.qcomPackSearch=c||'';
   openConfigModal(b);return
  }
  case 'importPack':{
   const file=await job('选择高通或联发科资源包 (.zip)',()=>rpc('pick',{type:'pack'}));
   if(!file)return;
   const packs=await job('解析并导入资源包',()=>rpc('importPack',{file:file.id}));
   s.packs=packs;s.packsLoaded=true;
   logDeep('资源包导入成功','高通 '+packs.qc.length+' 套 / 联发科 '+packs.mtk.length+' 套');
   openConfigModal(s.deepTab==='mtk'?'mtk':'qcom');toast('资源包导入成功');return
  }
  case 'foldLun':{
   const k=b+':'+c;s.lunFold[k]=!s.lunFold[k];render();return
  }
  case 'selLun':{
   const [rowsKey,selKey]=prefixMap[b]||[];if(!rowsKey)return;
   const names=(s[rowsKey]||[]).filter(r=>(r.lun||'0')===c).map(r=>r.name);
   const allOn=names.every(n=>s[selKey].includes(n));
   s[selKey]=allOn?s[selKey].filter(n=>!names.includes(n)):[...new Set([...s[selKey],...names])];
   render();return
  }
  case 'scanPorts':{
   s.ports=await job('扫描 9008 / MTK 底层端口',()=>rpc('ports'));
   logDeep(s.ports.length?'发现 '+s.ports.length+' 个底层端口':'未检测到 9008 或 MTK 端口',
    s.ports.map(p=>p.mode+' '+(p.port||'')+' · '+p.driver).join('\n'),!s.ports.length,100,false);
   render();toast(s.ports.length?'发现 '+s.ports.length+' 个底层端口':'未发现 9008 或 MTK 端口');return
  }
  case 'guide':{
   modalOpen('深度提取与字库备份教程',steps([
    '① 点击「选择设备 / 引导 / 配置」：可直接用默认的 [通用]-[AUTO]，也可从内置资源包按品牌/处理器选取引导，或手动选择本地 .elf / .melf / .mbn 引导（自动识别 UFS 与 eMMC）。',
    '② 连接设备：高通进入 9008 端口，联发科关机按音量键进入 BROM / PreLoader，ADB Shell 需在正常系统授权 Root 或进入 TWRP / OrangeFox Recovery。',
    '③ 读取并提取：点击「读取设备分区表」，勾选 boot / init_boot 或点「字库/基带」预设，点击右侧「回读提取」或「一键字库备份」。'
   ])+actions(link('edlNg','edl-ng 项目'),link('penumbra','Penumbra / Antumbra'),link('drivers','USB 驱动')));return
  }
  case 'toggle':{
   const [,selKey]=prefixMap[b]||[];if(!selKey)return;
   s[selKey]=s[selKey].includes(c)?s[selKey].filter(x=>x!==c):[...s[selKey],c];
   render();return
  }
  case 'selPreset':{
   const [rowsKey,selKey]=prefixMap[b]||[];if(!rowsKey)return;
   const rows=s[rowsKey]||[];
   if(c==='none')s[selKey]=[];
   else if(c==='boot')s[selKey]=rows.filter(r=>r.boot).map(r=>r.name);
   else if(c==='crit')s[selKey]=rows.filter(r=>r.critical).map(r=>r.name);
   else if(c==='safe')s[selKey]=rows.filter(r=>!r.huge).map(r=>r.name);
   render();return
  }
  case 'loadRoot':{
   const all=[...(s.qcomOut?.images||[]),...(s.mtkOut?.images||[]),...(s.adbOut?.images||[])];
   const img=all.find(x=>x.id===b);if(!img)return;
   s.files.image=img;f.kind='restore';if(['boot','init_boot'].includes(c))f.part=c;
   goto('root');toast('已载入 '+img.info.name+' 到 Root 助手');return
  }
  case 'parseXml':{
   if(!s.files.qcomXml)throw Error('请先选择 rawprogram XML 文件。');
   const rows=await job('解析 rawprogram XML',()=>rpc('edlParseXml',{file:s.files.qcomXml.id}));
   s.qcomParts=rows;s.qcomSel=rows.filter(r=>r.boot||r.critical).map(r=>r.name);
   logDeep('解析 XML 成功 · 共 '+rows.length+' 个分区');render();toast('解析到 '+rows.length+' 个分区');return
  }
  case 'edlInfo':{
   try{
    const r=await withDownload('9008 读取设备信息',()=>rpc('edlInfo',qcomPayload()));
    logDeep('9008 设备信息读取完成',r.log,false,100,true);render();
   }catch(e){logDeep('9008 读取信息失败',e.message,true,100,true);render()}
   return
  }
  case 'edlGpt':{
   try{
    const r=await withDownload('正在读取高通 9008 设备分区表 (GPT)',()=>rpc('edlGpt',qcomPayload()));
    s.qcomParts=r.partitions||[];s.qcomSel=[];
    if(r.memoryUsed&&f.qcomMem==='AUTO')f.qcomMem=r.memoryUsed;
    const summary=(r.luns||[]).map(x=>`正在读取 LUN${x.lun} 的 GPT… 成功 (${x.count} 项)`).join('\n');
    logDeep('读取 GPT 分区表成功 · 共 '+s.qcomParts.length+' 个分区 ('+(r.memoryUsed||f.qcomMem)+')',(summary?summary+'\n\n':'')+r.log,false,100,true);
    render();toast('读取 GPT 分区表成功 · 共 '+s.qcomParts.length+' 个分区');
   }catch(e){logDeep('读取 9008 分区表失败',e.message,true,100,true);render()}
   return
  }
  case 'edlReadParts':{
   if(!s.qcomSel.length)throw Error('请先勾选要回读提取的分区。');
   try{
    const r=await withDownload('9008 正在回读 '+s.qcomSel.length+' 个分区',()=>rpc('edlReadParts',qcomPayload({parts:s.qcomSel.join(',')})));
    s.qcomOut=r;logDeep('9008 回读完成 · 共 '+r.images.length+' 个镜像',r.log,false,100,true);render();toast('回读完成，已保存至导出目录');
   }catch(e){logDeep('9008 回读失败',e.message,true,100,true);render()}
   return
  }
  case 'edlBackup':{
   ask(s.qcomXmlOnly?'生成 rawprogram XML':'9008 一键字库备份',
    facts([['目标 LUN',f.qcomLun||'0'],['跳过大分区',f.qcomSkip||'无（全部）'],['模式',s.qcomXmlOnly?'仅生成 XML':'备份分区 + 生成 XML']])+
    notice('只读备份不会修改设备数据。默认已跳过 userdata 和 super，保留关键引导与字库分区。'),
    '开始执行',async()=>{
     try{
      const r=await withDownload('9008 字库备份中',()=>rpc('edlBackup',qcomPayload({lun:f.qcomLun||'0',skip:f.qcomSkip||'',xmlOnly:s.qcomXmlOnly?'yes':'no'})));
      s.qcomOut=r;logDeep('9008 字库备份完成 · '+r.files.length+' 个文件',r.log,false,100,true);render();toast('字库备份完成');
     }catch(e){logDeep('9008 字库备份失败',e.message,true,100,true);render()}
    });return
  }
  case 'edlReadSector':{
   try{
    const r=await withDownload('9008 扇区回读中',()=>rpc('edlReadSector',qcomPayload({lun:f.qcomLun||'0',start:f.qcomStart||'',sectors:f.qcomSectors||''})));
    s.qcomOut={dir:r.dir,images:r.file?[r.file]:[]};logDeep('9008 扇区回读完成',r.log,false,100,true);render();
   }catch(e){logDeep('9008 扇区回读失败',e.message,true,100,true);render()}
   return
  }
  case 'edlWritePart':{
   const part=(f.qcomWritePart||'').trim();if(!part||!s.files.qcomWriteImg)throw Error('请填写目标分区名并选择镜像文件。');
   const phrase='写入 '+part;
   ask('高危确认 · 9008 刷入分区',notice('9008 底层写入将直接覆盖物理分区，请务必先完成字库备份！',true)+
    facts([['目标分区',part],['本地镜像',s.files.qcomWriteImg.info.name],['SHA-256',s.files.qcomWriteImg.info.hash]])+
    `<label class="field">输入「${esc(phrase)}」确认写入</label><input id="deepPhrase" autocomplete="off">`,'确认刷入',async()=>{
     if($('#deepPhrase').value!==phrase)throw Error('确认短语不匹配，已取消。');
     try{
      const r=await withDownload('9008 刷入 '+part,()=>rpc('edlWritePart',qcomPayload({part,file:s.files.qcomWriteImg.id,confirm:'yes'})));
      logDeep('9008 刷入完成 · '+part,r.log,false,100,true);render();
     }catch(e){logDeep('9008 刷入失败',e.message,true,100,true);render()}
    },true);return
  }
  case 'edlRawProgram':{
   if(!s.files.qcomXml)throw Error('请先选择 rawprogram XML 文件。');
   const phrase='确认9008线刷';
   ask('高危确认 · 9008 XML 线刷',notice('将按所选 rawprogram XML 及同目录镜像批量写入设备。请先做好字库备份！',true)+
    facts([['XML 文件',s.files.qcomXml.info.name]])+`<label class="field">输入「${phrase}」确认执行</label><input id="deepPhrase" autocomplete="off">`,'开始线刷',async()=>{
     if($('#deepPhrase').value!==phrase)throw Error('确认短语不匹配，已取消。');
     try{
      const r=await withDownload('9008 XML 线刷中',()=>rpc('edlRawProgram',qcomPayload({file:s.files.qcomXml.id,confirm:'yes'})));
      logDeep('9008 XML 线刷完成',r.log,false,100,true);render();
     }catch(e){logDeep('9008 XML 线刷失败',e.message,true,100,true);render()}
    },true);return
  }
  case 'edlReset':{
   ask('9008 电源控制',notice('将向 9008 设备发送 '+(b==='Off'?'关机':'重启')+' 指令。'),'确认发送',async()=>{
    try{
     const r=await withDownload('发送 9008 控制指令',()=>rpc('edlReset',qcomPayload({mode:b})));
     logDeep('已发送 9008 '+b,r.log,false,100,true);render();
    }catch(e){logDeep('9008 控制失败',e.message,true,100,true);render()}
   });return
  }
  case 'mtkInfo':{
   try{
    const r=await withDownload('MTK 读取芯片与存储信息',()=>rpc('mtkInfo',mtkPayload()));
    logDeep('MTK 存储信息读取完成',r.log,false,100,true);render();
   }catch(e){logDeep('MTK 读取信息失败',e.message,true,100,true);render()}
   return
  }
  case 'mtkGpt':{
   try{
    const r=await withDownload('MTK 读取设备分区表 (PGPT)',()=>rpc('mtkGpt',mtkPayload()));
    s.mtkParts=r.partitions||[];s.mtkSel=[];
    logDeep('读取 MTK 分区表成功 · 共 '+s.mtkParts.length+' 个分区',r.log,false,100,true);
    render();toast('读取到 '+s.mtkParts.length+' 个分区');
   }catch(e){logDeep('MTK 读取分区表失败',e.message,true,100,true);render()}
   return
  }
  case 'mtkReadParts':{
   if(!s.mtkSel.length)throw Error('请先勾选要回读提取的分区。');
   try{
    const r=await withDownload('MTK 批量回读提取分区',()=>rpc('mtkReadParts',mtkPayload({parts:s.mtkSel.join(',')})));
    s.mtkOut=r;logDeep('MTK 回读完成 · 共 '+r.images.length+' 个镜像',r.log,false,100,true);render();toast('MTK 回读完成');
   }catch(e){logDeep('MTK 回读失败',e.message,true,100,true);render()}
   return
  }
  case 'mtkBackup':{
   ask('MTK 一键字库备份',facts([['通信后端',f.mtkBackend],['跳过大分区',f.mtkSkip||'无（全部）']])+notice('只读备份全部分区（跳过指定大分区），保留 nvram / nvdata / protect 等关键字库分区。'),'开始备份',async()=>{
    try{
     const r=await withDownload('MTK 字库备份中',()=>rpc('mtkBackup',mtkPayload({skip:f.mtkSkip||''})));
     s.mtkOut=r;logDeep('MTK 字库备份完成 · '+r.files.length+' 个文件',r.log,false,100,true);render();toast('MTK 字库备份完成');
    }catch(e){logDeep('MTK 字库备份失败',e.message,true,100,true);render()}
   });return
  }
  case 'mtkReadOffset':{
   try{
    const r=await withDownload('MTK 偏移地址回读',()=>rpc('mtkReadOffset',mtkPayload({address:f.mtkAddr||'',length:f.mtkLen||''})));
    s.mtkOut={dir:r.dir,images:r.file?[r.file]:[]};logDeep('MTK 偏移回读完成',r.log,false,100,true);render();
   }catch(e){logDeep('MTK 偏移回读失败',e.message,true,100,true);render()}
   return
  }
  case 'mtkWritePart':{
   const part=(f.mtkWritePart||'').trim();if(!part||!s.files.mtkWriteImg)throw Error('请填写目标分区名并选择镜像文件。');
   const phrase='写入 '+part;
   ask('高危确认 · MTK 刷入分区',notice('MTK 底层写入将直接覆盖物理分区，请先备份 nvram / nvdata / protect！',true)+
    facts([['目标分区',part],['本地镜像',s.files.mtkWriteImg.info.name],['SHA-256',s.files.mtkWriteImg.info.hash]])+
    `<label class="field">输入「${esc(phrase)}」确认写入</label><input id="deepPhrase" autocomplete="off">`,'确认刷入',async()=>{
     if($('#deepPhrase').value!==phrase)throw Error('确认短语不匹配，已取消。');
     try{
      const r=await withDownload('MTK 刷入 '+part,()=>rpc('mtkWritePart',mtkPayload({part,file:s.files.mtkWriteImg.id,confirm:'yes'})));
      logDeep('MTK 刷入完成 · '+part,r.log,false,100,true);render();
     }catch(e){logDeep('MTK 刷入失败',e.message,true,100,true);render()}
    },true);return
  }
  case 'mtkScatter':{
   if(!s.files.mtkScatter)throw Error('请先选择 MTK Scatter 文件。');
   const phrase='确认MTK线刷';
   ask('高危确认 · MTK Scatter 线刷',notice('将按 Scatter 文件刷入固件，请先完成字库备份并核对机型！',true)+
    facts([['Scatter 文件',s.files.mtkScatter.info.name]])+`<label class="field">输入「${phrase}」确认执行</label><input id="deepPhrase" autocomplete="off">`,'开始线刷',async()=>{
     if($('#deepPhrase').value!==phrase)throw Error('确认短语不匹配，已取消。');
     try{
      const r=await withDownload('MTK Scatter 线刷中',()=>rpc('mtkScatter',mtkPayload({file:s.files.mtkScatter.id,confirm:'yes'})));
      logDeep('MTK Scatter 线刷完成',r.log,false,100,true);render();
     }catch(e){logDeep('MTK Scatter 线刷失败',e.message,true,100,true);render()}
    },true);return
  }
  case 'mtkReboot':{
   ask('MTK 电源控制',notice('将向联发科设备发送 '+(b==='shutdown'?'关机':'重启到 '+b)+' 指令。'),'确认发送',async()=>{
    try{
     const r=await withDownload('发送 MTK 控制指令',()=>rpc('mtkReboot',mtkPayload({mode:b})));
     logDeep('MTK 控制完成 · '+b,r.log,false,100,true);render();
    }catch(e){logDeep('MTK 控制失败',e.message,true,100,true);render()}
   });return
  }
  case 'adbScan':{
   const d=requiredDevice();
   try{
    const r=await job('扫描设备块分区表',()=>rpc('adbShellScan',{serial:d.serial}));
    s.adbParts=r.partitions||[];s.adbRootMode=r.rootMode||'';
    s.adbSel=s.adbParts.filter(x=>x.boot).map(x=>x.name);
    logDeep('ADB Shell 分区扫描成功 · 发现 '+s.adbParts.length+' 个分区 ('+s.adbRootMode+')','',false,100,false);
    render();toast('扫描到 '+s.adbParts.length+' 个分区');
   }catch(e){logDeep('ADB Shell 扫描失败',e.message,true,100,true);render()}
   return
  }
  case 'adbDump':{
   const d=requiredDevice();if(!s.adbSel.length)throw Error('请先勾选要提取的分区。');
   try{
    const r=await withDownload('ADB Shell 流式提取 '+s.adbSel.length+' 个分区',()=>rpc('adbShellDump',{serial:d.serial,parts:s.adbSel.join(',')}));
    s.adbOut=r;logDeep('ADB Shell 提取完成 · '+r.images.length+' 个镜像已保存',r.dir,false,100,true);
    render();toast('提取完成，已生成 SHA-256 清单');
   }catch(e){logDeep('ADB Shell 提取失败',e.message,true,100,true);render()}
   return
  }
 }
}

document.addEventListener('input',e=>{
 const p=e.target.dataset?.deepq;
 if(p){
  if(p==='qcom')s.qcomQuery=e.target.value;
  if(p==='mtk')s.mtkQuery=e.target.value;
  if(p==='adb')s.adbQuery=e.target.value;
  if(s.page==='deep'){const pos=e.target.selectionStart;render();const el=$('#q_'+p);if(el){el.focus();el.setSelectionRange(pos,pos)}}
  return;
 }
 const pq=e.target.dataset?.packq;
 if(pq){
  if(pq==='mtk')s.mtkPackSearch=e.target.value;else s.qcomPackSearch=e.target.value;
  const pos=e.target.selectionStart;
  openConfigModal(pq);
  const el=$('#ps_'+pq);if(el){el.focus();el.setSelectionRange(pos,pos)}
 }
});
document.addEventListener('change',e=>{
 if(e.target.id==='qcomXmlOnlyBox'){s.qcomXmlOnly=e.target.checked;render();return}
 const ps=e.target.dataset?.packsel;
 if(!ps)return;
 const [type,field]=ps.split(':'), val=e.target.value;
 if(type==='mtk'){
  if(field==='brand'){s.mtkBrand=val;s.mtkSeries=''}
  else if(field==='series')s.mtkSeries=val;
 }else{
  if(field==='brand'){s.qcomBrand=val;s.qcomSeries=''}
  else if(field==='series')s.qcomSeries=val;
 }
 openConfigModal(type);
});
