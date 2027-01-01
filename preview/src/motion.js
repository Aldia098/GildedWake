// Independent clocks: visual frames never advance the task or decide the position on the track.
const stageStamp=performance.now();
const framesSeen=new Map();
function still(id,f){
 const key=id+':'+f;
 let page=framesSeen.get(key);
 if(!page){
  page=frameArt(id,f);framesSeen.set(key,page);
  if(framesSeen.size>76)framesSeen.delete(framesSeen.keys().next().value);
 }
 return page
}
function insertScene(id,cls=''){
 if(id==='bird')id=coursePosters[effectiveTrack()%4];
 if(!sceneKeys.includes(id)&&!coursePosters.includes(id))throw Error('Missing stage '+id);
 return `<canvas width="160" height="112" class="vignette ${cls}" data-feature="${id}" aria-hidden="true"></canvas>`;
}
function displayPicture(id,title,note='',insert=''){
 return `<aside class="play-poster"><div class="frame-bed">${insertScene(id)}</div><div class="artCaption"><b>${title}</b><span>${note}</span></div><div class="print-slot">${insert}</div>${posterSky()}</aside>`
}
function sheet(id,title,note,settings,insert=''){
 return '<div class="game-sheet">'+displayPicture(id,title,note,insert)+'<div class="sheet-items">'+settings+'</div></div>'
}
function activePanel(){
 if(!s.run)return null;
 const r=s.run;
 if(r.game)return [r.game.art,r.game.name,r.game.step];
 if(r.phase==='gate'){let name=r.route[r.turn%r.route.length];return [gatesArt[gateNames.indexOf(name)]||'gate',name,'机遇任务']}
 if(r.phase==='filler')return [miniArt[r.filler.game],miniNames[r.filler.game],'空档项目'];
 if(r.kind==='raise')return ['egg','赛鸟培养',r.phase==='wait'?'雏鸟成长中':'弯枝牧场'];
 return ['gate','演出广场','巡回安排']
}
function mapOverlay(wide,f){
 const {c,b,star,g}=inkGrid(wide?584:400,wide?200:280);
 const party=wide?[[24,19,14,0],[387,21,18,7],[420,32,10,10],[190,17,13,14],[551,17,11,4]]:[[51,13,12,2],[362,21,17,10],[120,26,9,17]];
 const colors=['#ffbc5b','#6be4d1','#fa7375','#efb9e2','#8ccef7'];
 for(const [x,y,r,offset]of party){
  let k=(f+offset)%24;
  if(k<4){b(x,y+(4-k)*3,1,3,'#ffecb6');continue}
  k-=4;if(k>16)continue;
  const color=colors[party.findIndex(q=>q[0]===x)];
  for(let j=0;j<14;j++){
   let a=j*Math.PI/7,dx=Math.cos(a),dy=Math.sin(a),dist=r*(1-(1-k/17)**2)*(j%2?.82:1),fall=k*k/42;
   const h=Math.max(.15,(14-k)/14);g.globalAlpha=k<11?1:h*2;
   for(let m=0;m<Math.min(dist,1+5*h);m++){
    if(m===3)continue;
    b(x+(dist-m)*dx,y+(dist-m)*dy+fall,1,1,m===0?'#fff3c7':color)
   }
  }
  if(k<4)star(x,y,'#ffe5ad',3);
  g.globalAlpha=1
 }
 const twinkles=wide?[[26,96],[141,68],[240,134],[272,66],[388,55],[456,149],[571,99],[103,8],[289,12],[209,123],[509,125]]:[[20,183],[141,179],[316,100],[382,205],[232,245],[166,45],[262,84],[98,110],[22,234],[334,222],[62,200],[217,8],[189,88],[346,16],[33,126]];
 for(let i=0;i<twinkles.length;i++){let [u,v]=twinkles[i],q=(i*7+f)%24;if(q<6)star(u,v,q===3?'#fffde5':'#ffdda2',4-Math.abs(3-q));else if(q<=12)b(u,v,1,1,'#d79d68')}
 // Tiny stadium runners, moving midway lights and ascending entry bulbs.
 for(let j=0;j<3;j++){
  const a=(f-j*1.3)*Math.PI/12,u=(wide?84:73)+Math.cos(a)*(47-j*2),v=56+Math.sin(a)*(14-j);
  b(u-1,v-1,3,2,'#1a1233');b(u-1,v-2,2,2,['#fff19c','#72ecca','#fd8876'][j]);b(u-(Math.sin(a)>0?1:0),v-3,1,1,'#fff1c2')
 }
 const [cx,cy]=wide?[179,127]:[106,214];
 for(let i=0;i<6;i++){if((i+Math.floor(f/2))%6===0)star(cx-40+16*i,cy,'#fff1ab',2)}
 const booth=wide?[293,103]:[182,124];
 for(let i=0;i<8;i++){let a=i*Math.PI/4+f*Math.PI/12;b(booth[0]+27*Math.cos(a),booth[1]+7*Math.sin(a),1,1,i%2?'#fce87c':'#ffbed2')}
 return c
}
const roadLimit=v=>Math.max(0,Math.min(100,Number.isFinite(v)?v:0));
function sceneTime(r){
 return r?.phase==='race'?roadLimit(r.elapsed*100/r.duration):0
}
function runnerPose(f,move,wake=true){
 const {c,g,b,o}=inkGrid(78,58);
 o(41,53,21,2,'#150e26');o(42,53,14,1,'#25162b');
 if(move&&wake)for(let j=0;j<9;j++){
  let n=(f+5*j)%12,px=30-2*n,py=52-Math.round(.28*n)-j%4;
  b(px,py,1+(11-n)%3,1,n<4?'#f8ba65':n<9?'#b67358':'#75445a');
  if(n<6)b(px+5,py+1,2,1,'#db9268')
 }
 g.drawImage(raceSprite(f,move,true),11,2);
 return c
}
const poses=new Map();
function raceSky(host,now,calm,force){
 const course=Number(host.dataset.course),index=calm?0:Math.floor(now/92)%24;
 const w=host.clientWidth,h=host.clientHeight;
 const flagH=host.classList.contains('region-detail')?Math.min(h,Math.round(w*.36)):h;
 const skyW=Math.max(w,Math.round(h*480/58)),flagW=Math.round(flagH*poleWidth/58);
 const left=Math.min(Math.round(.944*w-flagW*poleCenter/poleWidth),w-flagW-2);
 const dim=w+'-'+h+'-'+course;
 if(host.dataset.layout!==dim){
  host.style.setProperty('--sky-width',skyW+'px');
  host.style.setProperty('--marker',coursePalette[course][3]);
  host.style.setProperty('--sky-origin',Math.round((w-skyW)*courseAnchor[course]/480)+'px');
  host.style.setProperty('--flag-width',flagW+'px');host.style.setProperty('--flag-x',left+'px');
  host.style.setProperty('--flag-height',flagH+'px');host.style.setProperty('--flag-top',Math.round((h-flagH)*46/58)+'px');
  host.style.setProperty('--race-center',Math.round(left/2+flagW*poleCenter/poleWidth)+'px');
  host.dataset.layout=dim
 }
 for(const [cls,name,draw]of [['draft','draft'+course,()=>courseAtmosphere(course,index)],['finish-banner','finish-flag'+course,()=>courseFlag(course,index,true)],['start-banner','start-flag'+course,()=>courseFlag(course,index,false)]]){
  const el=host.querySelector('.'+cls),id=name+'-'+index;
  if(!el||(!force&&el.dataset.frame===id))continue;
  const pic=assetCache[id]??=draw(),ctx=el.getContext('2d');
  ctx.clearRect(0,0,el.width,el.height);ctx.drawImage(pic,0,0);el.dataset.frame=id
 }
 return [left+flagW*poleCenter/poleWidth,flagW]
}
// Keep the tail clear of the start pennant and bring the breast to the finish post.
function coursePosition(width,size,progress,pole,flagWidth){
 const end=Math.floor(Math.min(pole-.63*size,width-size*74/78-2));
 const start=Math.min(end,Math.round(Math.max(width*.018,flagWidth*35/poleWidth-size*.14)));
 return start+Math.round((end-start)*roadLimit(progress)/100)
}
function displayRace(host,reading,now,running,calm,force){
 const art=host.querySelector('.runner');
 if(!art)return;
 const percent=roadLimit(reading),face=host.querySelector('.distance'),line=host.querySelector('.rail i');
 const moving=running&&percent<100;
 const index=calm?(moving?11:0):Math.floor(now/(moving?53:204))%12;
 const tag=index+':'+moving+':'+calm;
 let pose=poses.get(tag);
 if(!pose){pose=runnerPose(index,moving,!calm);poses.set(tag,pose)}
 if(force||art.dataset.pose!==tag){
  const ctx=art.getContext('2d');ctx.clearRect(0,0,78,58);ctx.drawImage(pose,0,0);art.dataset.pose=tag
 }
 const [pole,flagWidth]=raceSky(host,now,calm,force);
 const x=coursePosition(host.clientWidth,art.clientWidth,percent,pole,flagWidth);
 if(art.dataset.x!==String(x)){art.style.left=x+'px';art.dataset.x=String(x)}
 host.dataset.progress=percent.toFixed(2);host.classList.toggle('finished',percent>=100);
 if(line)line.style.width=percent+'%';
 if(face&&running){const label=Math.floor(percent)+'%';if(face.textContent!==label)face.textContent=label}
 if(!calm&&moving)host.style.setProperty('--stride',(-Math.round(percent*1.6)%16)+'px')
}
function animateGuide(force=false,at=performance.now()){
 if(closed||document.hidden)return;
 if(minimized){updateRibbon(at,force);return}
 const fixed=s.calm;
 const paused=s.run?.paused||s.run?.phase==='leapHold'||s.run?.phase==='rescueHold';
 const clock=paused?(s.run.frozenClock??0):at-stageStamp;
 if(!force&&(popup||paused)){
  if(popup==='stats'&&!s.run?.paused)refreshMeters(clock,fixed);
  return
 }
 refreshMeters(clock,fixed,force);
 paintPosterSky(clock,fixed);
 const pose=fixed?0:Math.floor(clock/92)%24;
 if(!s.page)districtPreview();
 for(const el of document.querySelectorAll('.vignette,.park-lights')){
  const frame=rescueFrame(el.dataset.feature,pose,fixed);
  if(el.dataset.frame===String(frame)&&!force)continue;
  const rect=el.getBoundingClientRect();
  if(!rect.width||!rect.height||rect.bottom<0||rect.top>innerHeight)continue;
  let pic;
  if(el.dataset.feature)pic=still(el.dataset.feature,frame);
  else{
   const key='mapglow'+el.width+'-'+frame;
   if(!assetCache[key])assetCache[key]=mapOverlay(el.width===584,frame);
   pic=assetCache[key]
  }
  const ctx=el.getContext('2d');ctx.clearRect(0,0,el.width,el.height);ctx.drawImage(pic,0,0);
  el.dataset.frame=String(frame);
 }
 for(const box of document.querySelectorAll('.race-strip')){
  const active=raceActive();
  displayRace(box,sceneTime(s.run),clock,active,fixed,force)
 }
}
function sceneRoad(full=true){
 const a=effectiveTrack();
 const k=raceActive()?sceneTime(s.run):0;
 return `<div class="race-strip ${full?'scene map-road':'region-detail'}" data-progress="${k}" data-course="${a%4}">
  <img class="land" src="${panorama(a)}" alt=""><canvas class="draft" width="480" height="58" aria-hidden="true"></canvas><div class="stride-marks"></div><canvas class="start-banner" width="${poleWidth}" height="58" aria-hidden="true"></canvas><canvas class="finish-banner" width="${poleWidth}" height="58" aria-hidden="true"></canvas><canvas class="runner" width="78" height="58" aria-hidden="true"></canvas>
  ${full?`<div class="rail"><i style="width:${k}%"></i></div><span class="track">${raceName()}</span>
  <span class="distance">${raceActive()?Math.floor(k)+'%':s.run?.phase==='queue'?'等待起跑':a>=4?'无报酬':a%4===3?'随机匹配':'起点'}</span>`:''}</div>`;
}
window.addEventListener('resize',()=>animateGuide(true));
