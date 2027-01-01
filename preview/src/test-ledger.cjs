const {chromium}=require('playwright-core'),assert=require('node:assert/strict');
const path=require('node:path'),{pathToFileURL}=require('node:url');
(async()=>{
 const browser=await chromium.launch({executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true,args:['--disable-background-networking','--disable-sync']});
 try{
  for(const layout of ['像素导览','全景横幅']){
   const errors=[];
   const p=await browser.newPage({offline:true,viewport:{width:1280,height:1230}});
   p.setDefaultTimeout(3000);
   p.on('pageerror',e=>errors.push(String(e)));
   await p.goto(pathToFileURL(path.join(__dirname,'../金碟夜航-'+layout+'.html')).href+'#evening');
   await p.evaluate(()=>document.fonts.ready);
   const item=name=>p.locator('main [data-act="'+name+'"]');
   const pick=(key,value)=>p.locator('main [data-key="'+key+'"]').selectOption(String(value));
   const list=p.locator('main .listitem'),content=()=>p.locator('main').innerText();
   await p.evaluate(()=>{
    for(let i=0;i<13;i++)addLog(gateNames[0],'场次 '+i,4000);
    for(let i=0;i<42;i++)addLog(raceName(0),'场次 '+i,i<5?686:1009);
    action('page:13');
   });
   assert.match(await content(),/占总收入 56.1%/);assert.match(await content(),/占总收入 43.9%/);
   assert.equal(await list.count(),5);
   await p.evaluate(()=>{
    for(let i=1;i<=120;i++)addLog(gateNames[3],'跳 '+i,100);
    for(let i=0;i<6;i++)addLog('仙人微彩','购券',-10);
    addLog('模拟配种','配种费',0,-3480);
    draw();
   });
   assert.deepEqual(await p.evaluate(()=>[s.results.length,s.ledger.length,totals(),s.reports[1][gateNames[3]].count]),[50,50,{gain:104763,cost:60,gil:3480},120]);
   assert.match(await list.first().innerText(),/配种费/);
   for(let i=1;i<10;i++){
    await item('logPage:'+i).click();
    assert.equal(await list.count(),5);assert.equal(await p.evaluate(()=>s.logPage),i);
   }
   assert.equal(await item('logPage:10').isDisabled(),true);
   assert.match(await list.last().innerText(),/跳 78/);
   await pick('logTab',2);assert.equal(await p.evaluate(()=>s.logPage),0);
   await item('logPage:1').click();assert.equal(await list.count(),2);
   await pick('logTab',1);assert.equal(await p.evaluate(()=>s.logPage),0);
   assert.equal(await list.count(),5);
   await item('logPage:1').click();await pick('logScope',1);
   assert.equal(await p.evaluate(()=>s.logPage),0);assert.match(await content(),/共 43 条/);
   await item('resetScope').click();assert.equal(await p.evaluate(()=>s.ledger.length),50);
   await item('resetScope').click({modifiers:['Control']});
   assert.deepEqual(await p.evaluate(()=>[s.ledger.length,s.results.length,totals(1).gain,totals(0).gain,s.logTab]),[0,50,0,104763,0]);
   await pick('logScope',0);
   for(const width of [1280,880,540,360,320]){
    await p.setViewportSize({width,height:1160});
    await p.evaluate(()=>draw());
    await item('logPage:1').click();await item('logPage:0').click();
    assert.deepEqual(await p.evaluate(()=>[...document.querySelectorAll('.project,.log-pager,main .listitem')].filter(x=>x.scrollWidth>x.clientWidth+2).map(x=>x.className)),[],'ledger overflow at '+width);
    if(process.argv.includes('--proof')&&layout==='像素导览')await p.screenshot({path:path.join(__dirname,'../test-results/ledger-'+width+'.png'),fullPage:true});
   }
   assert.deepEqual(errors,[]);await p.close();
  }
  console.log('Ledger: dual scope, 182 events, 50 retained, 10 pages, filters, reset, two themes and five widths passed.');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
