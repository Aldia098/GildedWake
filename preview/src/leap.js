// Only fixture data is used here. The native session obtains the current round from the client.
const inLeap=r=>!!r?.phase?.startsWith('leap');
const leapWaiting=r=>['leapReady','leapHold','leapReview'].includes(r.phase)||(r.phase==='leapChest'&&!s.leapAutoLeave);
const leapName=i=>['贝拉哈迪亚的陨落','坠落之城尼姆','妖精领舞步'][Math.floor(i/9)]+' · '+(i%9+1);
const medalName=t=>['','金','银','铜'][t]+'奖牌';
function leapView(settings){
 const sample=fixture.leap[s.leapMap];
 const n=upcoming().indexOf(3);
 const options=(onSite()?'':check('leapAutoStart','进场后自动开跑'))+check('leapAutoLeave','到达终点后自动确认并退出');
 return settings+sheet('leap',gateNames[3],'收集奖牌 · 抵达终点',sec(
  heading('自动跳跳乐',siteSwitch()),siteHint()+
  info('距离下场开放','<span data-clock="'+n+'">'+timeText(waitSeconds()+1200*n)+'</span>')+
  '<div class="leap-choices">'+options+'</div>'+
  (onSite()?actions(link('巡回安排','page:3'),playNow('','')):
   '<p class="sub tiny">选「只等下一场」会在开放时报名。跳跃时按方向键可接手。</p>'+
   actions(link('巡回安排','page:3'),btn('只等下一场跳跳乐','start:leap','gold'),btn('已进场，开始跳跃','start:leapHere')))))+
  sec(heading('关卡预演','<span class="sub tiny">仅影响离线示例</span>'),
   field('预演关卡',pick('leapMap',fixture.leap.map((_,i)=>leapName(i))))+
   grid([info('计划拾取',sample.planned+' / 10 枚'),info('路线估算',sample.jumps+' 跳 · '+sample.seconds+' 秒')])+
   '<small class="sub">预演使用示例奖牌位置。插件会自动识别关卡，按本场奖牌重新规划。</small>')+
  sec(heading('最近记录'),log(3));
}
function beginLeap(here){
 const r=s.run;
 r.leapIndex=s.leapMap;r.leap=fixture.leap[r.leapIndex];r.awarded=false;
 if(here)phase('leapPlan','读取奖牌 · 规划路线',2);
 else phase('leapWalk','前往跳跳乐报名员',3);
}
function afterFestival(){
 const r=s.run;
 if(r.stopAfter){stop('已完成本场，巡回结束');return}
 const options=s.fill.filter(a=>canFill(a,r));
 if(options.length){r.filler=options[r.turn%options.length];phase('filler','空档 · '+slotTitle(r.filler),7)}
 else phase('gap','等待下场机遇任务',5)
}
function advanceLeap(){
 const r=s.run;
 switch(r.phase){
 case 'leapWalk':phase('leapQueue','已报名 · 等待进场',2.5);break;
 case 'leapQueue':
  if(s.leapAutoStart)phase('leapPlan','读取奖牌 · 规划路线',2);
  else phase('leapReady','已进场，等待手动开始',1);
  break;
 case 'leapReady':phase('leapPlan','读取奖牌 · 规划路线',2);break;
 case 'leapPlan':phase('leapRun','自动跳跃 · 收集奖牌',18);break;
 case 'leapRun':phase('leapChest',s.leapAutoLeave?'到达终点 · 自动确认结束':'到达终点 · 等待手动确认',2);break;
 case 'leapChest':{
   if(!r.awarded){
    r.awarded=true;r.done++;
    const prizes=r.leap.tiers.slice(0,r.leap.planned);
    const gain=prizes.reduce((n,t)=>n+[0,500,300,100][t],2000);
    addLog(gateNames[3],leapName(r.leapIndex)+' · 奖牌 '+prizes.length+'/10',gain);
    s.mgp+=gain;r.earned+=gain
   }
   phase(s.leapAutoLeave?'leapResult':'leapReview',s.leapAutoLeave?'挑战完成 · 正在退出成绩窗口':'挑战完成 · 查看成绩',3);break}
 case 'leapResult':case 'leapReview':
   if(r.kind==='gate')afterFestival();else stop('本场跳跳乐已完成');break;
 }
}
function leapRatio(r){
 if(['leapRun','leapHold'].includes(r.phase))return Math.min(1,r.elapsed/r.duration);
 return ['leapChest','leapResult','leapReview'].includes(r.phase)?1:0
}
function leapTaken(r,ratio){return Math.min(r.leap.planned,Math.floor(ratio*(r.leap.planned+.65)))}
function leapMonitor(){
 const r=s.run,d=r.leap;
 if(['leapWalk','leapQueue','leapPlan'].includes(r.phase))
  return meter(r.label,Math.ceil(r.duration-r.elapsed)+' 秒',barPercent(),'task');
 if(r.phase==='leapReady')return '<p class="sub">已关闭自动开跑，点「开始跳跃」后再规划本场路线。</p>';
 const ratio=leapRatio(r),taken=leapTaken(r,ratio);
 const parts=d.tiers.map((t,i)=>{
   const desc=medalName(t)+' · '+(i<taken?'已拿到':i>=d.planned?'暂时跳过':i===taken?'下一枚':'路线第 '+(i+1)+' 枚');
   return '<span role="img" aria-label="'+desc+'" title="'+desc+'" class="prize tier'+t+(i<taken?' got':i>=d.planned?' omit':i===taken?' next':'')+'"><i></i></span>'
 }).join('');
 return grid([info('计划拾取',d.planned+' 枚'),info('本场用时',timeText(Math.floor(ratio*d.seconds)))])+
  '<div class="medal-strip" data-held="'+taken+'">'+parts+'</div>'+
  meter('已拿到',taken+' / 10 枚',taken*10,'xp')+
  meter('路线进度',Math.floor(d.jumps*ratio)+' / '+d.jumps+' 跳',ratio*100,'task')+
  (d.planned<10?'<small class="sub">有 '+(10-d.planned)+' 枚未排入本条路线，优先前往终点。</small>':'');
}
function liveLeap(){
 const r=s.run,hold=leapWaiting(r),review=r.phase==='leapReview',gave=r.phase==='leapHold';
 const main=hold?btn(gave?'继续自动跳跃':review?'退出成绩窗口':r.phase==='leapChest'?'确认结束':'开始跳跃',gave?'leapContinue':'advance','gold'):btn('快进到下一步','advance','gold');
 return sheet('leap',gateNames[3],leapName(r.leapIndex),sec(heading((r.paused?'已暂停 · ':'')+r.label,'<small class="sub">加速预演</small>'),
  '<div id="monitor">'+leapMonitor()+'</div>'+
  (r.kind==='gate'?check('after','完成当前任务后结束巡回',r.stopAfter):'')+
  actions(hold?'':btn(r.paused?'继续':'暂停','pause'),main,btn(r.kind==='gate'?'停止巡回':'停止','stop','stop'))+
  (r.phase==='leapRun'||r.kind==='gate'&&!r.awarded?actions(
    r.phase==='leapRun'?btn('手动接管','giveBack','plain'):'',
    r.kind==='gate'&&!r.awarded?btn('跳过本场','leapSkip','plain'):''):'')
 ))+sec(heading('本次进度',link('查看统计','page:13')),log(3))
}

// A 24-frame loop across a ruin suspended in the sky. Draw at the native 160 x 112 grid.
function leapScene(d){
 const {b,p,l,o,path,star,cut,sky,moon,I,U,D,D2,L,V,A,E,N,X,S,C,B,G,Y,W,R,K,P,F,H,Q,f,t}=d;
 const {round:rd,sin,cos,abs}=Math;
 sky(0,112);moon(29,29,17);
 // Far floating islands, ruined arches and mist.
 for(const [x,y,w,h] of [[6,65,31,15],[77,58,30,37],[130,76,42,24],[57,92,25,23]]){
   const c='#524072';
   p([[x,y],[x+w,y],[x+w-6,y+11],[x+10,y+18]],c);
   b(x+4,y-h,5,h,c);b(x+w-10,y-h,6,h,c);b(x+2,y-h-3,w-4,4,c);b(x+4,y-h-6,w-8,3,c);
   for(let j=0;j<3;j++)b(x+8+j*4,y-h-2,2,1,'#a17fb4');
   b(x+6,y-h+3,w-14,2,c);b(x+3,y,11,1,V);
 }
 for(let j=0;j<15;j++){
   const x=(j*29+rd(4*sin(t+j*.9)))%170-10,y=57+(j*17)%53;
   b(x,y,26,2,'#fba37b');b(x+6,y-2,12,2,'#ffc088');b(x-3,y+3,12,1,'#ffcca3');
 }
 function slab(x,y,w,depth){
   p([[x-1,y],[x+w+1,y],[x+w-1,y+7],[x+w-8,y+depth-2],[x+w*.48,y+depth+3],[x+6,y+depth-4]],I);
   p([[x+2,y+6],[x+w-2,y+6],[x+w-8,y+depth-4],[x+w*.59,y+depth]],D2);
   p([[x+3,y+3],[x+w*.55,y+6],[x+w*.43,y+depth-3]],D);
   b(x,y-1,w,3,I);b(x+1,y,w-2,5,C);b(x+1,y,w-2,2,Y);b(x+3,y-1,w-6,1,W);
   b(x+2,y+3,w-4,2,S);b(x+4,y+4,w-9,1,B);
   for(let i=0;i<w-10;i+=7){b(x+i+4,y+2,1,3,D);b(x+i+3,y+6,4,2,L)}
   b(x+4,y+6,5,3,N);b(x+6,y+8,2,6,X);b(x+6,y+9,1,2,A);
   b(x+w-8,y+6,4,5,N);b(x+w-6,y+6,1,3,E);
 }
 // Near-side broken column and vines.
 b(0,0,8,97,D);b(3,0,2,94,L);b(7,0,1,95,I);
 for(let j=0;j<5;j++){b(j*3,0,2,5+(j*13)%27,N);b(j*3,5+(j*13)%27,3,4,E)}
 slab(-6,87,38,29);slab(43,71,26,17);slab(82,54,25,20);slab(123,39,43,28);
 // Finish shrine and chest.
 for(let x of [124,152]){
   b(x,5,7,33,I);b(x+1,7,5,31,D2);b(x+1,8,1,28,G);
   cut(x-2,4,11,6,I,1);b(x-1,5,9,2,G);b(x,7,7,2,C);b(x-1,36,9,2,Y);
 }
 b(121,2,39,3,I);b(122,1,38,2,Y);b(129,4,26,2,B);b(129,6,26,2,S);
 for(let x=133;x<=149;x+=4)b(x,9,2,2,G);
 cut(132,23,19,16,I);cut(133,24,17,14,C);b(134,25,15,4,K);b(134,26,15,1,P);b(134,31,15,2,S);
 for(let x of [134,147])b(x,25,2,12,Y);
 b(133,29,17,2,G);b(139,29,5,6,I);b(140,30,3,4,Y);b(141,31,1,2,S);
 star(141,17+rd(2*sin(t)),W,3);
 // The three pick-ups spin independently.
 for(const [x,y,j] of [[31,57,0],[73,41,1],[111,24,2]]){
  const yy=y+rd(2*sin(t+j*2)),r=1+rd(abs(cos(t+j)) * 4);
  o(x,yy,r+1,7,I);o(x,yy,r,6,[B,H,G][j]);o(x,yy-1,r-1,4,[P,Q,Y][j]);b(x-1,yy-3,1,5,W);
  if((f+j*7)%24<6)star(x+5,yy-5,W,2)
 }
 // Three jumps. Crouch at contact and let the cloak lag as the body rises.
 const ledges=[[17,87],[56,71],[95,54],[141,39]],i=Math.floor(f/8),a=(f%8)/8;
 const [x0,y0]=ledges[i],[x1,y1]=ledges[i+1];
 const x=rd(x0+(x1-x0)*a),y=rd(y0+(y1-y0)*a-4*a*(1-a)*19),lift=rd(4*a*(1-a)*4);
 const foot=y-1,hip=foot-7+rd(2*cos(2*Math.PI*a));
 if(a<.45){o(x0,y0-1,6,1,S);for(let k=0;k<3;k++)b(x0-2-k*3-rd(7*a),y0-2-k-rd(8*a),2,1,W)}
 l(x,hip,x-4-lift,foot-lift,I,3);l(x-1,hip,x-4-lift,foot-lift,L,1);
 l(x+1,hip,x+3+lift,foot-1-lift,D,4);b(x+3+lift,foot-lift,6,2,I);b(x+4+lift,foot-1-lift,4,1,G);
 const h=hip-8;
 p([[x-4,h],[x-15-lift,h+3-lift],[x-9,h+5],[x-13,h+8],[x-3,h+9],[x+1,h+4]],I);
 p([[x-4,h+1],[x-13-lift,h+3-lift],[x-7,h+4],[x-11,h+7],[x-1,h+7]],R);
 l(x-3,h+1,x-12-lift,h+3-lift,K,2);
 cut(x-4,h-1,10,12,I);b(x-2,h+1,6,6,N);b(x-2,h+1,3,5,A);b(x-3,hip,8,1,G);
 l(x+3,h+3,x+8,h+3-lift,I,4);l(x+4,h+4,x+9,h+4-lift,H,2);b(x+9,h+3-lift,2,3,Y);
 cut(x-4,h-10,12,11,I);cut(x-3,h-9,10,9,X);b(x-2,h-9,7,2,H);b(x-2,h-7,3,4,F);b(x+2,h-6,5,4,P);b(x+5,h-6,1,2,I);
 b(x-4,h-2,10,2,R);b(x-4,h-2,8,1,K);b(x-1,h-11,4,1,G);
 for(let k=0;k<3;k++)b(x-8-k*6,h+10+k*3-lift,2,2,k===0?W:Y);
 for(let j=0;j<5;j++){let xx=30+j*31+rd(3*sin(j+t)),yy=94+(j*79)%16+rd(2*cos(t+j));o(xx,yy,3,2,D2);b(xx-2,yy-2,4,1,L)}
}
