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
 for(const layout of ['像素导览','全景横幅']){
  const p=await page(1540,1080,layout,'#tour');
  const read=fn=>p.evaluate(fn);
  assert.equal(await read(()=>s.page),3);
  assert.equal(await read(()=>s.run),null);
  assert.equal(await read(()=>panoramaMode),layout==='全景横幅');
  assert.equal(await read(()=>$('.tour-act b').textContent),'快刀斩魔');
  await p.locator('label:has(input[data-key="gate1"])').click();
  assert.equal(await read(()=>$('.tour-act b').textContent),'空军装甲驾驶员');
  assert.equal(await read(()=>$('#next-tour [data-clock]').dataset.clock),'1');
  const run=await read(()=>{
   let checked=0;
   for(let mask=0;mask<32;mask++){
    s.gate=s.gate.map((_,i)=>!!(mask&(1<<i)));
    openedAt=performance.now();lastSlot=0;go('GateRunner');
    for(let z=0;z<schedule.length;z++){
     openedAt=performance.now()-1000*(z*1200+10);
     tick();
     const idx=upcoming().findIndex(i=>s.gate[i]);
     const ticket=$('#next-tour [data-clock]');
     if(idx>=0){
      if(!ticket||+ticket.dataset.clock!==idx||ticket.textContent!==timeText(waitSeconds()+1200*idx))throw Error('clock '+mask+' '+z);
      if($('.tour-act b').textContent!==gateList()[0])throw Error('activity '+mask+' '+z)
     }else if(ticket||!$('[data-act="start:gate"]').disabled)throw Error('empty tour');
     if(s.run)throw Error('unintended start');
     checked++
    }
   }
   openedAt=performance.now();lastSlot=0;
   return checked
  });
  assert.equal(run,192);
  const dimensions=await read(()=>{
   const ga=el=>el.getBoundingClientRect(),panel=$('#window-content');
   const items=directory.slice(1).map(d=>d[1]);
   const widths=[320,359,388,408,455,504,535,559,580,581,618,670,706,729,740,741,747,768,779,805,860,890,912,940,990,1024,1025,1066,1105,1144,1190,1270,1435];
   const failures=[];
   let n=0,both=0,short=0;
   function inspect(key,w,h){
    go(key);
    const detail=$('.game-sheet'),poster=$('.play-poster'),crumb=$('.crumb');
    if(!detail||!poster||!crumb)throw Error(key+' missing poster or bar');
    const title=ga(crumb.querySelector('h2')),home=ga(crumb.firstElementChild),tabs=crumb.querySelector('.switch');
    const fail=(what,...values)=>{if(failures.length<10)failures.push([key,w,h,what,...values])};
    const boxes=[title,home,...tabs?[ga(tabs)]:[]];
    const head=Math.min(...boxes.map(r=>r.top)),foot=Math.max(...boxes.map(r=>r.bottom));
    if(Math.abs(head-ga(crumb).top-(ga(crumb).bottom-foot))>1)fail('not centred',head-ga(crumb).top,ga(crumb).bottom-foot);
    if(head-ga(crumb).top<6||ga(crumb).bottom-foot<6)fail('gutter missing');
    if(Math.abs((title.top+title.bottom)-(home.top+home.bottom))>2)fail('back and title');
    if(tabs&&ga(tabs).top<title.bottom && Math.abs((title.top+title.bottom)-(ga(tabs).top+ga(tabs).bottom))>2)fail('title and tabs');
    if(Math.abs(ga(detail).top-ga(poster).top)>1.2)fail('poster top');
    const right=poster.nextElementSibling, image=ga(poster.querySelector('.vignette')), print=ga(poster);
    if(Math.abs(image.width*.7-image.height)>1)fail('image ratio',image.width,image.height);
    if(ga(poster.querySelector('.frame-bed')).bottom>print.bottom+1||ga(poster.querySelector('.artCaption')).bottom>print.bottom+1)fail('clipped image or text');
    if(poster.scrollHeight>poster.clientHeight+2)fail('poster content clipped',poster.scrollHeight,poster.clientHeight);
    if(w>740){
     both++;
     const end=ga(right).bottom;
     if(h>900 && Math.abs(end-print.bottom)>1.5)fail('bottom edges',print.bottom,end);
     if(print.right>ga(right).left||Math.abs(ga(right).top-print.top)>1.5)fail('overlap');
     if(image.bottom>ga(poster.querySelector('.artCaption')).top+1)fail('caption on picture')
    }else if(print.bottom>ga(right).top)fail('mobile order');
    if(key==='GateRunner'){
     if(!$('#next-tour')||!$('.game-sheet .tour-footer'))fail('tour ticket and footer');
     const tail=ga($('main>section .rotation-heading').parentElement);
     if(tail.left>ga(detail).left+1||tail.top<ga(detail).bottom+8||Math.abs(tail.width-ga(detail).width)>1)fail('tour row')
    }
    for(const el of [panel,crumb,detail,poster,...document.querySelectorAll('.artCaption,.print-slot,.tour-time,.tour-act,.print-layout,.print-filters,.event-line,.event-line>*,.tour-footer')]){
     if(el.clientWidth&&el.scrollWidth>el.clientWidth+2)fail('overflow '+(el.className||el.id),el.scrollWidth-el.clientWidth);
    }
    if(h<500)short++;
    n++;
   }
   s.calm=true;
   for(const w of widths){
    applyFrame({width:w,height:1000,left:10,top:10});
    for (const key of items)inspect(key,w,1000)
   }
   for (const w of [345,470,610,740,741,818,1000,1190,1300]){
    for(const h of [240,320,440]){
     applyFrame({width:w,height:h,left:10,top:10});
     for(const key of ['ChocoboRacing','Mahjong','GateRunner','Timeline','Settings','KeyboundBrawler','TripleTriad'])inspect(key,w,h)
    }
   }
   return {n,both,short,failures}
  });
  console.log(layout,'panels',dimensions.n,'side by side',dimensions.both,'short',dimensions.short,'forecast',run);
  assert.deepEqual(dimensions.failures,[]);
  await read(()=>{applyFrame({width:831,height:378,left:20,top:20});go('Timeline')});
  const last=p.locator('label:has(input[data-key="showEvent4"])');
  await last.click();assert.equal(await read(()=>s.timetable[4]),false);
  await last.click();assert.equal(await read(()=>s.timetable[4]),true);
  const tourMask=await read(()=>s.gate.join());
  await read(()=>{s.timetable.fill(false);draw()});
  await p.locator('button[data-act="allEvents"]').click();
  assert.equal(await p.locator('.event-line').count(),6);
  assert.equal(await read(()=>s.gate.join()),tourMask);
  await p.locator('button[data-act="moreEvents"]').click();
  assert.equal(await p.locator('.event-line').count(),18);
  await p.locator('#upcoming .event-line').last().locator('button').click();
  assert.equal(await read(()=>s.page),11);
  await read(()=>{applyFrame({width:1110,height:860,left:10,top:10});s.calm=false;go('TripleTriad')});
  const proof=await read(()=>{
   const strip=$('.print-sky canvas');
   const image=$('.vignette');
   const sky=new Set(),frames=new Set();
   if(!strip.offsetWidth)throw Error('nothing rendered below caption');
   for (let k=0;k<24;k++){
    animateGuide(true,stageStamp+k*184+2);
    sky.add(strip.toDataURL());
    frames.add(image.toDataURL())
   }
   s.calm=true;animateGuide(true,stageStamp+580);
   const a=strip.toDataURL(),b=image.toDataURL();animateGuide(true,stageStamp+1328);
   return [sky.size,frames.size,a===strip.toDataURL(),b===image.toDataURL()]
  });
  assert.deepEqual(proof,[24,12,true,true]);
  await read(()=>{s.calm=false;go('KeyboundBrawler');action('fold:typing')});
  const before=await p.locator('.artCaption').innerText();
  const high=await read(()=>{
   applyFrame({width:807,height:905,left:10,top:10});
   const c=$('.print-sky canvas'),ctx=c.getContext('2d');
   const bounds=c.getBoundingClientRect();
   const sample=pose=>{
    animateGuide(true,stageStamp+184*pose+1);
    return ctx.getImageData(0,0,160,160).data
   };
   const a=sample(2),b=sample(9);
   return [c.height===2*c.width,bounds.height>1.8*bounds.width,
    a.filter((v,i)=>i%4===3&&v>0).length>200,a.some((v,i)=>v!==b[i])]
  });
  assert.deepEqual(high,[true,true,true,true]);
  await read(()=>applyFrame({width:1110,height:860,left:10,top:10}));
  await p.locator('[data-act="start:mini"]').scrollIntoViewIfNeeded();
  assert.equal(await p.locator('.artCaption').innerText(),before);
  assert.equal(await read(()=>s.run),null);
  console.log(layout,'PASS centred header, matched edges, 24 skyline frames, reduced motion, short-window filters and scroll');
  await p.close()
 }
 assert.deepEqual(errors,[])
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
