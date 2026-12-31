const {chromium}=require('playwright-core'),fs=require('node:fs'),path=require('node:path'),url=require('node:url'),assert=require('node:assert/strict');
const out=name=>path.resolve(__dirname,'../'+name);
const openURL=(layout='像素导览')=>url.pathToFileURL(out('金碟夜航-'+layout+'.html')).href;
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true,args:['--disable-background-networking','--disable-default-apps','--disable-sync']});
 try{
 const errors=[];
 const page=async(width=1180,height=768,layout,hash='')=>{
  const p=await browser.newPage({offline:true,viewport:{width,height}});
  p.on('pageerror',e=>{errors.push(String(e));console.log(String(e).slice(0,170))});
  p.on('request',r=>{if(!/^file:|^data:/.test(r.url()))errors.push(r.url())});
  await p.goto(openURL(layout)+hash);await p.evaluate(()=>document.fonts.ready);
  p.setDefaultTimeout(3000);return p
 };

 const click=async(p,cmd,target='')=>{
  const root=target || (await p.locator('dialog[open]').count()?'dialog[open] ':'');
  await p.locator(root+'[data-act="'+cmd+'"]:visible').first().click()
 };
 const courseNames=['荒野大道','太阳海岸','恬静小路','随机赛道'];
 const pictures=['bird','bird-coast','bird-forest','bird-random'];
 const layouts=['像素导览','全景横幅'];
 for(const layout of layouts){
  const p=await page(1240,836,layout);
  const act=(id,root)=>click(p,id,root);
  const home=()=>act('page:0','#mast ');
  const open=async key=>{await act('dialog:library');await act('go:'+key)};
  const read=async fn=>p.evaluate(fn);
  // Only actual children can be saved. Neither half of a directory row starts a game.
  const areas=await read(()=>zones.map(({id,links})=>({id,links})));
  const targets=areas.flatMap(z=>z.links);
  const routes=await read(()=>directory);
  const verifyRoute=async key=>{
   const [,,,,page,setting]=routes.find(row=>row[1]===key);
   const [prop,value]=setting?setting.split(':'):[null,null];
   assert.deepEqual(await p.evaluate(prop=>[s.page,s.deckPage,prop?s[prop]:null,popup,s.run],prop),[page,key==='Deck',prop?+value:null,'',null],key)
  };
  assert.equal(areas.length,7);assert.equal(new Set(targets).size,24);
  await p.evaluate(()=>{
   const list=zones.map(a=>a.id);
   localStorage.setItem(pinKey.replace('entries.v2','areas.v1'),JSON.stringify(list));
   localStorage.setItem(pinKey,JSON.stringify([...list,'Home','Debug','Settings','bad','CardTour','CardTour']));
  });
  await p.reload();await p.evaluate(()=>document.fonts.ready);
  assert.deepEqual(await read(()=>s.pins),['CardTour']);
  await act('dialog:library');await p.fill('#finder','集卡');
  await act('pinItem:CardTour');assert.equal(await p.inputValue('#finder'),'集卡');
  assert.deepEqual(await read(()=>[popup,s.page,s.run,s.pins,document.activeElement.dataset.act]),['library',0,null,[],'pinItem:CardTour']);
  await act('dismiss');
  for(const {id,links} of areas){
   await act('area:'+id,'.guide ');
   assert.equal(await p.locator('#zoneBox .zone-heading button').count(),0);
   assert.equal(await p.locator('#zoneBox .favorite').count(),links.length);
   for(const key of links){
    await act('pinItem:'+key,'#zoneBox ');
    assert.equal(await p.locator('#zoneBox [data-act="pinItem:'+key+'"]').getAttribute('aria-pressed'),'true');
    assert.deepEqual(await read(()=>[s.page,zoneId,s.run]),[0,id,null]);
   }
  }
  await p.reload();await p.evaluate(()=>document.fonts.ready);
  assert.deepEqual(await read(()=>s.pins),targets);
  assert.equal(await p.locator('#bar .bookmark').count(),24);
  for(const key of targets){
   await act('openPin:'+key,'#bar ');await verifyRoute(key);await home();
  }
  await act('dialog:library');
  assert.equal(await p.locator('#modal .bookmarks .bookmark').count(),24);
  assert.equal(await p.locator('#all-links .quick').count(),28);
  assert.equal(await p.locator('#all-links .favorite[aria-pressed=true]').count(),24);
  assert.equal(await p.locator('#modal :is([data-act^="quick:"],[data-act^="start:"],.quick-start)').count(),0);
  assert.doesNotMatch(await p.locator('#modal').innerText(),/开始|快捷启停/);
  const racingGroup=await read(()=>Array.from($('[data-act="go:ChocoboRacing"].quick').closest('.nav-links').querySelectorAll('.quick'),b=>b.dataset.act));
  assert.deepEqual(racingGroup.slice(0,2),['go:ChocoboRacing','go:ChocoboBreeding']);
  await p.fill('#finder','怪物投篮');
  assert.equal(await p.locator('#modal .bookmarks').isVisible(),false);
  await p.keyboard.press('Enter');await verifyRoute('MonsterToss');
  for(const key of targets){
   await act('dialog:library');await act('openPin:'+key);await verifyRoute(key)
  }
  await act('dialog:library');
  for(const key of targets)await act('pinItem:'+key);
  assert.deepEqual(await read(()=>[s.pins,s.run,popup]),[[],null,'library']);
  await p.reload();await p.evaluate(()=>document.fonts.ready);
  assert.equal(await p.locator('#bar .bookmarks').count(),0);
  for(const [,key] of routes){await open(key);await verifyRoute(key)}
  // Search, add and visit another pin while a paused game is in progress.
  await open('MonsterToss');await act('start:mini');await act('pause');
  await act('dialog:library');await p.fill('#finder','培养');
  await act('pinItem:ChocoboBreeding');
  assert.equal(await p.inputValue('#finder'),'培养');
  assert.equal(await p.locator('#menu-pins').isVisible(),false);
  await p.fill('#finder','');
  assert.equal(await p.locator('#modal [data-act="stop"]').count(),0);
  await act('openPin:ChocoboBreeding');
  assert.deepEqual(await read(()=>[s.page,s.run.game.art,s.run.paused]),[2,'toss',true]);
  await home();await act('pinItem:ChocoboBreeding','#zoneBox ');
  await act('dialog:library');await act('task');
  assert.deepEqual(await read(()=>[s.page,s.run.game.art,s.run.paused]),[4,'toss',true]);await act('stop');
  await open('GateRunner');
  assert.equal(await p.locator('.items.gates input').count(),5);
  assert.equal(await p.locator('#main').innerText().then(t=>/跳跳乐设置|营救设置/.test(t)),false);
  const before=await read(()=>[s.gate,s.fill,s.wait]);
  await act('page:11');
  assert.equal(await p.locator('[data-act^="solo:"]').count(),5);
  for(let j=0;j<5;j++){
   await act('solo:'+j);
   assert.equal(await read(()=>s.solo),j);
   assert.equal(await read(()=>$('.play-poster .artCaption b').innerText===gateNames[s.solo]),true)
  }
  await act('page:3');assert.deepEqual(await read(()=>[s.gate,s.fill,s.wait]),before);
  // Validate what was painted, not just the selector value.
  await open('ChocoboRacing');
  const result=await read(()=>{
   const unique=[],posed=[];
   for(let i=0;i<4;i++){
    const prints=new Set();
    for(let j=0;j<24;j++)prints.add(frameArt(coursePosters[i],j).toDataURL());
    unique.push(prints.values().next().value);posed.push(prints.size)
   }
   return [new Set(unique).size,...posed]
  });
  assert.deepEqual(result,[4,24,24,24,24]);
  for(let i=0;i<8;i++){
   await p.selectOption('[data-key="track"]',String(i));
   const [art,course,match]=await read(()=>{
    const c=$('.play-poster canvas'),f=+c.dataset.frame;
    return [c.dataset.feature,$('.artCaption span').innerText,Number.isInteger(f)&&c.toDataURL()===frameArt(c.dataset.feature,f).toDataURL()]
   });
   assert.deepEqual([art,course,match],[pictures[i%4],courseNames[i%4],true]);
   await p.evaluate(()=>{s.type=0;s.count=4});
   await act('start:race');await act('advance');
   const expected=i%4===3?1:i%4;
   assert.deepEqual(await read(()=>[s.run.phase,+$('.race-strip').dataset.course,raceName(),ribbonInfo().track]),['race',expected,courseNames[expected],expected]);
   await act('minimize');assert.equal(await read(()=>+miniCanvas.dataset.course),expected);
   await act('restore','#ribbon ');await act('stop')
  }
  await p.evaluate(()=>{s.type=2;draw()});
  await p.selectOption('[data-key="track"]','5');
  assert.equal(await read(()=>$('.play-poster canvas').dataset.feature),'bird-coast');
  await act('start:race');assert.equal(await read(()=>s.run.track),3);
  await act('advance');await act('pause');
  const paused=await read(()=>[s.run.phase,s.run.paused,s.run.elapsed,s.page,s.track]);
  await act('closeWindow','#mast ');
  assert.equal(await p.locator('#app').isVisible(),false);
  await p.keyboard.press('/');assert.equal(await read(()=>popup),'');
  assert.match(await p.locator('#reopen').innerText(),/暂停/);
  await act('reopen');
  assert.deepEqual(await read(()=>[s.run.phase,s.run.paused,s.run.elapsed,s.page,s.track]),paused);
  await act('pause');await act('minimize');await act('closeWindow','#ribbon ');
  assert.deepEqual(await read(()=>[minimized,miniBox.hidden,$('#app').inert,s.run.paused]),[false,true,true,false]);
  await p.waitForFunction(previous=>s.run.elapsed>previous+.2,paused[2]);
  await act('reopen');assert.equal(await read(()=>s.run.phase),'race');
  await act('stop');await home();await act('closeWindow','#mast ');await act('reopen');
  assert.equal(await read(()=>s.run),null);
  console.log(layout,'24 saved submenus from both lists, 28 navigation-only entries, 5 event settings, 8 race choices / 96 frames, pause, close and reopen passed');
  await open('ChocoboBreeding');await p.selectOption('[data-key=mode]','2');
  await act('fold:pedigreeOptions');
  const names=await read(()=>fixture.names);
  assert.equal(names.length,679);
  assert.ok(names.every(name=>/^\p{Script=Han}+$/u.test(name)));
  const buttons=async()=>p.locator('.name-opt').evaluateAll(els=>els.map(el=>[+el.dataset.act.split(':')[1],el.textContent]));
  const values=await read(()=>fixture.names.map((name,i)=>[fixture.nameIds[i],name]));
  const initial=await read(()=>Object.fromEntries(hanInitials));
  assert.ok(names.every(name=>/^[A-Z]$/.test(initial[name[0]])));
  const spans='A-B|B-D|D-F|F-G|G-H|H-J|J-L|L-M|M-N|O-R|R-S|S-T|T-W|W-X|X-Y|Y|Y-Z'.split('|');
  assert.deepEqual(['长','行'].map(ch=>initial[ch]),['Z','X']);
  for(const slot of ['firstName','secondName']){
   await act('dialog:'+slot);
   const actual=[];
   assert.deepEqual(await p.locator('#word-index option').allTextContents(),spans.map((span,i)=>(i+1)+' / 17　'+span));
   await p.fill('#word-filter','阿尔法');assert.equal(await p.locator('#word-index option').innerText(),'1 / 1　A');
   await p.fill('#word-filter','');
   for(let i=0;i<17;i++){
    assert.equal(await p.locator('#word-index').inputValue(),String(i));
    actual.push(...await buttons());
    if(i!==16)await act('wordNext')
   }
   assert.equal(await p.locator('[data-act=wordNext]').isDisabled(),true);
   assert.deepEqual(actual,values);
   await act('wordPrev');await p.keyboard.press('PageUp');
   assert.equal(await read(()=>book.page),14);
   await p.selectOption('#word-index','2');
   assert.deepEqual((await buttons())[0],[81,'大风']);
   await p.fill('#word-filter','a');
   assert.deepEqual(await buttons(),values.filter(([,v])=>initial[v[0]]==='A'));
   await p.fill('#word-filter','Adoré');
   assert.equal(await p.locator('.name-opt').count(),0);
   await p.fill('#word-filter','s');
   const filtered=values.filter(([,v])=>initial[v[0]]==='S');
   assert.ok(filtered.length>40);
   assert.deepEqual(await buttons(),filtered.slice(0,40));
   await act('wordNext');assert.deepEqual(await buttons(),filtered.slice(40,80));
   await p.fill('#word-filter','ZZZZZ - 无匹配');
   assert.equal(await p.locator('#word-pager').isVisible(),false);
   await act('clearWords');
   assert.equal(await p.locator('#word-index').inputValue(),'0');
   assert.equal(await p.locator('[data-act=wordPrev]').isDisabled(),true);
   await p.selectOption('#word-index','16');
   const choice=slot==='firstName'?679:678;
   await act('selectName:'+choice);
   assert.equal(await read(slot==='firstName'?()=>s.nameFirst:()=>s.nameSecond),choice);
   await act('dialog:'+slot);
   assert.deepEqual(await read(()=>[book.page,document.querySelector('.name-opt.on').dataset.act]),[16,'selectName:'+choice]);
   await p.keyboard.press('Escape')
  }
  await act('dialog:secondName');await act('selectName:0');assert.equal(await read(()=>s.nameSecond),0);
  await act('dialog:firstName');
  for(const [w,h]of [[280,350],[320,585],[390,750],[460,400],[540,740],[768,540],[1024,768],[1200,650],[1480,960]]){
   await p.setViewportSize({width:w,height:h});
   const over=await read(()=>{
    const bad=[];
    const check=el=>{
     const box=el.getBoundingClientRect();
     if(box.left<-.1||box.right>innerWidth+.1||box.top<-.1||box.bottom>innerHeight+.1||el.scrollWidth>el.clientWidth+2)
      bad.push([el.className||el.id,box.left,box.right,box.top,box.bottom,el.scrollWidth-el.clientWidth])
    };
    for(const i of [0,2,5,12,15,16]){
     wordPage(i);
     const index=$('#word-index'),style=getComputedStyle(index),ctx=document.createElement('canvas').getContext('2d');
     ctx.font=style.fontSize+' '+style.fontFamily;
     const labelWidth=ctx.measureText(index.selectedOptions[0].textContent).width;
     const room=index.clientWidth-parseFloat(style.paddingLeft)-parseFloat(style.paddingRight);
     if(room<labelWidth+12)bad.push(['page label',i,Math.round(room),Math.round(labelWidth)]);
     for(const el of document.querySelectorAll('#modal,.word-search,#name-options,#word-pager,#word-pager button'))check(el);
     for(const el of document.querySelectorAll('.name-opt')){
      if(el.scrollWidth>el.clientWidth+2)bad.push([el.textContent,el.scrollWidth-el.clientWidth]);
     }
    }
    return bad.slice(0,2)
   });
   assert.deepEqual(over,[],w+' '+JSON.stringify(over));
   if(w===280){
    await act('wordPrev');assert.equal(await p.locator('#word-index').inputValue(),'15');
    await act('wordNext');assert.equal(await p.locator('#word-index').inputValue(),'16');
   }
  }
  await act('selectName:679');
  console.log(layout,'all 679 Chinese names on 17 pages, pinyin ranges, both slots, filters, jumps, keyboard, selected value and nine dialog sizes passed');
  await p.close()
 }
 assert.deepEqual(errors,[]);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
