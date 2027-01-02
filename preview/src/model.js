const $=s=>document.querySelector(s);
const tracks=fixture.tracks;
const gateNames=['空军装甲驾驶员','快刀斩魔','喷风中的幸存者','虚景跳跳乐大挑战','小雏鸟的营救者'];
const ledgerLimit=50,ledgerPageSize=5;
const gatesArt=['air','slice','wind','leap','rescue'];
const miniNames=['孤树无援','矿脉探索','重击伽美什','强袭水晶塔','怪物投篮','莫古抓球机','九宫幻卡','多玛方城战','仙人微彩','仙人彩','陆行鸟竞赛','陆行鸟培养'];
const miniArt=['axe','pick','punch','hammer','toss','claw','card','mahjong','scratch','lotto','bird','egg'];
const rooms={
 1:{name:'陆行鸟',caption:'竞赛与培养'},
 4:{name:'游乐机',caption:'六种街机游戏'},
 6:{name:'九宫幻卡',caption:'对战、集卡与赛事'},
 7:{name:'多玛方城战',caption:'牌桌与匹配'},
 8:{name:'魔光键影',caption:'打字挑战'},
 9:{name:'仙人微彩',caption:'每日刮奖'},
 10:{name:'仙人彩',caption:'每周选号'},
 11:{name:'机遇任务',caption:'单项活动与巡回'},
 13:{name:'统计'},
 14:{name:'关于'}
};
const triadModes=['NPC 对战','集卡之旅','公开赛','幻卡对战室大赛'];
const tourModes=fixture.tables.map(t=>t.replace('多玛方城战：',''));
const feedUnit=1345; // Two trainings used 2,690 in the supplied example. Live prices come from the in-game shop.
const eventNames=gateNames;
const eventArts=gatesArt;
const schedule=[1,0,2,4,1,3];
const addSlot=(game,uid=game)=>({game,uid,limit:0,rank:0,opponent:0,all:true});
const slotCount=game=>s.fill.filter(a=>a.game===game).length;
function appendSlot(game){
 const uid=s.fill.some(a=>a.uid===game)?s.nextSlot++:game;
 s.fill.push(addSlot(game,uid));
}
function canFill(a,r,duringWait=false){
 if(duringWait&&a.game===11)return false;
 const count=r.counts[a.uid]||0;
 if(a.limit&&count>=a.limit)return false;
 if(a.game===10&&a.rank&&s.level>=a.rank)return false;
 if(a.game===6&&a.all&&count>=3)return false;
 if(a.game===8)return s.scratchLeft>0;
 if(a.game===9)return s.raffleLeft>0;
 return true
}
const slotTitle=a=>miniNames[a.game]+(a.game===6?' · '+fixture.opponents[a.opponent]:'');
const soundNames=['星砂','叩木','微风'];

let openedAt=performance.now();
const elapsed=()=>Math.floor((performance.now()-openedAt)/1000);
const slot=()=>Math.max(0,Math.ceil((elapsed()-488)/1200));
const waitSeconds=()=>488+slot()*1200-elapsed();
const upcoming=()=>schedule.map((_,i)=>schedule[(i+slot())%schedule.length]);
const timeText=n=>(n>=3600?Math.floor(n/3600)+':':'')+String(Math.floor(n/60)%60).padStart(2,'0')+':'+String(n%60).padStart(2,'0');
const goals=['跑够指定场数','拿到指定胜场','练到 40 级'];
const modes=['练当前赛鸟到 50 级','按羽色和星级选育','逐代提升血统至 G9'];
const skills=['超级冲刺','陆行鸟康复'];
const selectableSkills=fixture.skills.filter(x=>x!=='超级冲刺');
const breedingSkills=['不限技能',...fixture.skills,'体力消耗降低','加重耐性','失控耐性','体力恢复量提高','经验值提高',
 '起跑冲刺','陆行鸟重生','弱化耐性','减速休息'].flatMap(name=>{
 const n=['不限技能','道具变换','超级冲刺','起跑冲刺'].includes(name)?1:['加重耐性','失控耐性'].includes(name)?5:3;
 return ['','II','III','IV','V'].slice(0,n).map(tier=>name+tier)
});
const initial=()=>({
 hereditary:0,learned:0,allowLessons:false,
 page:0, light:false, calm:matchMedia('(prefers-reduced-motion:reduce)').matches, readable:false, hints:true,
 track:0, type:0, count:5, wins:3, steer:true, dynamic:true, use:true, sprint:0, pace:47, lanes:false, laneMin:1, laneMax:8, delay:1,ping:0,learn:true,raceLogs:false,
 abilities:selectableSkills.map(()=>true),items:fixture.items.map(()=>true),
 triadStop:0,triadBalance:false,triadGoal:350000,onlyMissing:true,registerWon:true,cardSearch:true,autoPlayPanel:false,notifyCards:false,deckCache:[0,1],deckFocus:0,deckTimeout:5,deckWorkers:0,showDeckChat:false,skipCleared:true,pauseForQuest:false,afterLogout:false,playCardSound:false,openKeyboard:false,fixedKeyboard:true,
 compareForms:4,retire:false,discardExtra:false,discardOld:false,nameFirst:0,nameSecond:0,raceHistory:0,train:true,mode:0,perfect:true,colour:2,wait:true,buy:false,covers:4,permits:4,focus:0,
 gate:[true,true,true,false,false],rescueRetry:true,rescueMap:0,rescueDemo:0,leapAutoStart:true,leapAutoLeave:true,leapMap:0,fill:[addSlot(0),addSlot(6)],nextSlot:12,mini:0,rounds:3,auto:true,
 mgp:330786,level:26,exp:429,threshold:2700,sessions:0,baseRating:180,coat:27,stats:[64,30,62,64,38],
 trainStats:[0,2,3],trained:0,lastFeed:'',feedSpent:0,feedLimit:0,
 timetable:[true,true,true,true,true],notify:false,quiet:true,showMore:false,notifySound:false,sound:0,
 machineOptions:Array.from({length:6},()=>({mgpLimit:false,mgpGoal:350000,takeBreak:false,playFor:30,restFor:5,difficulty:1,bank:false,step:10,minSeconds:12,maxRounds:1})),
 opponent:0,vip:false,
 playCounts:Array(14).fill(3),stops:Array(6).fill(true),winsOnly:false,mahjongStop:0,minutes:60,
 minDelay:140,maxDelay:280,nextDelay:3,stopAtCap:true,deckPage:false,matchLimit:5,playNpcs:true,
 lottoMode:0,lottoNumbers:['0731','0824','0127'],machineTour:0,cardStreet:false,logTab:0,gateMove:[false,true,true],
 run:null,results:[],ledger:[],reports:[{},{}],logScope:0,logPage:0,selected:0,repeat:false,pins:[],site:[],editing:false,triad:0,deck:0,mahjong:0,queue:true,tip:true,ticket:"0731",tickets:1,solo:1,dodge:true,retainer:false,spares:false,tourney:false,goals:{},scratchLeft:3,raffleLeft:3,slots:0,open:'',mood:0
});
let s=initial(),popup='',minimized=false,closed=false,toastTimer=0,lastUpdate=performance.now();
const number=n=>Math.round(n).toLocaleString('en-US');
const pct=p=>Number((p*100).toFixed(2))+'%';
const color=id=>fixture.colors.find(c=>c.id===id)||{n:'不限羽色',id:0,c:'transparent'};
const pair=()=>fixture.plans[s.colour+'-'+Number(s.perfect)];
const rating=()=>s.baseRating;
const division=(value=rating())=>fixture.ranks.find(row=>row.min<=value&&value<=row.max)?.label??'分组待确认';
const xp=()=>Math.min(s.exp/s.threshold,1);
const raising=()=>s.mode===1 && (s.colour!==s.coat && s.colour!==0 || s.hereditary!==0 && breedingSkills[s.hereditary]!==skills[0] || breedingSkills[s.learned]===skills[0]);
const goalText=()=>s.type===2?goals[2]:s.type===0?'跑够 '+s.count+' 场':'拿到 '+s.wins+' 胜';
const effectiveTrack=()=> (s.run?.phase==='queue'||raceActive()) ? (s.run.course??s.run.track) : s.track;
const raceName=(course=effectiveTrack())=>tracks[course].replace('（无报酬）','');
const raceActive=()=>s.run?.phase==='race';
const barPercent=()=>s.run? Math.max(0,Math.min(100,Math.floor(100*s.run.elapsed/s.run.duration))):0;
const taskName=()=>!s.run?'空闲':s.run.paused?'已暂停 · '+s.run.label:s.run.label;
function logProject(what){
 if(gateNames.includes(what))return what;
 if(tracks.some((_,i)=>raceName(i)===what))return '陆行鸟竞赛';
 if(['自动补证','模拟配种','领取雏鸟','饲料训练','陆行鸟培养'].includes(what))return '赛鸟培养';
 if(what==='九宫幻卡'&&s.run?.page===6&&s.run.triad>=2)return triadModes[s.run.triad];
 const name=what.split(' · ')[0];
 return miniNames.includes(name)||name==='魔光键影'?name:'其他';
}
const addLog=(what,detail,amount=0,gil=0)=>{
 const event={what,detail,amount,gil,page:s.run?.page??s.page};
 const name=logProject(what);
 for(const [scope,rows] of [s.results,s.ledger].entries()){
  const r=s.reports[scope][name]??={name,count:0,gain:0,cost:0,gil:0};
  r.count++;r.gain+=Math.max(0,amount);r.cost+=Math.max(0,-amount);r.gil+=Math.max(0,-gil);
  rows.unshift(event);
  if(rows.length>ledgerLimit)rows.length=ledgerLimit;
 }
};
const gateList=()=>upcoming().filter(i=>s.gate[i]).map(i=>gateNames[i]);
const updateExp=(points)=>{
 if(s.level>=50)return;
 s.exp+=points;
 while(s.exp>=s.threshold&&s.level<50){s.exp-=s.threshold;s.level++;s.sessions++;s.threshold+=80;s.baseRating=Math.min(300,s.baseRating+5)}
 if(s.level===50)s.exp=s.threshold;
};
const attributes=['最高速度','加速力','体力','持久力','适应力'];
const eligible=()=>s.trainStats.length?[...s.trainStats]:[0,1,2,3,4];
const nextStat=()=>eligible().filter(i=>s.stats[i]<100).sort((a,b)=>s.stats[a]-s.stats[b]||a-b)[0];
const feedCount=()=>Math.min(s.sessions+50-s.level,eligible().reduce((sum,i)=>sum+Math.ceil((100-s.stats[i])/3),0));
function trainBird(){
 const n=s.sessions;
 for(let i=0;i<n;i++){
  const idx=nextStat();
  if(idx==null||s.mgp<feedUnit||s.feedSpent+feedUnit>s.feedLimit)break;
  s.stats[idx]=Math.min(100,s.stats[idx]+3);
  s.lastFeed=attributes[idx];s.sessions--;s.mgp-=feedUnit;s.feedSpent+=feedUnit;s.trained++;
 }
 const used=n-s.sessions;
 s.baseRating=Math.min(300,s.baseRating+used*3);
 if(used)addLog('饲料训练',used+' 次 · '+s.lastFeed,-used*feedUnit);
 return used;
}
function phase(name,label,seconds){
 const r=s.run;
 Object.assign(r,{phase:name,label,elapsed:0,duration:seconds,paused:false});
 lastUpdate=performance.now();
 draw();
}
function stop(reason='演示已停止'){
 if(!s.run)return;
 s.run=null;draw();toast(reason);
}
function queue(){s.run.course=null;phase('queue','正在排队 · '+raceName(s.run.track),2.5+s.delay)}
function start(kind,site=null){
 if(site&&(site!==currentSite()||!onSite(site)))return;
 if(s.run){showRun();return}
 if(kind==='gate'&&!gateList().length){toast('请先选择一项机遇任务');return}
 if(kind==='race'&&s.type===2&&s.level>=40){toast('已达到 40 级，可换一个比赛目标');return}
 if(kind==='raise'&&raising()&&!pair()&&!s.buy){toast('没有对应羽色的证书，可更换羽色或开启自动补证');return}
 if(kind==='raise'&&raising()&&s.wait&&!gateList().length){toast('请选择一项机遇任务，或关闭等待期间巡回');return}
 if(kind==='raise'&&!raising()&&s.level===50&&(!s.train||s.sessions===0)){toast('已完成等级目标');return}
 if(kind==='mini'&&s.page===10&&s.lottoMode&&s.lottoNumbers.slice(3-s.raffleLeft,3-s.raffleLeft+s.tickets).some(x=>!/^\d{4}$/.test(x))){toast('每张彩票都需要四位数字');return}
 const game=kind==="mini"?gamePlan():null;
 // The player supplied the match. Never queue the next one or use a tour's stopping rules.
 if(site&&game&&[4,6,7,8].includes(s.page)){
  Object.assign(game,{n:1,wins:false,continuous:false,target:0});
  if(game.machine)Object.assign(game.machine,{mgpLimit:false,takeBreak:false,bell:false});
  if(s.page===6)game.detail='现场对战';
  if(s.page===7)game.detail='自行入座';
  if(s.page===8)game.detail='单局 · '+s.minDelay+'–'+s.maxDelay+' 毫秒 / 字'
 }
 if(game?.target&&s.mgp>=game.target){toast('已达到指定金碟币余额');return}
 if(game?.machine?.mgpLimit&&s.mgp>=game.machine.mgpGoal){toast('已经达到金碟币目标');return}
 if(game&&!game.n){toast("本次预览的次数已用完");return}
 scrollHome();
 s.run={game,kind,site,done:0,wins:0,turn:0,page:s.page,earned:0,route:gateList(),mini:s.mini,solo:s.solo,triad:s.triad,track:(kind==='raise'||s.type===2)&&s.track>=4?3:s.track,stopAfter:false,counts:{},playMinutes:0};
 if(kind==='rescue'){beginRescue();return}
 if(kind==='leap'||kind==='leapHere'){beginLeap(kind==='leapHere');return}
 if(kind==='race'){queue();return}
 if(kind==='mini'){phase('mini',game.name+' · '+game.step,game.seconds||7);return}
 if(kind==='gate'){nextGate();return}
 s.trained=0;s.feedSpent=0;s.lastFeed='';s.feedLimit=s.train?feedCount()*feedUnit:0;
 if(!raising()){
  if(s.train&&s.sessions&&nextStat()!=null)phase('train','正在使用 3 级饲料训练',4);
  else queue();
 }else if(!pair()){phase('stock','模拟补证 · 重新筛选配对',4)}
 else phase('cover','正在配种 · '+color(s.colour).n,8);
}
function nextGate(){
 const r=s.run;
 const list=r.route;
 if(list[r.turn%list.length]===gateNames[4]){beginRescue();return}
 if(list[r.turn%list.length]===gateNames[3]){beginLeap(false);return}
 phase('gate','巡回 · '+list[r.turn%list.length],12);
}
function waitActivity(r){
 const idx=Math.floor(r.elapsed/7),list=s.fill.filter(a=>canFill(a,r,true));
 if(idx%2===0){
  const name=r.route[Math.floor(idx/2)%r.route.length];
  return {gate:gateNames.indexOf(name),message:'巡回 · '+name}
 }
 if(!list.length)return {message:'等待下场机遇任务'};
 const slot=list[Math.floor(idx/2)%list.length];
 return {game:slot.game,message:'空档 · '+slotTitle(slot)}
}
function waitMessage(){return s.wait?waitActivity(s.run).message:'等待领取雏鸟'}
function advance(){
 const r=s.run;if(!r)return;
 r.paused=false;
 if(inRescue(r)){advanceRescue();return}
 if(inLeap(r)){advanceLeap();return}
 switch(r.phase){
 case 'queue':
  // The offline fixture rotates only when the selected queue is random.
  r.course=r.track%4===3?(r.track>=4?4:0)+[1,2,0][r.done%3]:r.track;
  phase('race','比赛中 · '+raceName(),18);break;
 case 'race':{
  if(s.learn)s.raceHistory++;
  const place=[2,1,4,1,3,1][r.done%6],award=r.track>=4?0:Math.max(300,1050-place*124);
  s.mgp+=award;r.earned+=award;r.done++;if(place===1)r.wins++;
  addLog(raceName(),'第 '+place+' 名 · '+division(),award);if(r.track<4)updateExp(680);
  if(r.kind==='raise'){
   if(s.train&&s.sessions&&nextStat()!=null){phase('train','升级后自动训练',4);return}
   if(s.level>=50){stop('赛鸟已达到 50 级');return}
  }else if([r.done>=s.count,r.wins>=s.wins,s.level>=40][s.type]){
   stop('本轮完成 · '+r.done+' 场，'+r.wins+' 胜');return
  }
  queue();break}
 case 'train':
  if(!trainBird()&&s.sessions&&nextStat()!=null){stop('训练预算不足，预演已暂停');return}
  if(s.level>=50)stop('已完成训练');else queue();break;
 case 'stock':
  if(s.mgp<2950){stop('金碟币不足，未补证');return}
  s.mgp-=2950;addLog('自动补证','补证后重新核对羽色和属性',-2950);stop('示例背包暂无对应羽色，已暂停模拟');break;
 case 'cover':
  addLog('模拟配种','本胎已配种，等待雏鸟成长',0,-fixture.fee);phase('wait',s.wait?'机遇任务巡回':'等待雏鸟',30);break;
 case 'wait':
  if(s.wait)phase('finish','雏鸟已可领取 · 收尾当前活动',4);
  else phase('collect','正在领取雏鸟',4);break;
 case 'finish':phase('collect','正在领取雏鸟',4);break;
 case 'collect':
  addLog('领取雏鸟','下一步核对遗传属性与目标羽色');stop('已演示到领鸟，保留现役赛鸟');break;
 case 'gate':
  addLog(r.route[r.turn%r.route.length],'已完成机遇任务演示',4000);s.mgp+=4000;r.done++;
  afterFestival();break;
 case 'gap':case 'filler':
  if(r.phase==='filler'){
   const a=r.filler;
   r.counts[a.uid]=(r.counts[a.uid]||0)+1;
   if(a.game===8)s.scratchLeft--;
   if(a.game===9){s.raffleLeft--;s.tickets=Math.min(s.tickets,Math.max(1,s.raffleLeft))}
   if(a.game===10)updateExp(680);
   addLog(slotTitle(a),'空档活动已收尾 · '+r.counts[a.uid]+' 次')
  }
  if(r.stopAfter){stop('已按计划结束巡回');return}
  r.turn++;nextGate();break;
 case 'mini':{
  const a=r.game;let award=a.award;let detail=a.detail;
  if(r.page===10){
   const cost=100+50*(3-s.raffleLeft);
   if(s.mgp<cost){stop('金碟币不足');return}
   detail='选号 '+a.numbers[r.done];award=-cost;s.raffleLeft--;s.tickets=Math.min(s.tickets,Math.max(1,s.raffleLeft));
  }
  r.done++;r.earned+=award;s.mgp+=award;
  if(r.page===9)s.scratchLeft--;
  if(a.wins){let won=r.done%3!==1;if(won)r.wins++;detail+=' · '+(won?'胜':'未胜')}
  addLog(a.name,detail+' · 第 '+r.done+a.unit,award);
  if(r.page===6&&!r.triad){
   if(s.deck===0&&!s.deckCache.includes(s.opponent))s.deckCache.push(s.opponent);
   if(!r.site&&s.triadStop&&r.done===a.n)s.results[0].detail+=' · 达到掉卡目标';
  }
  if(a.machine)r.playMinutes++;
  if((a.target&&s.mgp>=a.target)||(a.machine?.mgpLimit&&s.mgp>=a.machine.mgpGoal))stop('已达到金碟币目标，停止游戏');
  else if(a.machine?.bank&&r.mini<2)stop('已模拟收手并结算');
  else if(!a.continuous&&(a.wins?r.wins:r.done)>=a.n)stop(a.name+'演示完成');
  else if(a.machine?.takeBreak&&r.playMinutes>=a.machine.playFor){r.playMinutes=0;phase('break','局间休息 · '+a.name,a.machine.restFor)}
  else if(r.page===8&&s.nextDelay>0)phase('requeue','准备下一局',s.nextDelay);
  else phase('mini',a.name+' · '+a.step,a.seconds||7);
  break}
 case 'break':case 'requeue':phase('mini',r.game.name+' · '+r.game.step,r.game.seconds||7);break;
 }
}
