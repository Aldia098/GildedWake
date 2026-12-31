// One entry for every standard Saucy navigation target and each home shortcut.
// The native smoke test checks this list against the plugin's own navigation enum.
const directory=[
 ['大厅','Home','首页','logo',0,'','主页 大厅'],
 ['街机','OutOnALimb','孤树无援','axe',4,'mini:0','伐木 砍树'],
 ['街机','FinerMiner','矿脉探索','pick',4,'mini:1','挖矿 矿脉掘金'],
 ['街机','CuffACur','重击伽美什','punch',4,'mini:2','拳击'],
 ['街机','CrystalTowerStriker','强袭水晶塔','hammer',4,'mini:3','重击水晶塔 锤子'],
 ['街机','MonsterToss','怪物投篮','toss',4,'mini:4','篮球'],
 ['街机','MooglesPaw','莫古抓球机','claw',4,'mini:5','娃娃机 抓娃娃'],
 ['机遇任务','Timeline','时间表','clock',12,'','日程 预告 提醒'],
 ['机遇任务','GateRunner','自动机遇任务','gate',3,'','巡回 空档'],
 ['机遇任务','SliceIsRight','快刀斩魔','slice',11,'solo:1','避障'],
 ['机遇任务','AnyWayTheWindBlows','喷风中的幸存者','wind',11,'solo:2','风吹'],
 ['机遇任务','AirForceOne','空军装甲驾驶员','air',11,'solo:0','射击'],
 ['机遇任务','LeapOfFaith','虚景跳跳乐大挑战','leap',11,'solo:3','自动跳跳乐 奖牌 跳跃 SirenBox Leap of Faith'],
 ['机遇任务','Cliffhanger','小雏鸟的营救者','rescue',11,'solo:4','自动营救 小雏鸟 救援 失足 科瑞尔山 巨人柱 Cliffhanger'],
 ['其他游戏','ChocoboRacing','陆行鸟竞赛','bird',1,'','赛鸟 比赛 训练'],
 ['其他游戏','ChocoboBreeding','赛鸟培养','egg',2,'','陆行鸟 配种 训练 选育 繁殖'],
 ['其他游戏','KeyboundBrawler','魔光键影','keys',8,'','打字'],
 ['其他游戏','Mahjong','多玛方城战','mahjong',7,'','麻将'],
 ['仙人彩','MiniCactpot','仙人微彩','scratch',9,'','每日 刮刮乐'],
 ['仙人彩','JumboCactpot','仙人彩','lotto',10,'','每周 彩票'],
 ['九宫幻卡','TripleTriad','九宫幻卡','card',6,'triad:0','对战'],
 ['九宫幻卡','Deck','卡组与缓存','deck',6,'','九宫幻卡 配牌 卡牌'],
 ['九宫幻卡','CardTour','集卡之旅','compass',6,'triad:1','九宫幻卡'],
 ['九宫幻卡','OpenTournament','公开赛','flags',6,'triad:2','九宫幻卡'],
 ['九宫幻卡','BattlehallCup','幻卡对战室大赛','cup',6,'triad:3','九宫幻卡'],
 ['系统','Stats','统计','ledger',13,'','记录 收益'],
 ['系统','Settings','设置','gear',5,'','主题 语言'],
 ['系统','About','关于','about',14,'','说明 版本']
];
const getDir=q=>directory.filter(([group,k,label,pic,p,cmd,alias])=>(label+' '+alias+' '+group+' '+k).toLowerCase().includes(q.trim().toLowerCase()));
function libraryEntry([,key,label,pic]){
 const art=key==='Home'?'<img src="'+mark()+'" width="30" alt="">':img(pic,36);
 const open=btn(art+'<span>'+label+'</span>','go:'+key,'quick','title="打开'+label+'"');
 return '<div class="menu-entry">'+open+pinButton(key)+'</div>'
}
function roomChooser(q=''){
 const f=getDir(q).map(r=>['系统','大厅'].includes(r[0])?['大厅与设置',...r.slice(1)]:r),groups=[...new Set(f.map(r=>r[0]))];
 return groups.map(g=>`<div class="nav-section"><h3>${g}</h3><div class="nav-links">${f.filter(r=>r[0]===g).map(libraryEntry).join('')}</div></div>`).join('')||'<div class="note">没找到这个项目，试试“培养”或“投篮”。</div>'
}
function go(key){
 const route=zoneInfo(key);
 if(!route)return;
 if(popup)dismiss();s.page=route[4];s.open='';s.editing=false;s.deckPage=false;$('#toast').hidden=true;
 if(route[5]){
  const [prop,x]=route[5].split(':');s[prop]=+x;
 }
 s.deckPage=key==='Deck';loadArcade();
 scrollHome();draw()
}
const catalogHeader=()=>btn('<i class="hamb"></i><span>全部功能</span>','dialog:library','nav-key','title="全部功能" aria-label="全部功能"');
