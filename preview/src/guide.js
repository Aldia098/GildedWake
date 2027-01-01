const zones=districts,zoneById=id=>zones.find(z=>z.id===id),currentZone=()=>zones.find(z=>z.pages.includes(s.page));
const zoneInfo=key=>directory.find(r=>r[1]===key);
const tones=[['evening','夜幕金','原色的金碟夜场'],['patina','孔雀绿','铜绿与琥珀色'],['mist','暮星紫','月光与灰紫色']];
let skin=Math.max(0,tones.findIndex(v=>'#'+v[0]===location.hash.split('-')[0])),zoneId='race';
const defaultWide=document.body.dataset.startLayout==='wide';
let panoramaMode=(defaultWide&&(!location.hash||['#slice','#miner','#tour','#typing','#race','#about','#leap','#rescue','#arcade','#mahjong','#all'].includes(location.hash)))||location.hash.endsWith('-wide')||location.hash==='#wide';
const wideScreen=window.matchMedia('(min-width: 901px)');
const canUsePanorama=()=>$('#guide-frame').hasAttribute('data-sized')?$('#guide-frame').clientWidth>=901:wideScreen.matches;
const isWide=()=>panoramaMode&&canUsePanorama();
const activeSites=()=>isWide()?promenade:zones;
wideScreen.addEventListener('change',()=>{if(!s.page)draw()});
function skinApply(){
 document.body.dataset.skin=tones[skin][0];
}
function changeSkin(n){
 skin=n;
 try{history.replaceState(null,'','#'+tones[skin][0]+(panoramaMode?'-wide':''))}catch{}
 draw()
}
function layoutChoice(){
 const active=panoramaMode?1:0;
 return '<div class="layout-picker">'+['左右分栏','全景横幅'].map((label,i)=>btn('<i></i>'+label,'wide:'+i,'layoutOption '+(active===i?'on':''),'aria-pressed="'+(active===i)+'"')).join('')+'</div><span class="tiny sub">'+(canUsePanorama()?'点左上角返回导览图。':'窄窗口会把菜单自动移到地图下方。')+'</span>';
}
function theming(){return '<div class="palette-strip">'+tones.map(([,label,sub],i)=>btn(`<img src="${planImage(i)}" alt=""><span>${label}</span>`,'skin:'+i,'styleBtn '+(i===skin?'on':''),'aria-pressed="'+(i===skin)+'" title="'+sub+'"')).join('')+'</div>'}
function header(){
 return btn('<img alt="" class="seal" width="38" height="38" src="'+mark()+'"><b>'+wake.zh+'</b>','page:0','brand','aria-label="返回导览图"')+
 '<span class="offline">离线预览</span>'+sp+cash(s.mgp,false,25)+catalogHeader()+
 btn(img('ledger',22)+'<span>统计</span>','page:13','top','aria-label="统计"')+
 btn(img('gear',22)+'<span>设置</span>','page:5','top','aria-label="设置"')+miniButton()+closeKey()
}
function topbar(){
 let active=s.run&&!watching()?`<div class="current">${btn('<i class="lamp"></i>'+taskName()+navArrow(),'task','plain')}${sp}${btn('停止','stop','plain stop')}</div>`:'';
 if(!s.page)return active+favorites();
 const z=currentZone(),p=s.page;
 if(z)zoneId=z.id;
 const name=room()?.name??'设置';
 const links=p===1||p===2?subtab([[1,'比赛'],[2,'培养']]):[3,11,12].includes(p)?subtab([[12,'时间表'],[3,'巡回安排'],[11,'单项设置']]):[9,10].includes(p)?subtab([[9,'仙人微彩'],[10,'仙人彩']]):'';
 return active+`<div class="crumb">${btn('‹ 导览图','page:0','plain')}<i></i><h2>${z?z.name:name}</h2>${sp}${links}</div>`;
}
function openArea(key){
 const z=zoneById(key);if(!z)return;
 if(popup)dismiss();zoneId=key;
 if(s.page!==0){s.page=0;scrollHome();draw();return}
 document.querySelectorAll('.site').forEach(el=>el.setAttribute('aria-pressed',String(el.dataset.act==='area:'+key)));
 $('#zoneBox').innerHTML=areaBody(z);animateGuide(true);
}
function venueImage(z,cls='detail-art'){
 return '<div class="local-art '+cls+'">'+insertScene(roomArt[z.id])+'</div>'
}
// Reuse a single poster canvas. The separate favourite control must not
// select a game or restart its animation. Clearing the frame also lets a
// different scene appear in reduced motion, where every pose is zero.
function districtPreview(){
 const box=$('#zoneBox'),canvas=box?.querySelector('.postcard canvas');
 if(!canvas)return;
 const button=box.querySelector('.dest:hover')||box.querySelector('.dest:focus-visible');
 const key=button?.dataset.act.slice(3);
 const art=key==='Cliffhanger'?rescueMaps[s.rescueMap].scene:key?zoneInfo(key)[3]:roomArt[zoneId];
 const mode=button?(art==='bird'?'track':'poster'):'idle';
 if(box.dataset.inspect!==mode)box.dataset.inspect=mode;
 if(art==='bird'||canvas.dataset.feature===art)return;
 canvas.dataset.feature=art;
 delete canvas.dataset.frame
}
function areaBody(z){
 let rows=z.links.map(key=>{
  const [,k,label,pic]=zoneInfo(key);
  const badge=img(pic,40);
  const trim=isWide()&&z.links.length===1?venueImage(z,'ticket-art'):'';
  const open=btn(trim+badge+'<span><b>'+label+'</b><small>'+(onSite(key)?'到场自动执行 · 已开启':linkText[k])+'</small></span>','go:'+key,'dest','aria-label="'+label+'"');
  return '<div class="dest-entry">'+open+pinButton(key)+'</div>'
 }).join('');
 let note='';
 if(z.id==='race')note=`<div class="brief"><div class="row">${feather(s.coat)}${sp}G9　Lv.${s.level}</div>${meter('等级经验',number(s.exp)+' / '+number(s.threshold),xp()*100,'xp')}<div class="row"><span>${division()}</span>${sp}<span>可训练 ${s.sessions} 次</span></div></div>`;
 if(isWide()&&z.id==='gate')note='<div class="brief">'+info('参加活动',s.gate.filter(Boolean).length+' 项')+info('空档项目',s.fill.length+' 项')+'</div>';
 if(isWide()&&z.id==='arcade')note='<div class="brief">'+info('已加入巡回',new Set(s.fill.filter(a=>a.game<6).map(a=>a.game)).size+' / 6')+info('本次游玩',miniNames.slice(0,6).reduce((n,name)=>n+(s.reports[0][name]?.count||0),0)+' 局')+'</div>';
 if(isWide()&&z.id==='triad')note='<div class="brief">'+info('对战卡组',['自动选牌','当前卡组','卡组 1','卡组 2'][s.deck])+info('已加入巡回',slotCount(6)?'是':'否')+'</div>';
 if(z.id==='lotto')note=`<div class="brief">${info('今日微彩剩余',s.scratchLeft+' 张')+info('本周仙人彩剩余',s.raffleLeft+' 张')}</div>`;
 if(z.id==='mahjong')note='<div class="brief">'+info('当前牌桌',tourModes[s.mahjong])+info('停止条件',s.mahjongStop===2?s.minutes+' 分钟':s.rounds+(s.mahjongStop?' 次第一名':' 局'))+'</div>';
 if(z.id==='stage')note='<div class="brief">'+info('按键间隔',s.minDelay+'–'+s.maxDelay+' 毫秒')+info('连战',s.queue?'已开启':'单局')+'</div>';
 const landscape=z.id==='race'?sceneRoad(false)+'<div class="local-art postcard stable">'+insertScene('egg')+'</div>':
  isWide()&&z.links.length===1?'':venueImage(z,z.links.length>=4?'postcard gallery':'postcard');
 return `<div class="zone-heading"><h2>${z.name}</h2></div>${landscape}${note}<div class="destinations">${rows}</div>`;
}
function hall(){
 const wide=isWide(),W=wide?584:400,H=wide?200:280;
 let landmarks=activeSites().map(z=>btn(`<span class="chevron"></span><span class="zone-name">${z.name}</span>`,
  'area:'+z.id,'site site-'+z.id,`style="--x:${z.x/W*100}%;--y:${z.y/H*100}%;--w:${z.rx/W*200}%;--h:${z.ry/H*200}%;--below:${50+(z.baseline-z.y)/(z.ry*2)*100}%" aria-label="${z.name}" aria-pressed="${zoneId===z.id}" aria-controls="zoneBox"`)).join('');
 return `<div class="two ${wide?'panoramic':''}"><div class="map-holder"><div class="guide">
 <img class="map-img" width="${W}" height="${H}" src="${planImage(skin,wide)}" alt="金碟游乐场七区像素导览" draggable="false"><canvas class="park-lights" width="${W}" height="${H}" aria-hidden="true"></canvas>${landmarks}
 </div></div><aside id="zoneBox" aria-live="polite">${areaBody(zoneById(zoneId))}</aside></div>
 <footer><div class="gate-ribbon">${img('clock',26)}<span>下一场</span><b id="next-event">${eventNames[upcoming()[0]]}</b><b id="clock">${timeText(waitSeconds())}</b></div>
 ${sp}<div class="foot-menu">${btn('时间表','page:12','plain')+btn('巡回安排','page:3','plain')+(s.run?btn('返回当前任务','task','gold'):btn('开始巡回','tour','gold'))}</div></footer>`
}
function drawScene(){ return sceneRoad(true) }
function roomPoster(a,p){
 const title=p===6&&s.triad?triadModes[s.triad]:a.name;
 return displayPicture(a.art,title,p===4?a.detail:p===11?a.detail:p===6?linkText[['TripleTriad','CardTour','OpenTournament','BattlehallCup'][s.triad]]:room()?.caption||'')
}
document.addEventListener('keydown',e=>{
 if(closed||minimized||e.altKey||e.ctrlKey||e.metaKey||popup||s.page||!['ArrowUp','ArrowDown','ArrowLeft','ArrowRight'].includes(e.key))return;
 const here=activeSites().find(q=>q.id===zoneId),[x,y]=({ArrowUp:[0,-1],ArrowDown:[0,1],ArrowRight:[1,0],ArrowLeft:[-1,0]})[e.key];
 let next=activeSites().map(z=>[z,(z.x-here.x)*x+(z.y-here.y)*y,Math.abs((z.y-here.y)*x-(z.x-here.x)*y)]).filter(([,a,b])=>a>0&&a*1.75>b).sort((a,b)=>a[1]+1.7*a[2]-b[1]-1.7*b[2])[0]?.[0];
 if(next){e.preventDefault();openArea(next.id);$('.site-'+next.id).focus({preventScroll:true})}
})
