const glyphs={
 close:'10001/01010/00100/01010/10001',arrow:'1000/1100/1110/1111/1110/1100/1000',
 home:'000010000/000111000/001111100/011111110/110000011/010000010/010111010/010101010/011101110',
 plus:'00100/00100/11111/00100/00100',
 emptyStar:'0000001000000/0000011100000/0000010100000/0000110110000/1111100011111/0100000000010/0010000000100/0001000001000/0001000001000/0010001000100/0010010100100/0010100010100/0011000001100',
 star:'000010000/000111000/000111000/111111111/011111110/001111100/011101110/011000110/010000010',
 clock:'000111000/011000110/010010010/100010001/100011101/100000001/010000010/011000110/000111000',
 log:'00000000000/00000000111/00000000111/00001110111/00001110111/11101110111/11101110111/11101110111/11101110111',
 settings:'00001110000/01101110110/01111111110/00111011100/11110001111/11100000111/11110001111/00111011100/01111111110/01101110110/00001110000',
 time:'01100110/01100110/11111111/10000001/11111111/10101001/10010101/11111111',
 flag:'11001100/11001100/10110011/10110011/11001100/10000000/10000000/10000000',
 grid:'1110111/1110111/1110111/0000000/1110111/1110111/1110111'
};
function icon(n,size=16){
 const a=glyphs[n].split('/');let d='';
 a.forEach((r,y)=>[...r].forEach((x,i)=>{if(x==='1')d+='M'+i+' '+y+'h1v1h-1z'}));
 return `<svg width="${size}" height="${size}" class="ico ${n}" viewBox="0 0 ${a[0].length} ${a.length}" fill="currentColor" shape-rendering="crispEdges" aria-hidden="true"><path d="${d}"/></svg>`
}
const cash=(v,gil=false,px=22)=>`<span class="cash ${gil?'gil':''}">${img(gil?'gil':'mgp',px)}<b>${number(v)}</b> ${gil?'金币':'金碟币'}</span>`;
const heading=(name,end='')=>tag(name,end);
const room=()=>rooms.find(r=>r[0]===({3:11,2:1,12:11}[s.page]||s.page))||({13:[13,'mgp','统计'],14:[14,'logo','关于']})[s.page];
const subtab=(links)=>`<div class="switch">${links.map(([p,t])=>btn(t,'page:'+p,p===s.page?'on':'')).join('')}</div>`;
const link=(t,k)=>btn(t+navArrow(),k,'plain');
function race(){
 return sheet('bird','陆行鸟竞赛',raceName(),sec(heading('本次比赛'),field('赛道',pick('track',tracks))+field('比赛目标',btn(goalText()+navArrow(),'dialog:goal','goal-btn'))+
 (s.type===2&&s.track>=4?'<span class="sub">练级需要经验，排队时会使用有报酬的随机赛道。</span>':'')+actions(btn('比赛设置','dialog:prefs'),btn('开始比赛','start:race','gold'))))+summary()
}
function tiles(names,art,key){
 return `<div class="items">${names.map((n,i)=>btn(img(art[i],50)+n,key+':'+i,s[key]===i?'on':'','aria-pressed="'+(s[key]===i)+'"')).join('')}</div>`
}
// Reuse the tour's own order, including repeated events and unselected slots.
function nextTour(){
 const order=upcoming(),index=order.findIndex(i=>s.gate[i]),id=order[index];
 if(index<0)return '<span class="sub">还未选择巡回活动</span>';
 return '<div class="tour-time"><span>下一场</span><b data-clock="'+index+'">'+timeText(waitSeconds()+index*1200)+'</b></div>'+
  '<div class="tour-act">'+img(gatesArt[id],32)+'<b>'+gateNames[id]+'</b></div>'
}
function tour(){
 const gaps=s.fill.map(fillRow).join('');
 return sheet('gate','自动机遇任务','巡回与空档',sec(heading('循环参加',link('活动时间表','dialog:schedule')),
 `<div class="items gates">${gateNames.map((n,i)=>check('gate'+i,img(gatesArt[i],32)+n,s.gate[i])).join('')}</div>`+
 fold('extras','其他安排','',check('retainer','空档收取并续派原探险（消耗探险币）')+check('tourney','报名开放时参加幻卡公开赛')+check('spares','打开卡包并卖出重复幻卡')+check('vip','使用金碟贵宾卡')+'<p class="sub tiny">雇员、赛事和物品操作在这里仅预览开关。</p>')+
 '<div class="tour-footer">'+check('wait','等待雏鸟期间也按此安排巡回')+btn('开始巡回','start:gate','gold',!gateList().length?'disabled':'')+'</div>'),'<div id="next-tour">'+nextTour()+'</div>')+
 sec('<div class="tags rotation-heading"><span class="tag">空档顺序</span><span class="sub">按顺序轮换。机遇任务开始或雏鸟可领取时，打完当前局再出发。</span>'+btn(icon('plus',14)+' 添加项目','dialog:fill','plain')+'</div>',
  `<div class="log">${gaps||'<div class="note">空档时原地等待。</div>'}</div>`)
}
function settings(){
 return sheet('gear','设置','导览布局',sec(heading('地图配色',link('返回地图','page:0')),theming()+check('calm','减少动态效果')+actions(btn('恢复预览初始状态','dialog:reset'),btn('关于与使用说明','page:14'))),'<div class="print-layout">'+layoutChoice()+'</div>')+
 sec(heading('运行方式'),info('交互预览','离线运行')+'<p class="sub">本文件使用示例余额、活动时间和证书。不会操作角色、消费货币或安装插件。刷新页面后重置。</p>')
}
function watching(){
 const r=s.run;
 if(s.page===11&&s.solo===4&&inRescue(r))return true;
 if(!r||r.page!==s.page)return false;
 if(s.page===4)return r.mini===s.mini;
 if(s.page===6)return !s.deckPage&&r.triad===s.triad;
 if(s.page===11)return r.solo===s.solo;
 return true
}
function live(){
 if(inRescue(s.run))return liveRescue();
 if(inLeap(s.run))return liveLeap();
 const r=s.run, racing=['race','queue'].includes(r.phase);
 const infoLine=racing?(raceActive()?'本场 ':'常规分组 ')+division()+' · 评分 '+rating():r.game?'第 '+(r.done+1)+' '+r.game.unit:'模拟进度';
 const h=sec(racing?drawScene(raceActive()?barPercent():0):'',`<div class="row live"><h2>${r.paused?'已暂停 · ':r.site?'现场 · ':''}${r.label}</h2>${sp}<span class="sub">${infoLine}</span></div><div id="monitor">${monitor()}</div>`+(r.kind==='gate'?check('after','完成当前任务后结束巡回',r.stopAfter):'')+actions(btn(r.paused?'继续':'暂停','pause'),btn('快进到下一步','advance','gold'),btn(r.site?'停止本场':'停止','stop','stop')));
 return (racing?h:sheet(...activePanel(),h))+(r.phase==='cover'?sec(tag('本胎预估'),plan()):['race','raise'].includes(r.kind)?(r.kind==='raise'&&!raising()?trainingPanel():'')+summary():sec(heading('本次进度',link('查看统计','page:13')),log(3)))
}
function draw(){
 if(closed){closedStatus();return}
 if(minimized){updateRibbon(performance.now(),true);return}
 skinApply();
 document.body.className=(s.light?'light ':'')+(s.calm?'calm':'');
 document.body.classList.toggle('in-map',s.page===0);
 $('#mast').innerHTML=header();$('#bar').innerHTML=topbar();
 $('#main').innerHTML=watching()?liveSite()+live():([hall,race,breed,tour,play,settings,play,play,play,play,play,play][s.page]||galleryView)();
 if(s.run&&!watching()&&s.page!==5){
  for(const e of document.querySelectorAll('main select,main input,main [data-act]')){
   if(/^(page:|area:|skin:|wide:|go:|dialog:(schedule|stats|log|library)|pinItem:|task|moreEvents|logPage:)/.test(e.dataset.act||'')||['logTab','logScope'].includes(e.dataset.key)||s.page===12)continue;
   e.disabled=true;e.title='请先停止当前任务';
  }
 }
 if(popup)dialogContent();
 animateGuide(true)
}
function dialogContent(){

 if(popup==='library'){$('#modal').className='library';$('#modal').innerHTML=libraryDialog();return}
 let name='',html='';
 if(popup==='goal'){name='比赛目标';html=goalLine()+actions(btn('完成','dismiss','gold'))}
 if(popup==='stats'){name='赛鸟属性';html=grid([info('羽色',feather(s.coat)),info('血统','G9'),info('评分',rating()),info('常规分组',division())])+xpBar()+birdStats()+
 info('可用训练',s.sessions+' 次')+info('技能',skills.join(' · '))}
 if(popup==='color'){
  name='选择目标羽色';
  html=`<div class="row"><input id="query" type="search" placeholder="搜索羽色" aria-label="搜索羽色">${btn('不限羽色','color:0')}</div>
  <div class="sub tiny">示例背包可配的颜色</div><div class="swatches">${fixture.colors.filter(x=>fixture.plans[x.id+'-1']).map(colorItem).join('')}</div>
  <div class="sub tiny">全部羽色 · 85</div><div id="all-colors" class="swatches">${fixture.colors.map(colorItem).join('')}</div>`
 }

 if(popup==='schedule'){
  name='机遇任务时间表';
  html='<div class="note">模拟倒计时，实际场次以游戏为准。</div>'+upcoming().map((i,k)=>`<div class="listitem">${img(eventArts[i],36)} ${eventNames[i]}${sp}<b class="mint" data-clock="${k}">${timeText(waitSeconds()+k*1200)}</b></div>`).join('')+actions(btn('完整时间表','page:12'),btn('查看巡回安排','page:3','gold'))
 }
 if(popup==='forms'){name='背包证书';html=certificateList()+actions(btn('返回培养','dismiss','gold'))}
 if(popup==='firstName'||popup==='secondName'){
   name=popup==='firstName'?'名字前半':'名字后半';
   if(book?.role!==popup)prepareBook(popup);
   html=bookShell()
 }
 if(popup==='prefs'){
  name='比赛设置';html=drivingSettings()
 }
 if(popup==='fill'){
  name='添加空档项目';
  html='<span class="sub">每点一次就加一项。相同玩法可以分别设置次数和对手。</span><div class="items fill">'+miniNames.map((n,i)=>btn(img(miniArt[i],38)+n+' '+(slotCount(i)?'×'+slotCount(i):''),'fill:'+i,slotCount(i)?'on':'')).join('')+'</div>'+actions(btn('完成','dismiss','gold'))
 }
 if(popup==='log'){
  name='本次统计';html=grid([info('金碟币净变化',cash(totals().gain-totals().cost)),info('保留明细',s.results.length+' / '+ledgerLimit+' 条')])+log(ledgerPageSize)+actions(btn('完整统计与明细','fullStats','gold'))
 }
 if(popup==='help'){
  name='使用说明';html='<p>从导览图选择玩法，点星星收藏。正在执行任务时，点顶部任务名就能回到进度。</p><p>自己进场可开启「到场自动执行」。想连续参加机遇任务，请到「巡回安排」选择活动和空档玩法。</p>'+actions(btn('关于金碟夜航','page:14','gold'))
 }
 if(popup==='clearLearning'){name='清空本次学习记录';html='<p>只清空网页预演的 '+s.raceHistory+' 场记录，实际插件数据保留。</p>'+actions(btn('返回','dialog:prefs'),btn('清空','clearLearning','stop'))}
 if(popup==='clearCache'){name='清空示例缓存';html='<p>只清空预览中的配牌记录，游戏内的缓存保持原样。</p>'+actions(btn('返回','dismiss'),btn('清空','clearCache','stop'))}
 if(popup==='reset'){name='重置预览';html='<p>清空本次记录并恢复设置，游戏内的数据不会改变。</p>'+actions(btn('返回','dismiss'),btn('重置','reset','stop'))}
 $('#modal').className=popup;
 $('#modal').innerHTML=`<div class="row"><h2>${name}</h2>${sp}${btn(icon('close',15),'dismiss','plain','aria-label="关闭"')}</div>`+html;
 if(book?.role===popup){$('#word-filter').value=book.query;wordPage(book.page)}
}
