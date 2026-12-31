// Every activity keeps its own settings when using the quick menu.
const counterId=()=>({4:s.mini,6:6+s.triad,7:10,8:11})[s.page];
function loadArcade(){
 const id=counterId();
 if(id!=null)s.rounds=s.playCounts[id];
}
const activeNumbers=()=>s.lottoNumbers.slice(3-s.raffleLeft,3-s.raffleLeft+s.tickets);
const validTickets=()=>activeNumbers().every(x=>/^\d{4}$/.test(x));
const lottoFee=()=>activeNumbers().reduce((cost,_,i)=>cost+100+50*(3-s.raffleLeft+i),0);
function lottery(){
 if(!s.raffleLeft)return '<p class="mint">本周 3 张彩票均已购入。</p>';
 const input=s.lottoMode?
 activeNumbers().map((n,i)=>`<label class="ticket-input">第 ${4-s.raffleLeft+i} 张<input type="text" maxlength="4" inputmode="numeric" data-ticket="${3-s.raffleLeft+i}" aria-label="第 ${4-s.raffleLeft+i} 张号码" value="${n}" pattern="[0-9]{4}"></label>`).join(''):
 activeNumbers().map(n=>`<div class="number-ticket">${[...n.padStart(4,'0')].map(v=>'<b>'+v+'</b>').join('')}</div>`).join('');
 return grid([field('选号方式',pick('lottoMode',['随机选号','指定四位号码'])),field('购买张数',count('tickets',1,s.raffleLeft))])+
 '<div class="row ticket-pack">'+input+sp+btn('换一组','roll')+'</div>'+
 '<div class="row sub">剩余 '+s.raffleLeft+' 张 · 本次预计 '+cash(lottoFee())+sp+'<span class="tiny" id="ticket-help">'+(s.lottoMode?'可以从 0 开头，每张填满四位。':'演示价格按第 1 至 3 张分别为 100、150、200 金碟币。')+'</span></div>';
}
function gamePlan(){
 const g=(name,art,award,detail,step,n=s.rounds,unit='局',extra={})=>({name,art,award,detail,step,n,unit,...extra});
 switch(s.page){
  case 4:return g(miniNames[s.mini],miniArt[s.mini],[400,320,80,100,125,80][s.mini],['砍伐树木','寻找矿脉','把握出拳时机','蓄力敲击','瞄准篮筐','抓取小球'][s.mini],'正在游戏',s.rounds,'局',{continuous:!s.stops[s.mini],machine:{...s.machineOptions[s.mini]}});
  case 6:return g('九宫幻卡',['card','compass','flags','cup'][s.triad],120,[['自动选牌','当前卡组','卡组 1','卡组 2'][s.deck]+' · '+['NPC 对战','首次掉卡','集齐卡牌'][s.triadStop], '集卡之旅 · 每名对手最多 '+s.matchLimit+' 局','公开赛 · 开放时自动报名','对战室大赛 · '+(s.playNpcs?'空档挑战 NPC':'等待匹配')][s.triad],'对局中',s.triad===1?Math.min(3,s.matchLimit):s.triad===2?3:s.triad===3?3:[s.rounds,2,3][s.triadStop],'局',{wins:!s.triad&&!s.triadStop&&s.winsOnly,target:!s.triad&&s.triadBalance?s.triadGoal:0});
  case 7:return g('多玛方城战','mahjong',300,tourModes[s.mahjong],'对局中',s.mahjongStop===2?Math.ceil(s.minutes/15):s.rounds,'局',{wins:s.mahjongStop===1});
  case 8:return g('魔光键影','keys',180,(s.queue?'连战':'单局')+' · '+s.minDelay+'–'+s.maxDelay+' 毫秒 / 字','挑战中',s.queue?s.rounds:1,'局',{continuous:s.queue&&!s.fixedKeyboard,seconds:Math.min(18,Math.max(4,(s.minDelay+s.maxDelay)*.016))});
  case 9:return g('仙人微彩','scratch',360,'选择收益较高的连线','刮奖中',s.auto?s.scratchLeft:Math.min(s.scratchLeft,1),'张');
  case 10:return g('仙人彩','lotto',0,'模拟选号 '+activeNumbers().join('、'),'核对号码',Math.min(s.raffleLeft,s.tickets),'张',{numbers:activeNumbers()});
  case 11:return g(gateNames[s.solo],gatesArt[s.solo],4000,s.solo===0?'自动瞄准目标':s.gateMove[s.solo]?'开启自动移动':'只提供提示','参与中',1,'场')
 }
}
function cardOptions(rounds){
 const choices=field('玩法',pick('triad',triadModes));
 let form='';
 if(!s.triad)form=grid([choices,field('卡组',pick('deck',['自动选牌','当前卡组','卡组 1','卡组 2']))])+
 field('停止条件',pick('triadStop',['指定局数或胜场','首次获得卡牌','集齐该对手的卡牌']))+
 (s.triadStop?((s.triadStop===2?check('onlyMissing','只统计未拥有的卡牌'):'')+'<small class="sub">预演用 '+(s.triadStop===1?'2':'3')+' 局展示达到目标的效果。</small>'):grid([field(s.winsOnly?'目标胜场':'游玩局数',count('rounds')),check('winsOnly','只计算胜场')]))+triadAdvanced();
 if(s.triad===1)form=grid([choices,field('每名对手的局数上限',count('matchLimit'))])+
 '<p class="sub">按缺少的卡片寻找对手，达到上限后换人。预览只展示第一位对手。</p>';
 if(s.triad===2)form=choices+'<p class="sub">报名开放时参加公开赛。预览演示一轮三局。</p>';
 if(s.triad===3)form=choices+check('playNpcs','等待大会时与 NPC 对战')+'<p class="sub">报名后进入对战室。预览演示三局。</p>';
 return form
}
function play(){
 if(s.deckPage&&s.page===6)return deckView();
 const a=gamePlan(),p=s.page;
 let form='',label='开始游戏',settings='',idx=({4:s.mini,6:6,7:7,9:8,10:9})[p];
 const rounds=field('游玩局数',count('rounds'));
 if(p===4){
  settings='<div class="cabinets">'+tiles(miniNames.slice(0,6),miniArt,'mini')+'</div>';
  form=grid([check('arcadeLimit','打完指定局数后停止',s.stops[s.mini]),s.stops[s.mini]?rounds:info('停止方式',s.machineOptions[s.mini].mgpLimit?'达到金碟币目标':'手动停止')])+machineOptions();
 }else if(p===11){
  settings=sec(heading('单项活动',link('时间表','page:12')),tiles(gateNames,gatesArt,'solo'));
  if(s.solo===3)return leapView(settings);
  if(s.solo===4)return rescueView(settings);
  form=s.solo===0?'':check('gateMove',s.solo===1?'自动避开落下的刀刃':'自动前往推荐安全点',s.gateMove[s.solo]);
  label='参加这场活动'
 }else if(p===6){
  form=cardOptions(rounds)+(!s.triad?actions(link('卡组与缓存','go:Deck')):'');label=['开始对战','开始集卡','参加公开赛','报名大赛'][s.triad]
 }else if(p===7){
  form=grid([field('选择牌桌',pick('mahjong',tourModes)),field('停止条件',pick('mahjongStop',['完成指定局数','获得指定次数的第一名','达到指定时长']))])+
  (s.mahjongStop===2?field('时长（分钟）',count('minutes',1,1440))+'<p class="sub">到点后打完当前局。演示按每局 15 分钟计。</p>':s.mahjongStop?field('目标第一名次数',count('rounds')):rounds);form+=fold('rating','段位设置','',check('resetLow','评分低于 1500 时重置段位与评分')+'<p class="sub tiny">游戏内会重新计算段位并保留最高评分，本页只预览设置。</p>');label='开始对局'
 }else if(p===8){
  form=grid([check('queue','结束后自动排下一局'),s.queue&&s.fixedKeyboard?rounds:info('本次目标',s.queue?'持续挑战':'单局挑战')])+
  fold('typing','按键与排队',s.minDelay+'–'+s.maxDelay+' 毫秒 / 字',check('openKeyboard','开局时自动打开面板')+(s.queue?check('fixedKeyboard','按指定局数停止'):'')+grid([field('最快（毫秒）',count('minDelay',100,2000)),field('最慢（毫秒）',count('maxDelay',s.minDelay,2000))])+(s.queue?field('场间等待（秒）',count('nextDelay',0,60)):'')+check('stopAtCap','达到魔光币上限后停止')+'<p class="sub tiny">插件从背包读取上限。这里仅预演按键节奏。</p>');label='开始挑战'
 }else if(p===9){
  form=grid([info('今日剩余',s.scratchLeft+' 张'),check('auto','一次刮完剩余的券')]);label=a.n?'开始刮奖':'今日已刮完'
 }else if(p===10){
  form=lottery();label=a.n?'模拟购券':'本周已购完'
 }
 const layout=roomPoster(a,p);
 if(onSite()){
  if(p===4)form=machineOptions();
  if(p===6)form=field('玩法',pick('triad',triadModes))+actions(link('卡组与缓存','go:Deck'));
  if(p===7)form='';
  if(p===8)form=check('openKeyboard','开局时自动打开面板')+grid([field('最快（毫秒）',count('minDelay',100,2000)),field('最慢（毫秒）',count('maxDelay',s.minDelay,2000))])
 }
 return settings+'<div class="game-sheet">'+layout+sec(heading(p===11||p===4?a.name:p===6?'幻卡模式':'本次安排',siteSwitch()),siteHint()+form+actions(onSite()||idx==null?link('巡回安排','page:3'):slotCount(idx)>1?btn('管理巡回 × '+slotCount(idx),'page:3'):btn(slotCount(idx)?'从巡回移除':'加入巡回空档','fill:'+idx),playNow(label,a.n&&!(p===10&&s.lottoMode&&!validTickets())?'':'disabled')))+'</div>'+
 sec(heading('最近记录',link('全部统计','page:13')),log(3,s.results.filter(r=>r.page===p&&(p!==4||r.what===a.name))))
}
