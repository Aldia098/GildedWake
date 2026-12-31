// Persist route keys only. An old district has no unique destination within it.
const pinKey='saucer.guide.entries.v2.'+(defaultWide?'wide':'split');
const pinnable=new Set(zones.flatMap(z=>z.links));
function readPins(){
 try{
  const ids=JSON.parse(localStorage.getItem(pinKey)||'[]');
  return Array.isArray(ids)?[...new Set(ids.filter(id=>pinnable.has(id)))]:[]
 }catch{return []}
}
function writePins(){
 try{localStorage.setItem(pinKey,JSON.stringify(s.pins))}catch{}
}
s.pins=readPins();
function pinTitle(key){
 const name=zoneInfo(key)[2];
 return (s.pins.includes(key)?'取消收藏':'收藏')+name
}
function pinIcon(key){
 return icon(s.pins.includes(key)?'star':'emptyStar',18)
}
function pinButton(key){
 if(!pinnable.has(key))return '';
 const hint=pinTitle(key);
 return btn(pinIcon(key),'pinItem:'+key,'favorite','aria-label="'+hint+'" title="'+hint+'" aria-pressed="'+s.pins.includes(key)+'"')
}
function favorites(){
 if(!s.pins.length)return '';
 return '<nav class="bookmarks" aria-label="我的收藏"><strong>'+icon('star',14)+' 我的收藏</strong>'+
  s.pins.map(key=>btn(zoneInfo(key)[2],'openPin:'+key,'bookmark')).join('')+'</nav>'
}
function favoriteItem(key){
 if(!pinnable.has(key))return;
 const saved=s.pins.includes(key);
 s.pins=saved?s.pins.filter(id=>id!==key):s.pins.concat(key);
 writePins();
 // Keep the search, keyboard focus and scroll position when toggling a result.
 const stars=document.querySelectorAll('[data-act="pinItem:'+key+'"]');
 const focus=document.activeElement;
 const modal=popup==='library'?$('#modal'):null;
 const lock=focus?.matches('.favorite')&&(modal||$('#window-content')).scrollTop>0;
 const y=lock?focus.getBoundingClientRect().top:0;
 for(const b of stars){
  b.setAttribute('aria-pressed',String(!saved));
  b.setAttribute('aria-label',b.title=pinTitle(key));
  b.innerHTML=pinIcon(key)
 }
 if(!s.page)$('#bar').innerHTML=topbar();
 if(modal)$('#menu-pins').innerHTML=favorites();
 if(lock){
  const dy=focus.getBoundingClientRect().top-y;
  (modal||$('#window-content')).scrollTop+=dy
 }
 if(!modal)toast(zoneInfo(key)[2]+(saved?'已取消收藏':'已加入首页收藏'))
}
function closeKey(){return btn(icon('close',14),'closeWindow','window-key exit-key','title="关闭窗口，任务继续运行" aria-label="关闭窗口"')}
const reopen=document.createElement('aside');
reopen.id='reopen';reopen.hidden=true;
reopen.innerHTML='<img width="44" height="44" src="'+mark()+'" alt=""><div><b>'+wake.zh+'</b><span></span></div>'+btn('重新打开','reopen','gold');
document.body.append(reopen);
let closedScroll=0;
function setWindowClosed(on){
 if(closed===on||popup)return;
 if(on){
  closedScroll=minimized?miniScroll:$('#window-content').scrollTop;
  minimized=false;miniGrab=null;miniBox.hidden=true;
  $('#toast').hidden=true
 }
 closed=on;
 document.body.classList.remove('window-small');
 document.body.classList.toggle('guide-closed',on);
 $('#app').inert=on;reopen.hidden=!on;
 draw();
 if(on)reopen.querySelector('button').focus({preventScroll:true});
 else{
  $('#window-content').scrollTop=closedScroll;
  $('#mast .fold-key')?.focus({preventScroll:true})
 }
}
function closedStatus(){
 const state=ribbonInfo();
 reopen.querySelector('span').textContent=s.run?(state.paused?'已暂停 · ':'运行中 · ')+state.name:'窗口已关闭'
}

// Only Chinese entries are offered. Keep the source identifier separate from the display position.
const hanInitials=new Map(Object.entries(fixture.nameInitials).flatMap(([letter,chars])=>[...chars].map(c=>[c,letter])));
const nameRecords=fixture.names.map((name,i)=>({name,id:fixture.nameIds[i],initial:hanInitials.get(name[0])||'#'}));
const nameById=new Map(nameRecords.map(row=>[row.id,row.name]));
const wordCount=40;
function wordRange(rows){
 const letters=rows.map(r=>r.initial).sort();
 return letters[0]===letters.at(-1)?letters[0]:letters[0]+'-'+letters.at(-1)
}
let book=null;
function prepareBook(role){
 const choice=role==='firstName'?s.nameFirst:s.nameSecond;
 book={role,choice,page:0,query:'',entries:[]};
 findWords('');
 book.page=Math.floor(Math.max(0,book.entries.findIndex(x=>x.id===choice))/wordCount)
}
function findWords(query){
 book.query=query;
 const part=query.trim().toUpperCase();
 book.entries=nameRecords.filter(row=>row.name.includes(part)||row.initial===part);
 book.pages=Math.ceil(book.entries.length/wordCount);
 book.ranges=Array.from({length:book.pages},(_,i)=>wordRange(book.entries.slice(i*wordCount,(i+1)*wordCount)))
}
function bookShell(){
 const single=book.role==='firstName';
 return '<div class="word-search"><input type="search" id="word-filter" placeholder="中文词条或拼音首字母" autocomplete="off" aria-label="搜索名字词条">'+
  btn(single?'随机':'不加后半','selectName:0',book.choice?'':'on')+
  '</div><div id="word-hint" class="sub tiny" role="status"></div><div class="name-list" id="name-options"></div><div id="word-pager"></div>'
}
function wordPage(page,focus=''){
 if(!book||book.role!==popup)return;
 book.page=Math.max(0,Math.min(book.pages-1,page));
 const start=book.page*wordCount,total=book.entries.length,rows=book.entries.slice(start,start+wordCount);
 $('#word-hint').textContent=total?(number(start+1)+' – '+number(start+rows.length)+' / '+number(total)+' 个词条'):'没有匹配的词条';
 const list=$('#name-options');
 list.innerHTML=rows.map(({name,id})=>btn(name,'selectName:'+id,'name-opt'+(id===book.choice?' on':''),'aria-pressed="'+(id===book.choice)+'"')).join('')||
  '<div class="word-empty">换个字试试，或'+btn('查看全部','clearWords','plain')+'</div>';
 list.scrollTop=0;
 const pages=book.ranges.map((range,i)=>{
  return '<option value="'+i+'" '+(i===book.page?'selected':'')+'>'+(i+1)+' / '+book.pages+'　'+range+'</option>'
 }).join('');
 const pager=$('#word-pager');
 pager.hidden=!total;
 const turn=(label,cmd,off)=>btn(icon('arrow',11)+'<span>'+label+'</span>',cmd,'','aria-label="'+label+'" title="'+label+'"'+(off?' disabled':''));
 pager.innerHTML=turn('上一页','wordPrev',book.page===0)+
  '<select aria-label="跳到指定页" id="word-index">'+pages+'</select>'+
  turn('下一页','wordNext',book.page+1>=book.pages);
 if(focus){
  const b=pager.querySelector('[data-act="'+focus+'"]:not(:disabled)')||$('#word-index');
  b.focus({preventScroll:true})
 }
}
function searchWords(value){
 findWords(value);wordPage(0)
}
document.addEventListener('keydown',ev=>{
 if(!book||book.role!==popup||ev.defaultPrevented||ev.isComposing||ev.target.id==='word-index')return;
 if(ev.key==='PageUp'||ev.key==='PageDown'){
  ev.preventDefault();wordPage(book.page+(ev.key==='PageDown'?1:-1))
 }
});
