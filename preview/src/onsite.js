// Local assistance and the itinerary are independent. Opening a detail page is not a game event.
const siteKey='saucer.guide.onsite.v1.'+(defaultWide?'wide':'split');
const siteRoutes=directory.filter(([,key,,,p,sub])=>[4,7,8,9,10,11].includes(p)||key==='TripleTriad');
function currentSite(){
 return siteRoutes.find(([,key,,,p,sub])=>{
  if(p!==s.page||p===6&&s.deckPage)return false;
  if(!sub)return true;
  const [prop,id]=sub.split(':');
  return s[prop]===Number(id)
 })?.[1]
}
function readSite(){
 try{
  const data=JSON.parse(localStorage.getItem(siteKey)||'[]');
  if(Array.isArray(data))return siteRoutes.map(row=>row[1]).filter(key=>data.includes(key))
 }catch{}
 return []
}
function saveSite(){
 try{localStorage.setItem(siteKey,JSON.stringify(s.site))}catch{}
}
s.site=readSite();
const onSite=(key=currentSite())=>s.site.includes(key);
function siteInstructions(key){
 if(s.page===4)return ['打开机台','只接手你打开的这一局，不续局。','模拟打开机台'];
 if(s.page===11)return ['进场',[
  '自行报名，进入射击活动后自动瞄准。',
  s.gateMove[1]?'自行报名，进场后自动避开落下的刀刃。':'自行报名，进场后只提示落刀范围。',
  s.gateMove[2]?'自行报名，进场后自动移到安全点。':'自行报名，进场后只标出安全点。',
  '自己进入关卡后开始跳跃，可随时接手。','自己登上起跳平台后开始营救，失足后交还控制。'
 ][s.solo],'模拟进场'];
 return ({
  TripleTriad:['开始对战','自行选牌开局，自动出牌，不自动再战。','模拟开始对战'],
  Mahjong:['入座','自己入座后接手这一局，不找牌桌、不排队。','模拟入座'],
  KeyboundBrawler:['进场','自己报名后完成这一局，不排下一局。','模拟进场'],
  MiniCactpot:['打开刮奖界面','自己与店员对话后，按下方设置刮奖。','模拟打开刮奖界面'],
  JumboCactpot:['打开购券界面','自己打开购券界面后，按下方号码和张数购券。','模拟打开购券界面']
 })[key]
}
function siteSwitch(){
 const key=currentSite();
 if(!key)return '';
 const on=onSite(key),name=zoneInfo(key)[2];
 return '<button type="button" role="switch" class="site-switch" data-act="onsite:'+key+'" aria-checked="'+on+'" aria-label="'+name+' · 到场自动执行" aria-describedby="site-help"><span>到场自动执行</span><i aria-hidden="true"></i></button>'
}
function siteHint(){
 const key=currentSite();
 if(!key)return '';
 const [waiting,explain]=siteInstructions(key);
 if(!onSite(key))return '<div id="site-help" class="site-help">开启后，'+explain+'</div>';
 const next='<b>等待你'+waiting+'</b>';
 return '<div class="site-help" id="site-help">'+next+'<span>'+explain+'</span></div>'
}
function siteToggle(key){
 if(!key||popup||key!==currentSite()||s.run&&s.run.site!==key)return;
 s.site=onSite(key)?s.site.filter(item=>item!==key):s.site.concat(key);
 saveSite();
 if(s.run)stop('已关闭到场自动执行，本次演示结束');else draw();
 $('#main .site-switch')?.focus({preventScroll:true})
}
// A click here represents the game reporting a match / a machine window. No timed auto-entry.
function siteArrive(key){
 if(!key||s.run||popup||key!==currentSite()||!onSite(key))return;
 const kind=key==='LeapOfFaith'?'leapHere':key==='Cliffhanger'?'rescue':'mini';
 start(kind,key)
}
function liveSite(){
 if(!s.run?.site||currentSite()!==s.run.site)return '';
 return '<div class="site-live">'+heading('现场执行中',siteSwitch())+
  '<div class="site-help" id="site-help">关闭开关会立即交还控制。停止本场后仍可等待下次进场。</div></div>'
}
function playNow(label,disabled){
 const key=currentSite();
 return key&&onSite(key)
   ?btn(siteInstructions(key)[2],'arrive:'+key,'gold',disabled)
   :btn(label,'start:mini','gold',disabled)
}
