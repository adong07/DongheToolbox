'use strict';
// The desktop helper is built from procedural 3D geometry, independent of device commands.
window.mountSprout=(()=>{
 let host,view,scene,camera,body,head,light,eyeA,eyeB,hand,smile,rot=-.32,aim=0,tilt=0,drag=false,down=0,base=0,wave=0,spin=0,time=0,moved=false;
 let lastDevice='',paused=false,failed=false;
 function create(){
  const T=window.THREE;
  view=new T.WebGLRenderer({alpha:true,antialias:true,powerPreference:'low-power'});
  view.setPixelRatio(Math.min(2,window.devicePixelRatio||1));
  view.setSize(164,164,false);scene=new T.Scene();
  camera=new T.OrthographicCamera(-2.05,2.05,2.05,-2.05,.1,40);camera.position.set(0,.42,9);camera.lookAt(0,0,0);
  const g=(parent,x=0,y=0,z=0)=>{let group=new T.Group();parent.add(group);group.position.set(x,y,z);return group};
  const mat=(color,r=.4,m=.04)=>new T.MeshStandardMaterial({color,metalness:m,roughness:r});
  const ivory=mat(0xfffdf0,.29),jade=mat(0x0eab95,.32,.13),glass=mat(0x142d3b,.21,.16),edge=mat(0x18615e),amber=mat(0xffb550),rose=mat(0xff9190),leaf=mat(0x9ddd73);
  const glow=new T.MeshBasicMaterial({color:0x78ffe1}),white=new T.MeshBasicMaterial({color:0xffffff});
  const sphere=new T.SphereGeometry(1,40,28);
  function mesh(p,geo,material,x,y,z,w,h,l){
   const o=new T.Mesh(geo,material);p.add(o);o.position.set(x,y,z);o.scale.set(w,h,l);return o
  }
  const ball=(p,color,x,y,z,w,h=w,l=w)=>mesh(p,sphere,color,x,y,z,w,h,l);
  const tube=(p,color,points,size)=>mesh(p,new T.TubeGeometry(new T.CatmullRomCurve3(points.map(x=>new T.Vector3(...x))),20,size,9,false),color,0,0,0,1,1,1);
  const shell=sphere.clone(),pos=shell.attributes.position;
  const round=x=>Math.sign(x)*Math.pow(Math.abs(x),.72);
  for(let i=0;i<pos.count;i++)pos.setXYZ(i,round(pos.getX(i)),round(pos.getY(i)),round(pos.getZ(i)));shell.computeVertexNormals();
  body=g(scene);head=g(body,0,.36,0);
  mesh(head,shell,ivory,0,0,0,1.13,.84,.81);
  mesh(head,shell,edge,0,-.02,.46,1.03,.693,.46);
  mesh(head,shell,glass,0,-.02,.52,.985,.643,.46);
  for(let k of [-1,1]){
   const ear=g(head,.67*k,.62,-.01);ear.rotation.z=-k*.32;
   const tri=new T.ConeGeometry(.357,.66,16,1);mesh(ear,tri,ivory,0,.17,0,1,1,.79);
   mesh(ear,tri,jade,0,.14,.13,.7,.72,.45);
   ball(head,jade,1.075*k,-.03,.03,.195,.39,.37);
   ball(head,amber,1.22*k,-.03,.03,.082,.197,.206);
   const eye=ball(head,glow,k*.383,.056,.967,.086,.176,.034);
   if(k===1)eyeA=eye;else eyeB=eye;
   ball(head,rose,k*.584,-.167,.919,.115,.048,.036);
   ball(body,ivory,k*.296,-1.186,.105,.242,.256,.31);
   ball(body,jade,k*.296,-1.31,.14,.239,.15,.306);
   const arm=g(body,k*.56,-.568,0);arm.rotation.z=k*.45;
   ball(arm,edge,0,-.04,0,.19,.24,.21);ball(arm,ivory,0,-.29,.02,.209,.313,.22);
   ball(arm,jade,0,-.49,.049,.177,.16,.17);if(k===1)hand=arm;
  }
  smile=tube(head,glow,[[-.135,-.132,.985],[0,-.203,.989],[.135,-.132,.985]],.031);
  tube(head,jade,[[0,.74,0],[.02,1.02,0],[-.08,1.12,0]],.043);
  ball(head,leaf,-.176,1.118,.025,.25,.10,.11).rotation.z=-.41;
  ball(head,jade,.155,1.169,.015,.245,.114,.095).rotation.z=.48;
  ball(body,ivory,0,-.73,0,.65,.606,.524);ball(body,jade,0,-.41,0,.665,.185,.526);
  ball(body,amber,-.19,-.5,.41,.16,.14,.12);
  ball(body,edge,0,-.813,.494,.23,.17,.051);
  light=ball(body,glow,0,-.8,.549,.092,.074,.035);
  ball(head,white,-.595,.411,.832,.088,.028,.045).rotation.z=.47;
  scene.add(new T.HemisphereLight(0xfff8e8,0xa6e8f1,2.05));
  for(const [x,y,z,color,p] of [[-4,6,4,0xfff4df,2.1],[2,3,-3,0xbaf7fb,3.1],[5,0,3,0xd4e6ff,.62]]){
   let sun=new T.DirectionalLight(color,p);sun.position.set(x,y,z);scene.add(sun)
  }
  view.domElement.setAttribute('aria-hidden','true');
  function frame(ms){
   requestAnimationFrame(frame);
   if(!host?.isConnected||document.hidden||ms-time<32)return;
   const t=ms*.001,dt=Math.min((ms-time)/1000,.09);time=ms;
   const k=Math.min(1,dt*9);
   if(!drag&&Math.abs(spin)>.001){const step=spin*Math.min(dt*5,.3);rot+=step;spin-=step}
   wave=Math.max(0,wave-dt);
   const gesture=Math.min(1,wave*6,(1.7-wave)*6);
   hand.rotation.z=.42+gesture*(2.1+.36*Math.sin(t*18));
   if(!drag){aim*=.969;tilt*=.969}
   head.rotation.y+=(aim-head.rotation.y)*k;head.rotation.x+=(tilt-head.rotation.x)*k;
   head.rotation.z=.058*Math.sin(t*1.63)+.15*gesture;
   const blink=(t%4.1)>.14?1:Math.max(.085,Math.abs(t%4.1-.07)/.07);
   eyeA.scale.y=eyeB.scale.y=.176*blink;
   body.rotation.y=rot+.088*Math.sin(t*1.8);body.position.y=-.045+.065*Math.sin(t*2.45)+.095*gesture;
   view.render(scene,camera);
  }
  requestAnimationFrame(frame)
 }
 function waveNow(){wave=1.7;spin=2*Math.PI;if(host)host.dispatchEvent(new CustomEvent('sprout'))}
 return (el,device,onTap)=>{
  if(!el)return;host=el;
  try{if(!view&&!failed)create()}catch{failed=true}
  if(failed){host.textContent='🌱';host.onclick=onTap;return}
  host.appendChild(view.domElement);host.addEventListener('sprout',onTap);
  if(lastDevice!==device){lastDevice=device;wave=1.7}
  host.onpointerdown=e=>{drag=true;moved=false;base=rot;down=e.clientX;host.setPointerCapture(e.pointerId)};
  host.onpointermove=e=>{const b=host.getBoundingClientRect();aim=(e.clientX-b.left-b.width/2)*.007;tilt=(e.clientY-b.top-b.height/2)*.004;
   if(drag){moved=moved||Math.abs(e.clientX-down)>4;spin=0;rot=base+(e.clientX-down)*.026}};
  host.onpointerup=e=>{drag=false;if(!moved)waveNow()};
  host.onpointercancel=()=>drag=false;
  host.onkeydown=e=>{if(e.key==='Enter'||e.key===' '){e.preventDefault();waveNow()}};
 };
})();
