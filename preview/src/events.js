{ const icon=document.createElement('link'); icon.rel='icon';icon.href=wakeTile();document.head.append(icon) }
function dismiss(){popup='';$('#modal').close()}
function showRun(){if(popup)dismiss();const r=s.run;s.page=r?.page??0;if(r){s.mini=r.mini;s.triad=r.triad;s.solo=r.solo;loadArcade()}s.deckPage=false;s.open='';scrollHome();draw()}
function modalFor(id){
 if(closed)return;
 if(id==='firstName'||id==='secondName')prepareBook(id);
 popup=id;dialogContent();if(!$('#modal').open)$('#modal').showModal();$('#modal').scrollTop=0;if(id==='stats')animateGuide(true);if(id==='library')$('#finder').focus();
 if(book?.role===id)$('#word-filter').focus()
}
function action(cmd){
 const [a,k]=cmd.split(':'),i=Number(k);
 switch(a){
 case 'closeWindow':setWindowClosed(true);return;
 case 'reopen':setWindowClosed(false);return;
 case 'minimize':miniToggle(true);return;
 case 'restore':miniToggle(false);return;
 case 'area':openArea(k);return;
 case 'logPage':s.logPage=i;break;
 case 'fullStats':dismiss();s.logScope=s.logPage=s.logTab=0;action('page:13');return;
 case 'skin':changeSkin(i);return;
 case 'wide':panoramaMode=!!i;changeSkin(skin);return;
 case 'pinItem':favoriteItem(k);return;
 case 'openPin':if(s.pins.includes(k))go(k);return;
 case 'dialog':modalFor(k);return;
 case 'go':go(k);return;
 case 'dismiss':dismiss();draw();return;
 case 'clearCache':s.deckCache=[];dismiss();toast('已清空示例卡组缓存');break;
 case 'page':if(popup)dismiss();s.page=i;loadArcade();s.deckPage=false;s.open='';s.editing=false;$('#toast').hidden=true;scrollHome();break;
 case 'edit':s.editing=!s.editing;break;
 case 'tour':s.page=3;s.editing=false;scrollHome();draw();start('gate');return;
 case 'roll':s.lottoNumbers=s.lottoNumbers.map((n,k)=>k<3-s.raffleLeft?n:String((Number(n)+1+Math.floor(Math.random()*9999))%10000).padStart(4,'0'));break;
 case 'moreEvents':s.showMore=!s.showMore;break;
 case 'allEvents':s.timetable.fill(true);s.showMore=false;break;
 case 'task':showRun();return;
 case 'reset':dismiss();clearTimeout(toastTimer);$('#toast').hidden=true;s=initial();writePins();saveSite();resetFrame();scrollHome();zoneId='race';panoramaMode=defaultWide;openedAt=performance.now();lastSlot=0;changeSkin(0);return;
 case 'advance':advance();return;
 case 'rescueTake':takeRescue();return;
 case 'rescueResume':resumeRescue();return;
 case 'rescueSkip':if(inRescue(s.run)&&s.run.kind==='gate'&&!s.run.awarded)finishRescue(false,'本场已跳过');return;
 case 'giveBack':if(inLeap(s.run)&&s.run.phase==='leapRun'){s.run.frozenClock=performance.now()-stageStamp;s.run.paused=false;s.run.phase='leapHold';s.run.label='已交还控制';draw()}return;
 case 'leapContinue':if(s.run?.phase==='leapHold'){s.run.phase='leapRun';s.run.label='自动跳跃 · 收集奖牌';s.run.paused=false;lastUpdate=performance.now();draw()}return;
 case 'leapSkip':if(inLeap(s.run)&&s.run.kind==='gate')afterFestival();return;
 case 'stop':if(popup)dismiss();stop();return;
 case 'onsite':siteToggle(k);return;
 case 'arrive':siteArrive(k);return;
 case 'start':start(k);return;
 case 'pause':s.run.paused=!s.run.paused;s.run.frozenClock=performance.now()-stageStamp;lastUpdate=performance.now();break;
 case 'mini':case 'solo':s[a]=i;s.open='';loadArcade();break;
 case 'targetStat':s.trainStats=s.trainStats.includes(i)?s.trainStats.filter(x=>x!==i):s.trainStats.concat(i).sort((x,y)=>x-y);break;
 case 'color':s.colour=i;s.allowLessons=false;dismiss();break;
 case 'fold':s.open=s.open===k?'':k;break;
 case 'wordPrev':wordPage(book.page-1,'wordPrev');return;
 case 'wordNext':wordPage(book.page+1,'wordNext');return;
 case 'clearWords':$('#word-filter').value='';searchWords('');$('#word-filter').focus();return;
 case 'selectName':
  if(i!==0&&!nameById.has(i))return;
  if(popup==='firstName'){s.nameFirst=i;if(!i)s.nameSecond=0}else if(popup==='secondName')s.nameSecond=i;
  dismiss();break;
 case 'defaultStep':s.machineOptions[s.mini].step=10;break;
 case 'clearLearning':s.raceHistory=0;popup='prefs';s.open='more';break;
 case 'fill':{
  if(popup==='fill'){appendSlot(i);break}
  const n=s.fill.findIndex(slot=>s.page===3?slot.uid===i:slot.game===i);
  if(n>=0){s.fill.splice(n,1);if(s.open==='item'+i)s.open=''}else if(s.page!==3)appendSlot(i);
  if(s.page!==3)toast(slotCount(i)?'已加入巡回空档':'已从巡回移除');
  break}
 case 'down':case 'up':{
  const n=s.fill.findIndex(item=>item.uid===i),j=n+(a==='down'?1:-1);
  if(n>=0&&j>=0&&j<s.fill.length)[s.fill[n],s.fill[j]]=[s.fill[j],s.fill[n]];
  break}
 case 'inc':case 'dec':{
 const [min,max]=({pace:[0,100],delay:[1,60],laneMin:[1,s.laneMax],laneMax:[s.laneMin,8],covers:[1,12],permits:[1,40],tickets:[1,s.raffleLeft],minDelay:[100,2000],maxDelay:[s.minDelay,2000],nextDelay:[0,60],minutes:[1,1440]})[k]||[1,99];
 const step=['minDelay','maxDelay'].includes(k)?10:k==='minutes'?5:1;
 s[k]=Math.max(min,Math.min(max,s[k]+(a==='inc'?step:-step)));
 if(k==='covers'||k==='permits')s.allowLessons=false;
 if(k==='rounds')s.playCounts[counterId()]=s.rounds;
 if(k==='minDelay')s.maxDelay=Math.max(s.minDelay,s.maxDelay);break}
 default:return
 }
 draw();
}
document.addEventListener('click',ev=>{
 const b=ev.target.closest('[data-act]');
 if(b?.dataset.act==='resetScope'){
  if(!ev.ctrlKey){toast('按住 Ctrl 再点一次，只会重置所选预览统计');return}
  if(s.logScope)s.ledger=[];else s.results=[];
  s.reports[s.logScope]={};s.logTab=s.logPage=0;
  draw();toast('所选预览统计已重置');return
 }
 if(b&&!b.disabled)action(b.dataset.act);
 if(ev.target===$('#modal')){const r=ev.target.getBoundingClientRect();if(ev.clientX<r.left||ev.clientY<r.top||ev.clientX>r.right||ev.clientY>r.bottom)dismiss()}
});
document.addEventListener('change',ev=>{
 let x=ev.target,key=x.dataset.key;
 if(x.id==='word-index'){wordPage(+x.value,'index');return}
 if(!key)return;
 const value=x.type==='checkbox'?x.checked:x.type==='number'?toLimit(x):+x.value;
 if(guideSetting(key,value)){draw();return}
 if(['mode','perfect','hereditary','learned','buy','covers','permits'].includes(key))s.allowLessons=false;
 if(key==='arcadeLimit')s.stops[s.mini]=value;
 else if(key==='gateMove')s.gateMove[s.solo]=value;
 else if(key.startsWith('gate'))s.gate[+key.slice(-1)]=value;
 else if(key.startsWith('showEvent'))s.timetable[+key.slice(-1)]=value;
 else s[key]=value;
 if(key==='logScope'||key==='logTab')s.logPage=0;
 if(key==='triad')loadArcade();
 if(key==='lottoMode'&&!s.lottoMode)s.lottoNumbers=s.lottoNumbers.map(x=>x.padStart(4,'0'));
 draw();const fresh=document.querySelector((popup?'#modal ':'#main ')+'[data-key="'+key+'"]');fresh?.focus({preventScroll:true});
});
document.addEventListener('input',e=>{
 if(e.target.hasAttribute('data-ticket')){
  const box=e.target;box.value=box.value.replace(/\D/g,'').slice(0,4);
  s.lottoNumbers[+box.dataset.ticket]=box.value;
  $('#main [data-act="start:mini"],#main [data-act="arrive:JumboCactpot"]').disabled=!validTickets();
  $('#ticket-help').textContent=validTickets()?'号码已填好。':'每张需填满四位数字。';return
 }
 if(e.target.id==='word-filter'){searchWords(e.target.value);return}
 if(e.target.id!=='query')return;
 const choices=fixture.colors.filter(x=>x.n.includes(e.target.value.trim()));
 $('#all-colors').innerHTML=choices.map(colorItem).join('')||'<span class="sub">找不到这个羽色</span>';
});
$('#modal').addEventListener('cancel',()=>{popup=''});
let lastSlot=0;
function tick(){
 const now=performance.now(),r=s.run,dt=Math.min(1,(now-lastUpdate)/1000);lastUpdate=now;
 const clock=$('#clock');
 if(lastSlot!==slot()){
  lastSlot=slot();
  if(clock)$('#next-event').textContent=eventNames[upcoming()[0]];
  if(popup==='schedule')dialogContent();
  const ticket=$('#next-tour');if(ticket)ticket.innerHTML=nextTour();
  if((s.page===12||s.page===11&&s.solo>=3&&!s.run)&&!popup)draw();
  if(s.notify&&(!s.quiet||!s.run)&&s.timetable[schedule[(slot()+schedule.length-1)%schedule.length]])toast('模拟报名开放 · '+eventNames[schedule[(slot()+schedule.length-1)%schedule.length]]);
 }
 if(clock)clock.textContent=timeText(waitSeconds());
 document.querySelectorAll('[data-clock]').forEach(el=>el.textContent=timeText(waitSeconds()+Number(el.dataset.clock)*1200));
 if(!r||r.paused||popup||document.hidden||leapWaiting(r)||r.phase==='rescueHold')return;
 r.elapsed+=dt;
 if(r.elapsed>=r.duration+(r.phase==='race'?.88:0)){advance();return}
 if(minimized||closed)return;
 const m=$('#monitor'),stamp=r.phase+'|'+barPercent()+'|'+Math.ceil(r.duration-r.elapsed);
 if(m&&m.dataset.state!==stamp){m.innerHTML=monitor();m.dataset.state=stamp;if(!raceActive())refreshMeters(now-stageStamp,s.calm)}
}
// Only this explicit local preview link starts an example. Game clients have no URL control.
if(location.hash==='#mini'){s.page=1;draw();start('race');miniToggle(true)}
else if(location.hash==='#slice')go('SliceIsRight');
else if(location.hash==='#miner')go('FinerMiner');
else if(location.hash==='#rescue')go('Cliffhanger');
else if(location.hash==='#leap')go('LeapOfFaith');
else if(location.hash==='#race')go('ChocoboRacing');
else if(location.hash==='#tour')go('GateRunner');
else if(location.hash==='#typing')go('KeyboundBrawler');
else if(location.hash==='#about')go('About');
else if(location.hash==='#arcade')go('CrystalTowerStriker');
else if(location.hash==='#mahjong')go('Mahjong');
else draw();
if(location.hash==='#all')modalFor('library');
let lastFrame=0,priorTick=0;
function spin(at){
 const refresh=raceActive()&&!s.run.paused?1000/50:180;
 if(at-priorTick>=refresh){priorTick=at;tick()}
 if(at-lastFrame>=32||raceActive()){animateGuide(false,at);lastFrame=at}
 requestAnimationFrame(spin)
}
requestAnimationFrame(spin);
document.addEventListener('visibilitychange',()=>{lastUpdate=performance.now();if(!document.hidden)animateGuide(true)});
document.addEventListener('keydown',e=>{
 if(closed||e.defaultPrevented||e.repeat||e.altKey||e.ctrlKey||e.metaKey||popup||!(s.run?.phase==='leapRun'||canTakeRescue(s.run))||(!minimized&&!watching())||e.target.closest('input,select,textarea,[contenteditable=true]'))return;
 if(!['ArrowLeft','ArrowRight','ArrowUp','ArrowDown'].includes(e.key))return;
 e.preventDefault();action(inRescue(s.run)?'rescueTake':'giveBack')
});
