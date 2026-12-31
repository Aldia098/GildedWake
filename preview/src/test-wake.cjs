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
  assert.equal(await p.evaluate(async()=> (await document.fonts.load('16px Guide12','金碟夜航')).some(face=>face.status==='loaded')),true,'missing embedded pixel font');
  p.setDefaultTimeout(3000);return p
 };

 const settle=async p=>p.evaluate(async()=>{
  await document.fonts.ready;await Promise.all([...document.images].map(i=>i.decode()));
  await new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(done)))
 });
 const proof=process.argv.includes('--proof');
 const proofFile=name=>path.resolve(__dirname,'../test-results/'+name);
 if(proof)fs.mkdirSync(proofFile(''),{recursive:true});
 const capture=async(p,slug)=>{if(proof){await settle(p);await p.screenshot({path:proofFile('金碟夜航-'+slug+'.png')})}};
 let rows=0;
 for(const layout of ['像素导览','全景横幅']){
  const p=await page(1168,844,layout);
  const link=async hash=>{await p.goto(openURL(layout)+hash);await p.reload();await settle(p)};
  assert.equal(await p.title(),'金碟夜航 · GildedWake');
  assert.equal(await p.locator('.brand b').innerText(),'金碟夜航');
  assert.match(await p.locator('link[rel=icon]').getAttribute('href'),/^data:image\/png/);
  if(proof && layout==='像素导览'){
    for(const [tile,name,width] of [[true,'图标',256],[false,'徽记',384]]){
      const png=await p.evaluate(([tile,width])=>{const {c,g}=pixel(width,width);g.imageSmoothingEnabled=false;g.drawImage(wakeArt(tile),0,0,width,width);return c.toDataURL().split(',')[1]},[tile,width]);
      fs.writeFileSync(proofFile('金碟夜航-'+name+'.png'),Buffer.from(png,'base64'));
    }
  }
  if(layout==='全景横幅')await p.evaluate(()=>openArea('gate'));
  await capture(p,layout==='像素导览'?'分栏首页':'全景首页');
  for(const width of [320,375,480,680,840,900,901,960,1024,1150,1366,1560]){
    await p.setViewportSize({width,height:870});await settle(p);
    const res=await p.evaluate(()=>{
     const checked=[],issues=[],rect=el=>el.getBoundingClientRect();
     const wide=document.querySelector('.panoramic')!==null;
     for(const zone of zones){
      openArea(zone.id);
      const panel=document.getElementById('zoneBox');
      if(panel.scrollWidth>panel.clientWidth+1)issues.push([zone.id,'area overflow',panel.scrollWidth-panel.clientWidth]);
      for(const row of panel.querySelectorAll('.brief .info')){
        const r=rect(row),k=rect(row.firstElementChild),v=rect(row.lastElementChild);
        if(!r.width)continue;
        checked.push(zone.id);
        if((wide&&(k.left-r.left<11.5||r.right-v.right<11.5))||row.scrollWidth>row.clientWidth+1||v.left<k.right-1&&v.top<k.bottom-1)issues.push([zone.id,r.width,k.left-r.left,r.right-v.right,v.left-k.right]);
      }
     }
     return {checked,issues,wide};
    });
    assert.deepEqual(res.issues,[],layout+' '+width+' '+JSON.stringify(res.issues));
    if(layout==='全景横幅'&&width>=901)assert.equal(res.checked.filter(v=>v==='gate').length,2);
    rows+=res.checked.length;
  }
  await p.setViewportSize({width:1168,height:778});await link('#about');
  assert(await p.evaluate(()=>document.querySelector('.wake-about .actions').getBoundingClientRect().bottom+10<=document.querySelector('#app').getBoundingClientRect().bottom),'actions clipped in About');
  if(layout==='像素导览')await capture(p,'关于');
  assert.equal(await p.locator('.credit:visible').count(),2);
  const hrefs=await p.locator('.credit').evaluateAll(nodes=>nodes.map(a=>a.href));
  assert.deepEqual(hrefs.slice(0,2),['https://github.com/PunishXIV/Saucy','https://github.com/extrant/SirenBox']);
  assert.equal(new Set(hrefs).size,17);
  await p.locator('.wake-more summary').click();
  for(const width of [320,365,480,540,760,880,936,1152,1280,1580]){
    await p.setViewportSize({width,height:760});await settle(p);
    const over=await p.locator('.wake-about, .wake-about *').evaluateAll(ns=>ns.filter(e=>e.clientWidth>0&&e.scrollWidth>e.clientWidth+1).map(e=>[e.tagName,e.className,e.scrollWidth-e.clientWidth]));
    assert.deepEqual(over,[],layout+' about '+width+' '+JSON.stringify(over));
    assert.equal(await p.locator('.credit:visible').count(),17);
  }
  await p.setViewportSize({width:1168,height:890});await link('#tour');
  const ids=['gate3','gate4'];
  const chosen=()=>p.evaluate(()=>s.gate.slice());
  const before=await chosen();
  for(const id of ids){const input=p.locator('input[data-key="'+id+'"]');assert.equal(await input.count(),1);await input.locator('..').click()}
  const after=await chosen();assert.deepEqual(after,before.map((v,i)=>i>=3?!v:v));assert.equal(await p.evaluate(()=>s.run),null);
  if(layout==='像素导览') await capture(p,'巡回安排');
  for (const key of ['LeapOfFaith','Cliffhanger']){
    await p.evaluate(k=>go(k),key);await settle(p);
    assert.equal(await p.locator('input[data-key=gate3],input[data-key=gate4]').count(),0);
    const copy=await p.locator('body').innerText();
    assert(!copy.includes('加入机遇巡回'));assert(copy.includes('到场自动执行'));assert.deepEqual(await chosen(),after);
    if(layout==='像素导览')await capture(p,key==='LeapOfFaith'?'跳跳乐':'营救');
  }
  await p.evaluate(()=>go('GateRunner'));await settle(p);
  for (const [i,id] of ids.entries())assert.equal(await p.locator('input[data-key="'+id+'"]').isChecked(),after[3+i]);
  await p.close()
 }
 assert.deepEqual(errors,[]);console.log('PASS: both layouts, 7 areas, 12 widths, '+rows+' summary rows, About at 10 widths, seventeen credits, both tour and on-site controls, no external requests.');
}finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
