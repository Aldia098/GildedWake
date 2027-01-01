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
