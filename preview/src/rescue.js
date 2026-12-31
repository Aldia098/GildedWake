// Offline examples for the two rescue towers. The game controller reads the live director.
const rescueMaps=[
 {name:'科瑞尔山',place:'圆形广场',scene:'rescue',jumps:7},
 {name:'巨人柱',place:'奇妙广场',scene:'colossus',jumps:11}
];
const inRescue=r=>!!r?.phase?.startsWith('rescue');
const canTakeRescue=r=>['rescueClimb','rescueWatch','rescueLast'].includes(r?.phase);
const rescueTitle=m=>m.name+' · '+m.place;
function rescueView(settings){
 const m=rescueMaps[s.rescueMap],n=upcoming().indexOf(4);
 return settings+sheet(m.scene,gateNames[4],rescueTitle(m),sec(
   heading('自动营救',siteSwitch()),siteHint()+
   info('距离下场开放','<span data-clock="'+n+'">'+timeText(waitSeconds()+1200*n)+'</span>')+
   (onSite()?actions(link('巡回安排','page:3'),playNow('','')):
   '<div class="leap-choices">'+check('rescueRetry','失足后重新报名（最多 3 次）')+'</div>'+
   '<p class="sub tiny">选「只等下一场」会在开放时报名。攀登时按方向键可接手。</p>'+
   actions(link('巡回安排','page:3'),btn('只等下一场营救','start:rescue','gold')))))+
  sec(heading('场地预演','<span class="sub tiny">仅影响离线示例</span>'),
   '<div class="rescue-choice">'+field('场地',pick('rescueMap',rescueMaps.map(rescueTitle)))+
   field('情况',pick('rescueDemo',['正常登顶','中途失足一次','连续失足']))+'</div>')+
  sec(heading('最近记录'),log(3));
}
function beginRescue(){
 const r=s.run;
 r.rescue=rescueMaps[s.rescueMap];r.incident=s.rescueDemo;r.tries=0;r.awarded=false;
 if(r.site)phase('rescueClimb','沿平台攀登',4.8);
 else phase('rescueDesk','前往报名员',2.6);
}
function takeRescue(){
 const r=s.run;
 if(!canTakeRescue(r))return;
 r.resumePoint=[r.phase,r.label];r.frozenClock=performance.now()-stageStamp;
 r.paused=false;r.phase='rescueHold';r.label='已交还控制';draw()
}
function resumeRescue(){
 const r=s.run;if(r?.phase!=='rescueHold')return;
 [r.phase,r.label]=r.resumePoint;lastUpdate=performance.now();draw()
}
function finishRescue(won,reason){
 const r=s.run;
 if(!won&&!r.awarded)addLog(gateNames[4],r.rescue.name+' · '+reason);
 if(r.kind==='gate'&&!r.stopAfter)afterFestival();else stop(reason);
}
function advanceRescue(){
 const r=s.run;
 switch(r.phase){
 case 'rescueDesk':phase('rescueJoin','报名 · 等待抵达起跳平台',1.7);break;
 case 'rescueJoin':phase('rescueClimb','沿平台攀登',4.8);break;
 case 'rescueClimb':phase('rescueWatch','等待前方爆弹消失',2.4);break;
 case 'rescueWatch':
  if(r.incident===2||r.incident===1&&!r.tries)phase('rescueFall','失足 · 已离开平台',1.8);
  else phase('rescueLast','继续攀登 · 前往雏鸟身边',5.2);
  break;
 case 'rescueFall':
  if(r.site||!s.rescueRetry||r.tries>=3||r.stopAfter){finishRescue(false,r.tries>=3?'已达重试上限':'已停止重报');return}
  r.tries++;phase('rescueDesk','返回报名员 · 重新参加',2.5);break;
 case 'rescueLast':phase('rescueChick','与雏鸟互动 · 等待确认',2.1);break;
 case 'rescueChick':
  if(!r.awarded){
   const reward=3000;r.done++;r.earned+=reward;s.mgp+=reward;r.awarded=true;
   addLog(gateNames[4],r.rescue.name+' · 已救下雏鸟 · 重试 '+r.tries+' 次',reward);
  }
  phase('rescueResult','已救下小雏鸟',3.2);break;
 case 'rescueResult':finishRescue(true,'本场营救已完成');break;
 }
}
// Follow the same phase and position as the meter. Do not advance a paused attempt.
function rescueFrame(id,f,quiet){
 const r=s.run;
 if(!inRescue(r)||r.rescue.scene!==id||!watching())return f;
 const stage=r.phase==='rescueHold'?r.resumePoint[0]:r.phase;
 const u=Math.min(1,Math.max(0,r.elapsed/r.duration));
 switch(stage){
  case 'rescueClimb':return Math.floor(5*u);
  case 'rescueWatch':return quiet?7:5+Math.floor(6*u);
  case 'rescueFall':return quiet?0:Math.round(5*(1-u));
  case 'rescueLast':return 11+Math.floor(10*u);
  case 'rescueChick':case 'rescueResult':return quiet?22:21+f%3;
  default:return 0;
 }
}
function rescueCount(r,step){
 const fraction=Math.min(1,r.elapsed/r.duration),n=r.rescue.jumps,half=Math.floor(n/2);
 const done=step==='rescueClimb'?Math.floor(fraction*half):step==='rescueWatch'?half:
  step==='rescueLast'?half+Math.floor(fraction*(n-half)):['rescueChick','rescueResult'].includes(step)?n:0;
 return {n,done,fraction}
}
function rescueMonitor(){
 const r=s.run,m=r.rescue;
 const step=r.phase==='rescueHold'?r.resumePoint[0]:r.phase;
 const {n,done,fraction}=rescueCount(r,step),left=Math.max(0,Math.ceil(r.duration-r.elapsed));
 const note={
  rescueDesk:'走近报名员后自动对话。',rescueJoin:'抵达平台后，从脚下重新选择落点。',
  rescueClimb:'按方向键可手动接管。',rescueWatch:'落点有爆弹，先在安全处等候。',
  rescueFall:r.site||!s.rescueRetry||r.stopAfter?'本场不再重报。':r.tries>=3?'已达重试上限。':'返回报名员，再从起点出发。',
  rescueLast:'按方向键可手动接管。',rescueChick:'已到顶，等待营救结果。',rescueResult:'营救成功 · 示例奖励 3,000 金碟币'
 };
 const guide=['rescueJoin','rescueDesk','rescueFall'].includes(step)?
  meter(step==='rescueFall'?'落地确认':'准备进度',left+' 秒',100*fraction,'task'):
  meter('当前路线',done+' / '+n+' 跳',100*done/n,'task');
 return grid([info('当前场地',m.name),info('重试',!r.site&&s.rescueRetry?r.tries+' / 3 次':'已关闭')])+guide+
  '<p class="rescue-state">'+(r.phase==='rescueHold'?'已停止自动移动，点继续可从当前位置接着预演。':note[step])+'</p>'
}
function liveRescue(){
 const r=s.run,hold=r.phase==='rescueHold',tour=r.kind==='gate';
 return sheet(r.rescue.scene,gateNames[4],rescueTitle(r.rescue),sec(
  heading((r.paused?'已暂停 · ':'')+r.label,'<small class="sub">加速预演</small>'),
  '<div id="monitor">'+rescueMonitor()+'</div>'+
  (tour?check('after','完成当前任务后结束巡回',r.stopAfter):'')+
  actions(hold?'':btn(r.paused?'继续':'暂停','pause'),hold?btn('继续营救','rescueResume','gold'):btn('快进到下一步','advance','gold'),btn(tour?'停止巡回':'停止','stop','stop'))+
  (canTakeRescue(r)||tour&&!r.awarded?actions(canTakeRescue(r)?btn('手动接管','rescueTake','plain'):'',tour&&!r.awarded?btn('跳过本场','rescueSkip','plain'):''):'')
 ))+sec(heading('本次进度',link('查看统计','page:13')),log(3))
}

// Two original 160 x 112 postcards. Only the foreground runner and the hatchling
// share their silhouette. The two towers have different horizons, lighting and footholds.
function rescueScene(d,east){
 const {b,p,l,o,path,star,cut,sky,moon,I,U,D,D2,L,V,A,E,N,X,S,C,B,G,Y,W,R,K,P,F,H,Q,f,t}=d;
 const {round:rd,sin,cos,abs,floor}=Math;
 sky(east?1:2,99);
 const ox=east?47:32,oy=east?31:34;
 if(east){o(ox,oy,16,16,'#81b3cd');o(ox,oy,14,14,'#ecf5d7');o(ox+5,oy-4,13,13,'#354875');b(ox-17,oy+8,19,1,H)}
 else{moon(ox,oy,16);b(13,39,38,2,P);b(23,44,26,1,'#f68861')}
 // Tiny meteor, layered cloud banks and an illuminated cableway in the distance.
 for(const [u,v,w] of [[-3,49,22],[25,58,26],[56,45,14],[76,27,13],[128,16,21]]){
  let x=u+rd(2*sin(t+v*.4));b(x,v,w,1,east?H:P);b(x+3,v-2,rd(w*.6),1,east?'#73a1ca':K);
 }
 for(let i=0;i<4;i++)star([9,56,77,147][i],[9,17,8,11][i],i%2?A:Y,(i*5+f)%24<4?3:1);
 // Distant skyline in two planes.
 function turret(x,y,w,lit){
  const wall=lit?U:east?'#354167':'#602e54',face=lit?D:east?'#43557a':'#813857';
  b(x,y,w,110-y,wall);b(x+2,y+2,rd(w*.42),99-y,face);
  b(x-2,y-1,w+4,3,wall);b(x-1,y-2,w+2,1,lit?C:L);
  const h=x%2===0?w:rd(w*.6);
  p([[x-2,y-3],[x+w/2,y-h-6],[x+w+1,y-3]],wall);
  l(x-1,y-3,x+w/2,y-h-6,lit?B:face);
  b(rd(x+w/2),y-h-10,1,7,wall);b(rd(x+w/2)-1,y-h-11,3,2,lit?G:P);
  for(let j=y+5;j<96;j+=7)for(let k=x+2;k<x+w-1;k+=4){
   b(k,j,2,4,wall);b(k,j,1,3,(k+j+f)%23<3?Y:lit?P:V)
  }
 }
 for(const [x,y,w] of [[-3,60,11],[12,72,10],[26,66,7],[41,77,13],[61,53,12],[76,59,8],[93,44,14],[145,61,12]])turret(x,y,w,false);
 path([[-2,40],[11,47],[24,51],[44,53],[60,51],[74,47],[96,34]],U,2);
 path([[-2,40],[11,47],[24,51],[44,53],[60,51],[74,47],[96,34]],G);
 for(let i=0;i<15;i++){let x=i*5+2;b(x,rd(54-.0074*(x-43)*(x-43)),2,1,(i+floor(f/2))%4===0?W:B)}
 turret(0,64,15,true);turret(51,73,10,true);turret(78,70,8,true);
 b(0,88,160,24,U);b(0,94,160,18,D);
 for(let i=0;i<34;i++){let x=i*5,y=87+i*13%25;b(x,y,3,1,i%2?L:S);b(x-1,y+1,2,1,i%4?U:B)}
 if(east){
  // A fluted jade cactus column with recessed ribs, brass cuffs and ornamental thorns.
  const jade=(x,y,w,h)=>{
   cut(x-2,y-2,w+4,h+4,I,4);cut(x,y,w,h,'#134154',4);
   for(let k=3;k<w-4;k+=6){
    let q=rd(abs(w*.45-k)*.23);b(x+k,y+q,4,h-q-2,k<w*.55?'#228779':'#185666');
    b(x+k,y+q,1,h-q-3,k<w*.55?'#58c486':E);
    for(let j=6+q+k%4;j<h-4;j+=11){b(x+k+1,y+j,1,2,N);b(x+k,y+j-1,2,1,G)}
   }
  };
  jade(131,41,23,38);jade(116,58,32,20);jade(83,47,18,29);jade(94,64,25,14);
  jade(101,28,35,92);
  for(let y of [45,79,96]){b(98,y,41,5,I);b(99,y,39,3,C);b(99,y,38,1,Y);b(106,y+1,10,1,G);cut(116,y-2,7,7,I);cut(117,y-1,5,5,G);b(118,y,3,3,E)}
  for(let [x,y] of [[90,46],[144,40],[118,27]]){l(x,y-6,x,y,B);p([[x-6,y-5],[x-3,y-5],[x,y-2],[x+4,y-6],[x+6,y-5],[x+3,y+1],[x-2,y+1]],R);b(x-2,y-3,5,3,K);b(x-1,y-4,2,3,Y)}
 }else{
  // Long facets, strata and lichen of the rust-coloured crag.
  p([[43,112],[58,82],[77,72],[83,57],[94,53],[100,36],[142,34],[147,52],[158,58],[161,112]],I);
  p([[48,111],[57,89],[76,74],[85,58],[95,56],[102,39],[140,36],[146,55],[161,61],[161,111]],'#49253f');
  for(const [x,y,w,h] of [[100,38,18,36],[117,38,19,31],[134,39,9,38],[89,56,19,40],[75,73,26,33],[111,70,21,32],[139,62,18,31],[52,94,33,22],[99,91,13,24]]){
   p([[x,y],[x+w,y],[x+w-2,y+h*.7],[x+3,y+h],[x-3,y+h*.5]],S);
   p([[x,y],[x+w,y],[x+w-4,y+7],[x+3,y+h-6],[x-2,y+h*.45]],'#98424b');
   p([[x,y],[x+w-2,y],[x+3,y+7],[x,y+h*.6]],B);
   b(x+1,y+2,w-3,1,P);b(x+3,y+6,rd(w*.36),1,C);b(x+1,y+13,1,7,C);
   l(x+w-5,y+9,x+w-7,y+16,S);b(x-2,y+15,2,3,B)
  }
  for(let [x,y] of [[144,67],[85,81],[120,88],[133,56],[70,95],[92,63]]){
   for(let a=-2;a<3;a++)l(x,y,x+a*2,y-3-(a+6)%3,a%2?N:E);b(x-2,y-1,3,1,A)
  }
 }
 // Flared brass lips are directly under the runner's feet.
 const stones=east?[[16,93],[44,77],[70,61],[99,40]]:[[14,90],[41,75],[72,58],[99,39]];
 function ledge(x,y,w){
  const r=w>>1;
  p([[x-r,y],[x+r,y],[x+r-2,y+6],[x+4,y+10],[x,y+14],[x-5,y+10],[x-r+3,y+7]],I);
  p([[x-r+2,y+2],[x+r-2,y+2],[x+6,y+8],[x,y+11],[x-7,y+7]],D2);
  b(x-r,y,w,4,I);b(x-r+1,y,w-2,2,G);b(x-r+1,y,w-3,1,W);b(x-r+2,y+2,w-3,1,C);
  b(x-r+3,y+5,w-6,2,east?N:S);b(x-r+3,y+5,w-6,1,east?A:K);
  for(let k=-r+5;k<r;k+=4)b(x+k,y+3,1,1,G);
  cut(x-3,y+6,7,6,I,2);cut(x-2,y+6,5,5,B,2);b(x-1,y+7,3,3,east?A:Y);b(x,y+7,1,2,W)
 }
 for(let j=0;j<3;j++)ledge(...stones[j],j===0?25:22);
 const top=stones[3][1];ledge(119,top,58);
 // Nest, feathers, a blinking eye and a small marker over the summit.
 const x=122,y=top-9+(f%12<4?0:1);
 o(x,top-4,13,4,I);o(x,top-4,12,3,C);
 p([[x+5,y+2],[x+15,y-6],[x+12,y+3],[x+6,y+5]],I);
 p([[x+4,y+2],[x+13,y-4],[x+10,y+2],[x+5,y+5]],G);
 o(x,y,9,7,I);o(x,y,8,6,B);o(x-1,y-1,7,5,G);
 const dx=x-5,dy=y-5;
 p([[dx-5,dy-3],[dx-4,dy-11],[dx,dy-8],[dx+5,dy-12],[dx+5,dy-5]],I);
 p([[dx-3,dy-4],[dx-3,dy-9],[dx,dy-6],[dx+4,dy-10],[dx+3,dy-4]],Y);
 o(dx,dy,7,6,I);o(dx,dy,6,5,G);o(dx-1,dy-1,5,4,Y);b(dx-3,dy-4,4,1,W);
 p([[dx-4,dy],[dx-11,dy+2],[dx-6,dy+5],[dx-4,dy+4]],I);
 b(dx-8,dy+2,5,2,B);b(dx-7,dy+2,4,1,K);b(dx-4,dy-1,2,f===3||f===4?1:3,I);
 if(f!==3&&f!==4)b(dx-4,dy-1,1,1,W);
 const wing=rd(2*sin(t*2));o(x+4,y,5,3,C);o(x+4,y-1+wing,4,3,Y);b(x+4,y-2+wing,4,1,W);
 for(let k=-11;k<=8;k+=3)l(x+k,top-5,x+k+3,top-3,k%2?B:Y);
 const tip=9+rd(1.3*sin(t));
 p([[x,tip-5],[x+4,tip],[x,tip+5],[x-4,tip]],I);p([[x,tip-4],[x+3,tip],[x,tip+4],[x-3,tip]],A);b(x-1,tip-1,2,3,W);
 if(f>17){star(x-17,top-18,W,3);star(x+12,top-25,Y,2)}
 // A lit charge lands on the third foothold, then breaks into sparks before the leap.
 const qx=stones[2][0]+1,qy=stones[2][1]-6;
 if(f<9){
  const u=Math.min(f/5,1),bx=rd(qx-27*(1-u)),by=rd(qy-18*(1-u)-10*sin(Math.PI*u));
  if(f>=4){b(qx-10,qy+5,19,1,f%2?K:W);b(qx-6,qy+3,11,1,f%2?R:P)}
  o(bx,by,6,6,I);o(bx,by,5,5,f%2?D2:R);o(bx-1,by-2,3,2,f%2?V:K);
  b(bx-3,by-3,2,2,W);b(bx-2,by-7,4,2,I);l(bx,by-7,bx+3,by-10,B,2);star(bx+3,by-10,f%2?W:G,2+f%2)
 }else if(f<=13){
  const scale=f-8;
  for(let i=0;i<8;i++){
   const u=cos(i*Math.PI/4),v=sin(i*Math.PI/4);
   let px=qx+rd(scale*3*u),py=qy-2+rd(scale*2*v)-scale;
   if(f<=11)o(px,py,12-f,12-f,i%2?K:G);
   b(px,py,2,2,i%2?Y:P);if(i%2===0&&f===12)star(px,py,W,2)
  }
  if(f<=11){o(qx,qy-3,14-f,14-f,Y);o(qx,qy-4,12-f,12-f,W)}
 }
 // The rescuer pauses at the safe ledge, then rises along two arcs.
 const lift=(a,c,u)=>[rd(a[0]+(c[0]-a[0])*u),rd(a[1]+(c[1]-a[1])*u-12*4*u*(1-u))];
 const [hx,hy]=f<6?lift(stones[0],stones[1],f/5):f<12?stones[1]:f<17?lift(stones[1],stones[2],(f-11)/5):f<=21?lift(stones[2],stones[3],(f-16)/5):stones[3];
 const jumping=(f>0&&f<5)||(f>11&&f<16)||(f>16&&f<21);
 if(jumping){l(hx-10,hy+2,hx-6,hy+2,Y);star(hx-14,hy+5,A,1)}
 for(const [i,j]of stones)o(i,j-1,i===hx?6:2,0,i===hx?I:Y);
 const stride=jumping?3:1,lean=jumping?1:0;
 for(let side of [-1,1]){
  let fx=hx+side*stride,fy=hy-(jumping&&side===1?4:2);
  l(hx-1,hy-7,fx-1,fy-1,I,2);b(fx-1,fy,4,2,I);b(fx,fy,2,1,C)
 }
 const flutter=rd(sin(2*t)*2);
 p([[hx-2,hy-10],[hx-10,hy-11+flutter],[hx-14,hy-7+flutter],[hx-9,hy-8+flutter],[hx-1,hy-7]],R);
 l(hx-11,hy-10+flutter,hx-4,hy-9,K);cut(hx-4,hy-12,9,9,I);b(hx-3,hy-10,6,5,F);b(hx-2,hy-10,2,4,H);
 l(hx+3,hy-10,hx+6,hy-(f>=21?15:8),I,2);b(hx+6,hy-(f>=21?15:8),2,2,Y);
 cut(hx-4+lean,hy-19,10,10,I);cut(hx-3+lean,hy-18,8,7,N);
 b(hx-2+lean,hy-18,5,2,A);b(hx+lean,hy-15,5,4,P);b(hx+3+lean,hy-15,1,2,I);
 b(hx-4+lean,hy-16,10,1,H);b(hx-2,hy-11,7,2,K);b(hx-3,hy-6,6,1,C);b(hx+1,hy-6,2,1,Y);
 if(f>=22)star(hx+8,hy-17,Y,f===22?2:3)
}
