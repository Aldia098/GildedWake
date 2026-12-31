// Values belong to the relevant machine or itinerary item, even after switching pages.
const numberField=(title,key,value,min,max)=>field(title,
 `<input class="guide-number" type="number" min="${min}" max="${max}" step="1" value="${value}" data-key="${key}" aria-label="${title}">`);
function machineOptions(){
 const a=s.machineOptions[s.mini];
 const stop=check('machine.mgpLimit','余额达到目标时停止',a.mgpLimit)+
 (a.mgpLimit?numberField('目标金碟币','machine.mgpGoal',a.mgpGoal,1,9999999):'');
 const rest=check('machine.takeBreak','定时休息',a.takeBreak)+
 (a.takeBreak?grid([numberField('连续游玩（分钟）','machine.playFor',a.playFor,1,1440),numberField('休息（分钟）','machine.restFor',a.restFor,1,120)])+
 '<p class="sub tiny">预演按每局 1 分钟计，休息 1 秒代表 1 分钟。</p>':'');
 const tuning=s.mini<2?grid([field('难度',pick('machine.difficulty',['仙人刺','魔界花','泰坦'],a.difficulty)),check('machine.bank','下次翻倍前收手',a.bank)])+
  grid([numberField('试探步长','machine.step',a.step,1,100),s.mini?numberField('单局赢几轮后收手','machine.maxRounds',a.maxRounds,1,99):numberField('再开一轮至少剩余（秒）','machine.minSeconds',a.minSeconds,0,120)])+
  '<div class="row">'+btn('恢复默认步长','defaultStep','plain')+'<small class="sub">'+(s.mini?'步长决定初次判断的命中范围。':'步长决定寻找最佳落点时，前几次落斧的间隔。')+'</small></div>':'';
 if(onSite())return tuning;
 return fold('machine',s.mini<2?'难度、余额与休息':'余额与休息',[a.mgpLimit?number(a.mgpGoal)+' 金碟币':'',a.takeBreak?a.playFor+' 分钟后休息':''].filter(Boolean).join(' · '),
 tuning+stop+rest+check('machine.bell','局间收取并续派原探险（消耗探险币）',a.bell));
}
function fillRow(a,k){
 const i=a.game,uid=a.uid,configurable=![8,9,11].includes(i),open=s.open==='item'+uid;
 const prefix='slot.'+uid+'.';
 const extra=i===6?grid([field('幻卡对手',pick(prefix+'opponent',fixture.opponents,a.opponent)),check(prefix+'all','集齐该对手的卡就停止',a.all)])+
 '<p class="sub tiny">示例按打满 3 局集齐计算，实际以图鉴为准。</p>':i===10?numberField('停在等级（0 为不限）',prefix+'rank',a.rank,0,50):'';
 const note=configurable?[i===6?fixture.opponents[a.opponent]:'',a.limit?'最多 '+a.limit+' 次':'不限次数',i===10&&a.rank?'到 '+a.rank+' 级':''].filter(Boolean).join(' · '):'';
 return `<div class="filler" data-slot="${uid}"><div class="listitem"><small>${String(k+1).padStart(2,'0')}</small>${img(miniArt[i],30)}
 <span class="fill-caption">${miniNames[i]}${note?'<small>'+note+'</small>':''}</span>${sp}
 ${configurable?btn(open?'收起':'设置','fold:item'+uid,'plain','aria-expanded="'+open+'"'):''}
 ${k?btn('上移','up:'+uid,'plain'):''}${k<s.fill.length-1?btn('下移','down:'+uid,'plain'):''}${btn('移除','fill:'+uid,'plain')}</div>
 ${open&&configurable?'<div class="fill-controls">'+numberField('次数上限（0 为不限）',prefix+'limit',a.limit,0,9999)+extra+'</div>':''}</div>`;
}
function toLimit(input){
 const value=Number.isFinite(input.valueAsNumber)?input.valueAsNumber:+input.min;
 return Math.max(+input.min,Math.min(+input.max,Math.trunc(value)))
}
function guideSetting(name,value){
 if(name.startsWith('ability.')){s.abilities[+name.slice(8)]=value;return true}
 if(name.startsWith('item.')){s.items[+name.slice(5)]=value;return true}
 if(name.startsWith('machine.')){s.machineOptions[s.mini][name.slice(8)]=value;return true}
 if(name.startsWith('slot.')){
  const [,uid,field]=name.split('.'),row=s.fill.find(a=>a.uid===+uid);
  if(row&&['opponent','all','rank','limit'].includes(field))row[field]=value;
  return true
 }
 if(name==='after'&&s.run){s.run.stopAfter=value;return true}
 return false
}

function drivingSettings(){
 const sprint=['留到后程','优先起跑','不使用'];
 return fold('path','选路与体力',(s.steer?'提前避障':'基础选路')+' · '+(s.dynamic?'动态体力':s.pace+'% 后加速'),
 grid([check('steer','提前绕开怪物和陷阱'),check('dynamic','根据体力调整加速')])+
 (!s.dynamic?field('加速起点（%）',count('pace',0,100)):'')+
 check('lanes','优先使用指定车道')+(s.lanes?grid([field('最左车道',count('laneMin',1,s.laneMax)),field('最右车道',count('laneMax',s.laneMin,8))]):''))+
 fold('skills','主动技能',s.use?'超级冲刺 · '+sprint[s.sprint]:'手动使用',
 check('use','自动使用主动技能')+(s.use?field('超级冲刺',pick('sprint',sprint))+
 '<div class="opt-checks">'+selectableSkills.map((t,i)=>check('ability.'+i,t,s.abilities[i])).join('')+'</div>':''))+
 fold('raceItems','赛道道具',s.items.filter(Boolean).length+' / '+s.items.length,
 '<div class="item-groups">'+['自身强化','干扰对手','稀有道具'].map((category,g)=>
  '<div class="item-group" role="group" aria-label="'+category+'"><h3>'+category+'</h3><div class="opt-checks">'+
  fixture.items.slice(g*4,g*4+4).map((t,i)=>check('item.'+(g*4+i),t,s.items[g*4+i])).join('')+'</div></div>').join('')+'</div>')+
 fold('more','更多设置','场间等待 '+s.delay+' 秒',field('赛后等待（秒）',count('delay',1,60))+field('起跳校正',pick('ping',[0,50,100,150,200,250].map(t=>t+' 毫秒')))+
 check('learn','根据实跑记录调整赛道选择')+check('raceLogs','记录比赛诊断日志')+
 (s.raceHistory?info('已学习的示例比赛',s.raceHistory+' 场')+btn('清空示例学习记录','dialog:clearLearning','plain'):'') )+
 '<small class="sub">设置可以预选。实跑路线、技能判断和日志记录由游戏内插件执行。</small>'+actions(btn('完成','dismiss','gold'))
}
function triadAdvanced(){
 return fold('cardExtras','掉卡与对战设置',s.triadBalance?number(s.triadGoal)+' 金碟币':'',
 check('triadBalance','余额达到目标时停止')+(s.triadBalance?numberField('目标金碟币','triadGoal',s.triadGoal,1,9999999):'')+
 grid([check('registerWon','登记赢得的卡牌'),check('spares','整理卡包并出售多余卡牌'),check('cardSearch','在图鉴旁显示卡牌检索'),check('autoPlayPanel','挑战 NPC 时自动开窗'),check('notifyCards','结束时提示')])+
 check('afterLogout','完成后登出角色')+check('playCardSound','结束后播放提示音')+
 (s.playCardSound?field('提示音',pick('sound',soundNames)):'')+
 '<small class="sub">预览只保存选择，不会登出角色、播放声音或整理物品。</small>');
}
