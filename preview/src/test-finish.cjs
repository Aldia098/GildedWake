const {chromium}=require('playwright-core'),fs=require('node:fs'),path=require('node:path'),url=require('node:url'),assert=require('node:assert/strict');
const out=name=>path.resolve(__dirname,'../'+name),temp=name=>path.resolve(__dirname,'../test-results/'+name);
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
 const loadText=file=>fs.readFileSync(path.resolve(__dirname,file),'utf8');
 const raw=JSON.parse(loadText('fixtures.json')).names;
 const cn=raw.flatMap((x,i)=>/^\p{Script=Han}+$/u.test(x)?[[i+1,x]]:[]);
 assert.equal(cn.length,679);
 for(const layout of ['像素导览','全景横幅']){
  const p=await page(1460,980,layout);
  const settle=()=>p.evaluate(()=>new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(r))));
  const read=fn=>p.evaluate(fn);
  const box=()=>p.locator('#app').boundingBox();
  const grip=p.locator('#resize-main');
  assert.equal(await grip.evaluate(el=>el.childNodes.length),0);
  assert.equal(await grip.evaluate(el=>getComputedStyle(el).opacity),'0');
  assert.equal(await grip.evaluate(el=>getComputedStyle(el).cursor),'nwse-resize');
  const point=async()=>{
   const b=await grip.boundingBox();
   const pt={x:b.x+b.width-7,y:b.y+b.height-7};
   assert.equal(await p.evaluate(({x,y})=>document.elementFromPoint(x,y).closest('button')?.id,pt),'resize-main');
   return pt
  };
  const drag=async(dx,dy,cancel=false)=>{
   const {x,y}=await point();
   await p.mouse.move(x,y);await p.mouse.down();
   await p.mouse.move(x+dx,y+dy,{steps:6});
   if(cancel)await p.keyboard.press('Escape');
   await p.mouse.up();await settle();
   assert.equal(await read(()=>frameDrag===null&&!frame.matches('[data-drag]')),true)
  };
  const act=async a=>p.locator('[data-act="'+a+'"]:visible').first().click();
  await read(()=>Promise.all(Array.from(document.images,i=>i.decode().catch(()=>{}))));
  await settle(); const w=await box();
  assert.equal(await read(()=>isWide()),layout==='全景横幅');
  assert.deepEqual(await read(()=>nameRecords.map(r=>[r.id,r.name])),cn);
  assert.ok(await read(()=>nameRecords.every(r=>r.initial!=='#')));
  await drag(-360,-137,true);
  assert.deepEqual(await box(),w,'Escape should cancel a resize');
  await drag(702-w.width,465-w.height);
  const middle=await box();
  assert.ok(Math.abs(middle.width-702)<2&&Math.abs(middle.height-465)<2,JSON.stringify(middle));
  assert.equal(await read(()=>isWide()),false);
  assert.equal(await read(()=>s.run),null);
  await grip.focus();
  await p.keyboard.press('ArrowRight');await p.keyboard.press('Shift+ArrowDown');
  assert.equal((await box()).width,middle.width+32);
  assert.equal((await box()).height,middle.height+8);
  await drag(-510,-268);
  const small=await box();
  assert.equal(small.width,320);assert.equal(small.height,240);
  await read(()=>$('#window-content').scrollTop=10000);
  const overlap=await read(()=>{
   const key=$('#resize-main').getBoundingClientRect(),start=$('footer [data-act=tour]').getBoundingClientRect();
   return Math.max(0,Math.min(key.right,start.right)-Math.max(key.left,start.left))*Math.max(0,Math.min(key.bottom,start.bottom)-Math.max(key.top,start.top))
  });
  assert.equal(overlap,0,'grip covers the tour button');
  await act('tour');assert.equal(await read(()=>s.run?.kind),'gate');
  assert.equal(await read(()=>$('#window-content').scrollTop),0,'new task must be visible');
  await drag(364,198);
  const running=await box();
  await act('minimize');assert.equal(await grip.isVisible(),false);
  await act('restore');assert.deepEqual(await box(),running);
  assert.equal(await read(()=>s.run.kind),'gate');
  await act('closeWindow');await act('reopen');assert.deepEqual(await box(),running);
  assert.equal(await read(()=>s.run.kind),'gate');
  await read(()=>{action('stop');go('Home')});
  await drag(420,256);
  assert.equal(await read(()=>isWide()),layout==='全景横幅');
  const expanded=await box();
  await p.setViewportSize({width:510,height:401});await settle();
  const fit=await box();
  assert.ok(fit.x>=0&&fit.y>=0&&fit.x+fit.width<=510&&fit.y+fit.height<=401);
  await p.setViewportSize({width:1460,height:980});await settle();
  assert.deepEqual(await box(),expanded);
  const end=await point();await p.mouse.dblclick(end.x,end.y);await settle();
  const restored=await box();
  assert.equal(restored.width,w.width);
  assert.ok(await read(()=>desiredFrame===null&&!frame.hasAttribute('data-sized')&&!frame.hasAttribute('style')),'double-click reset');
  assert.ok(Math.abs(restored.y*2+restored.height-980)<2,'default height should be centered');
  await drag(-163,-74);await grip.press('Home');await settle();
  assert.deepEqual(await box(),restored,'keyboard reset');
  console.log(layout,'resize grip: smaller and larger, cancel, keyboard, reset, task, minimize, close, viewport clamp and tour target passed');
  const summary=await p.evaluate(()=>{
   let bad={},screen=0,pairs=0;
   const fail=(type,key,w,detail)=>{(bad[type]||=[]).push([key,w,detail])};
   const check=(key,w)=>{
    screen++;
    const notice=/AutoRetainer|Boss ?Mod|MappingTheRealm|Questionable|VBM AI|可选插件|需要.{0,10}插件|另行下载/i;
    const match=document.body.innerText.match(notice);
    if(match)fail('wording',key,w,match[0]);
    for(const el of document.querySelectorAll('.gr')){
     const fields=el.querySelectorAll(':scope>.field');
     if(fields.length!==2)continue;
     const nodes=Array.from(fields,x=>x.lastElementChild);
     if(nodes.some(x=>!x?.clientHeight))continue;
     const [a,b]=nodes.map(x=>x.getBoundingClientRect());
     if(Math.abs(a.left-b.left)<1){
      if(a.bottom>b.top+1||Math.abs(a.width-b.width)>2)fail('stacked',key,w,[a.width,b.width]);
     }else if(Math.abs(a.bottom-b.bottom)>1||a.right>b.left||Math.abs(a.width-b.width)>2){
      fail('columns',key,w,[a.width,b.width,a.bottom,b.bottom])
     }
     pairs++
    }
    for(const el of document.querySelectorAll('#app,#mast,#window-content,.entry,.marquee,.items,.crumb,.hall,main,section,.field,.gr,.actions,.nameplate,.info,.check,footer,#title,.tile,.hint,select,button,.item-groups,.opt-checks,#bar,article')){
     if(!el.clientWidth||el.scrollWidth-el.clientWidth<=2)continue;
     const group=el.id||el.className||el.tagName;
     const problem=bad[group]||{count:0,max:0,samples:[]};bad[group]=problem;
     const delta=el.scrollWidth-el.clientWidth;
     problem.count++;
     if(delta>problem.max||problem.samples.length<2){
      problem.max=Math.max(delta,problem.max);
      const sample=[key,w,delta,(el.innerText||'').slice(0,10)];
      if(problem.samples.length>2)problem.samples[2]=sample;else problem.samples.push(sample)
     }
    }
   };
   for(const w of [320,338,354,376,406,460,500,543,575,623,672,712,741,761,816,880,946,954,995,1032,1090,1160,1240,1498]){
    applyFrame({left:10,top:10,width:w,height:480});
    for(const z of zones){zoneId=z.id; s.page=0; draw();check(z.id+'-hall',w)}
    for(const [,key]of directory){
     go(key);
     if(key==='OutOnALimb'||key==='FinerMiner'){s.machineOptions[s.mini].takeBreak=true;s.machineOptions[s.mini].mgpLimit=true;s.open='machine';draw()}
     if(key==='Deck'){s.open='optimize';draw()}
     if(key==='GateRunner'){s.open='item6';draw()}
     if(key==='ChocoboBreeding'){s.mode=2;s.open='pedigreeOptions';draw()}
     check(key,w)
    }
   }
   return {bad,screen,pairs}
  });
  assert.deepEqual(summary.bad,{},JSON.stringify(summary.bad).slice(0,600));
  assert.equal(summary.screen,840);
  assert.ok(summary.pairs>90);
  console.log(layout,summary.screen,'states at 24 panel widths,',summary.pairs,'field pairs aligned, no overflow or installation notices');
  await p.close();
 }
 const opt=await page(1300,915);
 const checkBoxes=async()=>opt.evaluate(()=>{
  const nodes=Array.from(document.querySelectorAll('.item-group .opt-checks'));
  const rows=nodes.map(group=>Array.from(group.querySelectorAll('input'),input=>input.getBoundingClientRect()));
  const first=rows[0],col=first.filter(b=>Math.abs(b.top-first[0].top)<2).length;
  const aligned=rows.every(a=>a.every((b,i)=>Math.abs(b.left-first[i%col].left)<1&&b.width>0&&b.left>0&&b.right<=innerWidth));
  const tight=[...document.querySelectorAll('.item-group .check')].some(el=>el.scrollWidth>el.clientWidth+1);
  return [rows.map(a=>a.length),col,aligned,tight]
 });
 await opt.evaluate(()=>{go('ChocoboRacing');modalFor('prefs');action('fold:raceItems')});
 for(const width of [280,320,370,452,529,573,597,632,697,741,830,990,1180,1450]){
  await opt.setViewportSize({width,height:740});
  const [lengths,columns,aligned,clipped]=await checkBoxes();
  assert.deepEqual(lengths,[4,4,3]);
  assert.ok([4,2,1].includes(columns)&&aligned&&!clipped,'items w='+width+' cols='+columns);
  if(width>=900)assert.equal(columns,4)
 }
 await opt.setViewportSize({width:1300,height:915});
 const items=opt.locator('.item-group .check');
 for(let i=0;i<11;i++){
  await items.nth(i).click();assert.equal(await opt.evaluate(n=>s.items[n],i),false);
  await items.nth(i).click();assert.equal(await opt.evaluate(n=>s.items[n],i),true)
 }
 for(const k of ['OutOnALimb','FinerMiner']){
  await opt.evaluate(k=>{go(k);s.open='machine';draw()},k);
  const step=opt.locator('input[data-key="machine.step"]');
  await step.fill('13');await step.press('Tab');
  assert.equal(await opt.evaluate(()=>s.machineOptions[s.mini].step),13);
  await opt.locator('[data-act="defaultStep"]').click();
  assert.equal(await step.inputValue(),'10')
 }
 await opt.evaluate(()=>{go('ChocoboBreeding');modalFor('firstName');action('selectName:680')});
 assert.equal(await opt.evaluate(()=>s.nameFirst),0);
 assert.equal(await opt.evaluate(()=>popup),'firstName');
 await opt.close();
 console.log('PASS grouped items 4/4/3 at 14 widths, 11 independent toggles, both arcade controls, rejected old word');
 assert.deepEqual(errors,[]);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
