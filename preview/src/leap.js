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
