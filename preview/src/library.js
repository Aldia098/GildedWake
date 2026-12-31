function libraryDialog(){
 return '<div class="row"><h2>全部功能</h2>'+sp+btn('收起菜单 '+icon('close',13),'dismiss','plain')+'</div><div class="row"><input id="finder" type="search" placeholder="搜索游戏、设置或原版名称" autocomplete="off" aria-label="搜索游戏或功能"></div><div id="menu-pins">'+favorites()+'</div>'+libraryTask()+'<div id="all-links">'+roomChooser()+'</div>'
}
function scheduleView(){
 const list=Array.from({length:s.showMore?18:6},(_,k)=>[upcoming()[k%schedule.length],k]).filter(([i])=>s.timetable[i]);
 const headingRow=heading('近期场次',link('巡回安排','page:3'));
 const rows=list.map(([i,k])=>`<div class="listitem event-line">
 <small>${String(k+1).padStart(2,'0')}</small>${img(eventArts[i],36)}<b>${eventNames[i]}</b>${sp}
 <span class="${s.gate[i]?'mint':'sub'}">${s.gate[i]?'已加入巡回':'未加入巡回'}</span>
 <b data-clock="${k}">${timeText(waitSeconds()+k*1200)}</b>
 ${btn('查看'+navArrow(),'go:'+['AirForceOne','SliceIsRight','AnyWayTheWindBlows','LeapOfFaith','Cliffhanger'][i],'plain','aria-label="查看'+eventNames[i]+'"')}</div>`).join('');
 return sheet('clock','时间表','显示与提醒',sec(headingRow,
  '<div class="note">示例时间。筛选只影响显示和提醒，巡回参加的项目在「巡回安排」设置。</div>'+
  '<div class="stack" id="upcoming">'+(rows||'<div class="agenda-empty">'+img('clock',42)+'<p>选择想看的活动，场次就会显示在这里。</p></div>')+'</div>'+
  actions(rows?btn((s.showMore?'收起后续场次':'显示更多场次'),'moreEvents'):btn('显示全部活动','allEvents'),btn('查看巡回安排','page:3','gold'))),
  '<div class="filters print-filters" role="group" aria-label="显示和提醒的活动">'+eventNames.map((n,i)=>check('showEvent'+i,n,s.timetable[i])).join('')+'</div>')+
 sec(heading('报名提醒'),check('notify','开放报名时提醒')+(s.notify?check('quiet','比赛或对局中保持安静')+check('notifySound','同时播放提示音')+(s.notifySound?field('提示音',pick('sound',soundNames))+'<span class="sub tiny">网页仅演示选择。提示音与幻卡共用。</span>':''):'')+
 fold('tournamentTimes','幻卡赛事','报名与时间',info('公开赛','等待报名 · 示例')+info('幻卡对战室大赛','开放中 · 示例')+actions(btn('进入公开赛','go:OpenTournament'),btn('进入对战室大赛','go:BattlehallCup'))))
}
function libraryTask(){
 if(!s.run)return '';
 return '<div class="current menu-run">'+btn('<i class="lamp"></i>'+taskName()+navArrow(),'task','plain')+'</div>'
}
function totals(rows=s.results){
 return {gain:rows.reduce((z,x)=>z+Math.max(x.amount,0),0),cost:rows.reduce((z,x)=>z+Math.max(-x.amount,0),0),gil:rows.reduce((z,x)=>z-(x.gil||0),0)};
}
function statsView(){
 const rows=s.logScope?s.ledger:s.results;
 const {gain,cost,gil}=totals(rows);
 const detail=rows.filter(r=>!s.logTab||(s.logTab===1?r.amount>0:r.amount<0||r.gil<0));
 const tiles=grid([stat('获得金碟币',number(gain)),stat('花费金碟币',number(cost)),stat('金碟币净变化',(gain>=cost?'+':'')+number(gain-cost)),stat('花费金币',number(gil))],'four');
 const groups=[...new Set(rows.map(x=>x.what))].map(t=>[t,rows.filter(x=>x.what===t)]).map(([name,r])=>[name,r.length,r.reduce((n,v)=>n+v.amount,0)]).sort((a,b)=>b[2]-a[2]);
 const m=Math.max(1,...groups.map(a=>Math.abs(a[2])));
 return sheet('ledger','统计','收支与游玩记录',sec(heading(s.logScope?'累计统计':'本次统计',cash(s.mgp)),field('统计范围',pick('logScope',['本次','预览累计']))+tiles+
  '<div class="row"><span class="sub tiny">仅含网页示例，刷新后清空。按住 Ctrl 可重置所选统计。</span>'+sp+btn('重置'+(s.logScope?'累计':'本次'),'resetScope','plain',rows.length?'':'disabled')+'</div>'))+
 (groups.length?sec(heading('按项目查看'),'<div class="gr by-room">'+groups.map(([name,n,amount])=>meter(name+' · '+n+' 条',(amount>0?'+':'')+number(amount),Math.abs(amount)*100/m,amount<0?'expense':'income')).join('')+'</div>'):'')+
 sec(heading('收支明细',pick('logTab',['全部记录','收入','支出'])),log(100,detail));
}
function aboutView(){
 const entries=[
  ['clock','机遇巡回','按时参加五种机遇，空档玩小游戏。'],
  ['bird','赛鸟培养','挑选配对、喂养训练，参赛升到 50 级。'],
  ['card','幻卡与街机','收集缺卡、参加锦标赛，挑战六种机台。'],
  ['lotto','更多玩法','魔光键影、多玛方城战、仙人彩与统计。']
 ];
 const thanks=rows=>'<div class="credit-grid">'+rows.map(([owner,repo,why])=>
  '<a class="credit" href="https://github.com/'+owner+'/'+repo+'" target="_blank" rel="noopener noreferrer" aria-label="打开 '+owner+'/'+repo+' 仓库"><span>'+owner+'<i> / </i><b>'+repo+'</b></span><small>'+why+'</small></a>').join('')+'</div>';
 const title='<div class="wake-intro"><img src="'+wakeTile()+'" alt="" width="72" height="72">'+
  '<div><div class="wake-name"><b>'+wake.zh+'</b><span>'+wake.en+'</span></div><p>FF14 金碟游乐场助手　·　'+wake.owner+' 维护</p></div></div>';
 const intro=title+'<div class="wake-heading">玩法一览</div><ul class="wake-features">'+entries.map(([art,name,what])=>
  '<li>'+img(art,30)+'<b>'+name+'</b><span>'+what+'</span></li>').join('')+'</ul>';
 const sources='<div class="wake-heading">致谢</div>'+thanks(wakeCredits.slice(0,2))+
  '<details class="wake-more"><summary>其他项目与组件</summary>'+thanks(wakeCredits.slice(2))+'</details>';
 return sheet('about',wake.zh,'像素导览  ·  v'+wake.version,
  '<section class="wake-about">'+intro+sources+'<div class="wake-note"><b>免费提供</b><span>这是非官方项目，使用本项目无需购买激活码。请留意冒名收费。</span>'+
  '<small>本页是离线预览，使用示例数据，不会操作游戏。代码与素材的来源及许可见仓库说明。</small></div>'+
  actions(btn('使用说明','dialog:help'),btn('返回导览图','page:0','gold'))+'</section>')
}
const galleryView=()=>s.page===12?scheduleView():s.page===13?statsView():aboutView();
document.addEventListener('input',e=>{if(e.target.id==='finder'){
 $('#all-links').innerHTML=roomChooser(e.target.value);
 $('#menu-pins').hidden=!!e.target.value.trim()
}});
document.addEventListener('keydown',e=>{
 if(e.key==='Enter'&&!e.isComposing&&e.target.id==='finder'){e.preventDefault();$('#all-links button')?.click()}
 if(e.key==='/'&&!closed&&!minimized&&!popup&&!e.target.matches('input,textarea,select')){e.preventDefault();modalFor('library')}
});
