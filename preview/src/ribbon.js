// Presentation only. The compact and full views share one session, clock and ledger.
function ribbonInfo(){
 const r=s.run;
 if(!r)return {id:'home',name:wake.zh,detail:'空闲',read:'',p:null};
 const k=r.phase,raw=Math.min(1,Math.max(0,r.elapsed/r.duration)),remaining=Math.max(0,Math.ceil(r.duration-r.elapsed));
 const a={id:'gate',name:'自动机遇任务',detail:r.label,read:'',p:raw};
 const game=i=>{a.id=miniArt[i];a.name=miniNames[i]};
 const gate=i=>{a.id=gatesArt[i]||'gate';a.name=gateNames[i]||'机遇巡回'};
 if(k==='race'||k==='queue'){
  a.id='bird';a.name='陆行鸟竞赛';a.detail=raceName();a.track=effectiveTrack()%4;
  a.racing=k==='race';a.p=sceneTime(r)/100;
  if(a.racing){
   const {rank,energy}=raceReadout();
   a.read=Math.floor(sceneTime(r))+'%';a.rank=rank;a.energy=energy;a.finished=sceneTime(r)>=100;
   if(a.finished)a.detail='已冲线 · '+a.detail
  }else a.read='排队中'
 }else if(inRescue(r)){
  const k0=k==='rescueHold'?r.resumePoint[0]:k;
  const {n,done}=rescueCount(r,k0);
  a.id=r.rescue.scene;a.name=gateNames[4];a.detail=r.rescue.name+' · '+r.label;
  a.read=done+' / '+n+' 跳';a.watch=k0==='rescueWatch';a.p=done/n;
  let h=Math.floor(n/2);
  a.path=k0==='rescueClimb'?h*raw/n:k0==='rescueLast'?(h+(n-h)*raw)/n:k0==='rescueFall'?(1-raw)*h/n:a.p;
  a.won=k0==='rescueResult'
 }else if(inLeap(r)){
  a.id='leap';a.name=gateNames[3];a.detail=r.label;
  const ratio=leapRatio(r),n=r.leap.jumps,taken=leapTaken(r,ratio);
  a.p=ratio;a.path=ratio;a.read=Math.floor(n*ratio)+' / '+n+' 跳';a.extra='奖牌 '+taken+' / 10';a.won=k==='leapResult'||k==='leapReview'
 }else if(r.game){
  a.id=r.game.art;a.name=r.page===6?['九宫幻卡','集卡之旅','公开赛','幻卡对战室大赛'][r.triad]:r.game.name;
  a.detail=k==='mini'?r.game.detail:k==='break'?'局间休息':'准备下一局';
  a.read=k==='mini'?(r.game.continuous?'第 '+(r.done+1):r.game.wins?r.wins+' / '+r.game.n:r.done+1+' / '+r.game.n)+' '+(r.game.wins?'胜':r.game.unit):remaining+(k==='break'?' 分钟':' 秒')
 }else if(k==='gate'||k==='filler'){
  if(k==='gate')gate(gateNames.indexOf(r.route[r.turn%r.route.length]));else game(r.filler.game);
  a.detail=k==='gate'?'机遇巡回':'巡回空档';a.read=remaining+' 秒'
 }else if(k==='wait'){
  a.id='egg';a.name='雏鸟成长';a.detail='等待领鸟';a.read=remaining+' 分钟';
  if(s.wait){
   const current=waitActivity(r);
   if(current.gate!=null)gate(current.gate);
   if(current.game!=null)game(current.game);
   a.detail='雏鸟成长 · '+(current.game!=null?'巡回空档':current.gate!=null?'机遇巡回':'等待下场');
   a.read='领鸟 '+remaining+' 分钟';
   a.path=(r.elapsed%7)/Math.min(7,r.duration-7*Math.floor(r.elapsed/7)||7)
  }
 }else if(r.kind==='raise'){
  a.id=k==='train'?'train':'egg';a.name=k==='train'?'赛鸟训练':'赛鸟培养';a.read=remaining+' 秒'
 }else a.read=remaining+' 秒';
 if(a.id==='bird'&&!a.racing&&k!=='queue'){a.track=effectiveTrack()%4;a.path??=raw;a.racing=true}
 if(a.id==='leap'||a.id==='rescue'||a.id==='colossus')a.path??=raw;
 a.paused=r.paused||k==='rescueHold'||leapWaiting(r);
 if(r.paused)a.detail='已暂停';
 if(a.paused&&!r.paused)a.detail=r.label;
 return a
}
function ribbonAssets(){
 const frames={};
 for(const j of new Set([...Object.values(ribbonLand),26,27])){
  frames['land'+j]={frames:1,paint:()=>ribbonWorld(j)};
  const light=sceneLightKey(j);
  if(light.startsWith('light'))frames[light]={frames:24,paint:f=>lightPlate(j,f)}
 }
 for(let j=0;j<3;j++){
  frames['rail'+j]={frames:1,paint:()=>ribbonRail(j,false)};
  frames['island'+j]={frames:24,paint:f=>ribbonIsland(j,f)}
 }
 frames.jamb={frames:1,paint:caseJamb};
 frames.phonograph={frames:1,paint:()=>terraceProp(false)};
 frames.pipes={frames:1,paint:()=>terraceProp(true)};
 frames.target={frames:24,paint:bonusPlate};
 frames.floor={frames:1,paint:()=>ribbonRail(0,true)};
 for(let [key,paint] of Object.entries({sky:f=>ribbonAir(f,false),night:f=>ribbonAir(f,true),
  pop:ribbonFinish,dust:ribbonSpeed,walker:ribbonTraveller})){
  frames[key]={frames:24,paint}
 }
 frames.bower={frames:24,paint:f=>oakBower(f)};
 frames['bower-short']={frames:24,paint:f=>oakBower(f,true)};
 frames.lodge={frames:24,paint:f=>woodcutterCabin(f,false)};
 frames.hut={frames:24,paint:f=>woodcutterCabin(f,true)};
 for(const id of ribbonActs){
  frames[id]={frames:24,paint:f=>ribbonAct(id,f)};
  if(ribbonLand[id]===8)continue;
  // Interleaved poses double the temporal resolution without changing the
  // native 6 × 4 sheet format or the timing of the race and route animations.
  frames['half-'+id]={frames:24,paint:f=>ribbonAct(id,f+.5)};
  frames['fit-'+id]={frames:24,paint:f=>ribbonAct(id,f,true)};
  frames['fit-half-'+id]={frames:24,paint:f=>ribbonAct(id,f+.5,true)};
 }
 return frames
}
const ribbonAtlas=ribbonAssets(),ribbonCache=new Map();
function ribbonTile(key,index){
 const name=key+'-'+index;
 let part=ribbonCache.get(name);
 if(!part){
  if(key==='runner')part=runnerPose(index%12,index<12);
  else if(key.startsWith('road'))part=courseBackdrop(Number(key.slice(4)));
  else if(/^(start|finish)-flag\d$/.test(key))part=courseFlag(Number(key.at(-1)),index,key.startsWith('finish'));
  else if(key.startsWith('breeze'))part=courseAtmosphere(Number(key.slice(6)),index);
  else part=ribbonAtlas[key].paint(index);
  if(ribbonCache.size>=168)ribbonCache.delete(ribbonCache.keys().next().value);
  ribbonCache.set(name,part)
 }
 return part
}
function stagePlate(id,w=480){
 return ribbonTile('land'+stageLand(id,w),0)
}
function paintRibbon(canvas,a,ms,fixed=false,force=false,layer='all'){
 const w=canvas.width,f=fixed?0:Math.floor(ms/92)%24,race=a.id==='bird',land=race?a.track:ribbonLand[a.id];
 const pos=a.path??a.p??0,moving=race&&a.racing&&pos<1;
 const stride=moving?(fixed?11:Math.floor(ms/53)%12):12+(fixed?0:Math.floor(ms/204)%12);
 const end=race&&pos>=1;
 const half=!fixed&&!race&&land!==8&&ribbonActs.includes(a.id)&&Math.floor(ms/46)%2===1;
 const key=[a.id,land,w,f,half,layer,Math.round(pos*w*2),a.watch,a.won,fixed,race?stride:''].join('.');
 if(!force&&key===canvas.dataset.frame)return;
 canvas.dataset.frame=key;
 const ctx=canvas.getContext('2d');ctx.imageSmoothingEnabled=false;
 function draw(name,frame,x,y,width,height){
  const img=ribbonTile(name,frame);
  ctx.drawImage(img,Math.round(x),Math.round(y),width||img.width,height||img.height)
 }
 const sx=Math.round((w-480)*(race?courseAnchor[land]/480:.5));
 if(layer==='front')ctx.clearRect(0,0,w,64);
 else if(race){
  draw('road'+land,0,sx,0,480,64);
  draw('breeze'+land,f,sx,0,480,64)
 }else{
  ctx.drawImage(stagePlate(a.id,w),sx,0);
  draw(sceneLightKey(stageLand(a.id,w)),f,sx,0);
  if(a.id==='axe')drawClearing(draw,w,f);
  if(a.id==='keys'&&w>=388){
   const margin=Math.min(8,Math.floor((w-380)/4));
   draw('phonograph',0,margin,10);draw('pipes',0,w-48-margin,10)
  }
 }
 canvas.dataset.scene=a.id;
 // Reuse the same train geometry for layer inspection. The packed native
 // window can draw both moving planes as a single texture.
 if(a.id==='home'&&layer!=='all'){
  const fit=w<336;
  ctx.drawImage(panoramaFrame('home',f+(half?.5:0),fit,atelier,layer),fit?sx+72:sx,0);
  return
 }
 if(layer==='back')return;
 if(race){
  if(land!==3)for(let x=-Math.round((fixed?0:pos*624)%240);x<w;x+=240)draw('rail'+land,0,x,0);
  for(let x=-Math.round((fixed?0:pos*1440)%240);x<w;x+=240)draw('floor',0,x,0);
  draw('start-flag'+land,f,0,0,40,64);draw('finish-flag'+land,f,w-40,0,40,64);
  const x=coursePosition(w,78,pos*100,w-40+40*poleCenter/poleWidth,40);
  if(moving&&!fixed&&pos>.58)draw('dust',stride,x-52,0);
  draw('runner',stride,x,2);
  if(end&&!fixed)draw('pop',f,w-180,0);
  canvas.dataset.bird=x;canvas.dataset.pose=stride;canvas.dataset.course=land
 }else if(a.id==='leap'||a.id==='rescue'||a.id==='colossus'){
  ribbonTraverse(draw,w,a.id==='leap'?0:a.id==='rescue'?1:2,pos,f,a.watch,fixed);
  if(a.won&&!fixed)draw('pop',f,w-180,0)
 }else if(land===8)draw(a.id,f,(w-160)/2,0);
 else draw((w<336?'fit-':'')+(half?'half-':'')+a.id,f,w<336?sx+72:sx,0);
 if(a.id==='air')drawBonusPlates(draw,w,f);
 if(a.id==='claw'){draw('jamb',0,0,0);draw('jamb',0,w-8,0)}
}
const miniButton=(restore=false)=>btn('<i aria-hidden="true"></i>',restore?'restore':'minimize','window-key '+(restore?'return-key':'fold-key'),restore?'title="还原窗口" aria-label="还原窗口"':'title="最小化为任务小窗" aria-label="最小化"');
const miniBox=document.createElement('aside');
miniBox.id='ribbon';miniBox.hidden=true;miniBox.setAttribute('aria-label','任务小窗');
miniBox.innerHTML='<div class="ribbon-title"><img width="30" height="30" alt=""><b></b><span class="ribbon-detail"></span><span class="ribbon-flex"></span><small>离线预览</small><span class="ribbon-extra"></span><span class="ribbon-rank"></span><span class="ribbon-stamina"><i></i><strong></strong></span><output></output><span class="ribbon-balance"></span>'+miniButton(true)+closeKey()+'</div>'+
 '<canvas height="64" width="480" aria-hidden="true"></canvas><div class="ribbon-line" role="progressbar" aria-label="当前进度" aria-valuemin="0" aria-valuemax="100"><i></i><b></b></div>'+
 '<span class="ribbon-grip" role="slider" tabindex="0" aria-label="调整小窗宽度" aria-valuemin="280" aria-valuemax="976" aria-valuenow="976" title="拖动调整大小"></span>';
miniBox.querySelector('img').src=mark();
document.body.append(miniBox);
const miniAt=q=>miniBox.querySelector(q),miniCanvas=miniAt('canvas');
let lastMiniKey='',miniScroll=0,miniPoint=null,miniGrab=null,miniFreeze=0,miniSize=976;
const miniGrip=miniAt('.ribbon-grip');
function sizeRibbon(value){
 miniSize=Math.max(280,Math.min(976,innerWidth-16,Math.round(value)));
 miniBox.style.setProperty('--ribbon-size',miniSize+'px');moveRibbon();updateRibbon(performance.now(),true)
}
function moveRibbon(){
 const box=miniBox.getBoundingClientRect(),left=miniPoint?.x??(innerWidth-box.width)/2,top=miniPoint?.y??Math.max(12,innerHeight*.06);
 miniBox.style.left=Math.max(0,Math.min(Math.floor(innerWidth-box.width),Math.round(left)))+'px';
 miniBox.style.top=Math.max(0,Math.min(Math.floor(innerHeight-box.height),Math.round(top)))+'px';
 const w=Math.max(176,Math.min(480,Math.round(miniCanvas.clientWidth/miniCanvas.clientHeight*64)));
 miniGrip.setAttribute('aria-valuenow',String(Math.max(280,Math.round(box.width))));
 miniGrip.setAttribute('aria-valuemax',String(Math.max(280,Math.min(976,innerWidth-16))));
 if(w!==miniCanvas.width){miniCanvas.width=w;miniCanvas.dataset.frame=''}
}
function miniToggle(on){
 if(closed||minimized===on||popup)return;
 minimized=on;
 if(on)miniScroll=$('#window-content').scrollTop;
 miniBox.hidden=!on;document.body.classList.toggle('window-small',on);
 $('#app').inert=on;
 if(on){
  $('#toast').hidden=true;moveRibbon();updateRibbon(performance.now(),true);
  miniAt('.return-key').focus({preventScroll:true})
 }else{
  miniGrab=null;draw();$('#window-content').scrollTop=miniScroll;
  $('#mast .fold-key')?.focus({preventScroll:true})
 }
}
function updateRibbon(at,force=false){
 if(!minimized||document.hidden)return;
 const a=ribbonInfo(),tiny=Math.min(miniSize,innerWidth-16)<=329;
 const tag=[a.id,a.name,a.detail,a.read,a.rank,a.energy,a.extra,a.paused,a.finished,a.won,s.mgp,tiny].join('|');
 if(tag!==lastMiniKey||force){
  const icon=miniAt('img');
  if(a.id!==icon.dataset.scene){icon.dataset.scene=a.id;icon.src=a.id==='home'?mark():sprite(a.id==='train'?'egg':a.id==='colossus'?'rescue':a.id)}
  const shortName=tiny&&({leap:'跳跳乐',rescue:'营救',colossus:'营救',gate:'巡回',bird:'竞赛'})[a.id];
  miniAt('b').textContent=shortName||a.name;miniAt('b').title=shortName?a.name:'';
  miniAt('.ribbon-detail').textContent=a.detail;
  miniAt('.ribbon-extra').textContent=a.extra||'';
  miniAt('.ribbon-rank').textContent=a.rank?'第 '+a.rank+' 名':'';
  miniAt('.ribbon-stamina').hidden=a.energy==null;
  miniAt('strong').textContent=a.energy!=null?a.energy+'%':'';
  miniAt('.ribbon-stamina').classList.toggle('low',a.energy<=15);
  miniAt('output').textContent=a.read;
  miniAt('.ribbon-balance').textContent=number(s.mgp)+' 金碟币';
  miniBox.dataset.task=a.id;miniBox.classList.toggle('is-finished',!!a.finished||!!a.won);
  miniBox.classList.toggle('is-paused',!!a.paused);
  miniBox.classList.toggle('on-track',!!a.rank);
  miniAt('.ribbon-line').setAttribute('aria-label',a.id==='bird'?'赛程':'当前进度');
  lastMiniKey=tag
 }
 const percent=(a.p??0)*100,bar=miniAt('.ribbon-line');
 if(a.p==null){bar.removeAttribute('aria-valuenow');bar.classList.add('quiet')}
 else{bar.classList.remove('quiet');bar.setAttribute('aria-valuenow',String(Math.floor(percent)))}
 bar.style.setProperty('--done',percent+'%');
 miniBox.dataset.progress=percent.toFixed(3);
 if(!a.paused)miniFreeze=at-stageStamp;
 paintRibbon(miniCanvas,a,a.paused?(s.run?.frozenClock??miniFreeze):miniFreeze,s.calm,force)
}
miniBox.addEventListener('pointerdown',ev=>{
 if(ev.button!==0||ev.target.closest('button'))return;
 const {x,y,width}=miniBox.getBoundingClientRect();
 const resize=ev.target===miniGrip;
 miniGrab={dx:ev.clientX-x,dy:ev.clientY-y,id:ev.pointerId,from:ev.clientX,width,resize};
 if(resize)miniPoint={x,y};
 miniBox.setPointerCapture(ev.pointerId)
});
miniBox.addEventListener('pointermove',ev=>{
 if(miniGrab?.id!==ev.pointerId)return;
 if(miniGrab.resize){sizeRibbon(miniGrab.width+ev.clientX-miniGrab.from);return}
 miniPoint={x:ev.clientX-miniGrab.dx,y:ev.clientY-miniGrab.dy};moveRibbon()
});
miniBox.addEventListener('lostpointercapture',()=>miniGrab=null);
miniBox.addEventListener('dblclick',ev=>{if(!ev.target.closest('button,.ribbon-grip'))miniToggle(false)});
miniGrip.addEventListener('keydown',ev=>{
 const now=miniBox.getBoundingClientRect().width,
  width={ArrowLeft:now-32,ArrowRight:now+32,Home:280,End:976}[ev.key];
 if(width!=null){ev.preventDefault();ev.stopPropagation();sizeRibbon(width)}
});
window.addEventListener('resize',()=>{if(minimized){moveRibbon();updateRibbon(performance.now(),true)}});
document.addEventListener('keydown',ev=>{
 if(!minimized||ev.defaultPrevented)return;
 if(ev.key==='Escape'){ev.preventDefault();miniToggle(false)}
});
