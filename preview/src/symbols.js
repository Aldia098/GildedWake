const linkText={
 ChocoboRacing:'赛道、场数、选路与技能',ChocoboBreeding:'繁殖、训练与升级到 50 级',Timeline:'近期场次和报名提醒',GateRunner:'安排巡回和空档小游戏',
 AnyWayTheWindBlows:'移动到推荐位置',SliceIsRight:'躲开落下的竹子',AirForceOne:'自动瞄准射击',LeapOfFaith:'收集奖牌与开宝箱',Cliffhanger:'攀登平台营救雏鸟',KeyboundBrawler:'按键节奏、连战与排队',
 TripleTriad:'单人对战与停止条件',Deck:'选择牌组与管理缓存',CardTour:'寻找缺卡的对手',OpenTournament:'公开赛报名与比赛',BattlehallCup:'报名与等待时的安排',
 Mahjong:'选择牌桌、匹配与停止条件',MiniCactpot:'每日刮奖',JumboCactpot:'每周的三张彩票',
 OutOnALimb:'伐木',FinerMiner:'采矿',CuffACur:'出拳',CrystalTowerStriker:'挥锤',MonsterToss:'投篮',MooglesPaw:'抓球'
};
function deckView(){
 return sheet('deck','卡组与缓存','选牌与优化',sec(heading('卡组管理',btn('‹ 返回对战','go:TripleTriad','plain')),field('对战卡组',pick('deck',['自动选牌','当前卡组','卡组 1','卡组 2']))+
 '<div class="hand">'+[1,2,3,4,5].map((n,i)=>`<div class="playing" style="--j:${i}"><span>◆</span>${img(['flags','cup','compass','card','clock'][i],36)}<span>◆</span></div>`).join('')+'</div>'+
 '<p class="sub">以上为示例卡背。插件会在你首次挑战 NPC 后读取实际卡组。</p>'+
  (s.deck===0?fold('optimize','自动选牌设置','',field('优化方式',pick('deckFocus',['使用现有卡组','优先用缓存','总是重新计算']))+
   grid([numberField('线程数（0 为全部）','deckWorkers',s.deckWorkers,0,64),numberField('超时（分钟）','deckTimeout',s.deckTimeout,1,15)])+
   check('showDeckChat','在聊天栏显示选牌与优化消息')+check('skipCleared','跳过已击败或已集齐的对手')+check('pauseForQuest','自动执行任务时暂停优化')+'<span class="sub">离线预览只保存选择，不执行牌组优化。</span>') :'') ))+
 sec(heading('卡组缓存 · 本次预览',s.deckCache.length?btn('清空示例缓存','dialog:clearCache','plain'):''),
  s.deckCache.length?'<div class="cache-entries">'+s.deckCache.map(k=>'<span>'+fixture.opponents[k]+'</span>').join('')+'</div>':'<span class="sub">还没有记录。用自动选牌预演一次对战后会添加记录。</span>');
}
