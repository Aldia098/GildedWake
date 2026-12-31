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

 const proof=process.argv.includes('--proof');
 if(proof)fs.mkdirSync(temp(''),{recursive:true});
 for(const layout of ['像素导览','全景横幅']){
  const p=await page(1200,838,layout);
  const checks=await p.evaluate(async()=>{
   const fails=[],ok=(test,note)=>{if(!test)fails.push(note)};
   const sample=(pic,x,y,w,h)=>Array.from(pic.getContext('2d').getImageData(x,y,w,h).data).join(',');
   // Check both map projections and all three lighting presets, including the small gatehouse.
   for(const wide of [true,false])for(let tone=0;tone<3;tone++){
    const map=new Image();map.src=planImage(tone,wide);await map.decode();
    const {g}=inkGrid(map.width,map.height);g.drawImage(map,0,0);
    const signal=(x)=>g.getImageData(x,11,14,13).data;
    const center=wide?84:73;
    const colors=buf=>{
     let mint=0,white=0;
     for(let i=0;i<buf.length;i+=4){
      if(buf[i]===7&&buf[i+1]===155&&buf[i+2]===148)mint++;
      if(buf[i]===255&&buf[i+1]===252&&buf[i+2]===228)white++;
     }
     return [mint,white]
    };
    const left=colors(signal(center-27)),right=colors(signal(center+14));
    ok(left[0]>17&&left[1]>6&&right[0]===0,'map signals '+wide+' '+tone+' '+left+' '+right)
   }
   const stamps=new Set(),surfaces=new Set();
   for(let t=0;t<4;t++){
    const stake=new Set(),moving=new Set(),arrows=new Set(),verge=new Set();
    const back=courseBackdrop(t);
    ok(back===courseBackdrop(t+4)&&ribbonTile('road'+t,0)===back,'backdrop '+t);
    surfaces.add(back.toDataURL());
    for(let f=0;f<24;f++){
     const flag=courseFlag(t,f,true),start=courseFlag(t,f,false),art=frameArt(coursePosters[t],f);
     stake.add(sample(flag,0,27,poleWidth,31));moving.add(sample(flag,0,0,poleWidth,27));
     arrows.add(sample(start,0,15,poleWidth,21));
     verge.add(sample(art,0,78,19,10)+'|'+sample(art,132,78,28,10));
     ok(sample(start,0,39,poleWidth,10)===sample(flag,0,39,poleWidth,10),'different stake '+t);
     ok(sample(start,0,0,poleWidth,38)!==sample(flag,0,0,poleWidth,38),'same signal '+t);
     const arrow=start.getContext('2d').getImageData(0,0,poleWidth,58).data;
     let white=0,teal=0;
     for(let i=0;i<arrow.length;i+=4){
      if(arrow[i]===255&&arrow[i+1]===252&&arrow[i+2]===228)white++;
      if(arrow[i]<15&&arrow[i+1]>93&&arrow[i+2]>95)teal++;
     }
     ok(white>=22&&teal>=92,'arrow or swallowtail missing '+t+' '+f);
     ok(flag.width===poleWidth&&flag.height===58,'flag bounds '+t);
     ok(ribbonTile('finish-flag'+t,f).toDataURL()===flag.toDataURL()&&ribbonTile('start-flag'+t,f).toDataURL()===start.toDataURL(),'wrong miniature flag '+t);
     const alpha=(x,y)=>flag.getContext('2d').getImageData(x,y,1,1).data[3];
     ok(alpha(poleCenter,46)>0&&alpha(poleCenter-4,46)>0&&alpha(poleCenter+3,46)>0,'pole has no contact '+t);
     ok(alpha(poleCenter+11,49)>0,'detached shadow '+t);
    }
    stamps.add([...stake][0]);
    ok(stake.size===1&&moving.size>12&&arrows.size>12,'pole or cloth motion '+t+' '+stake.size+' '+moving.size);
    ok(verge.size===1,'verge drift '+t+' '+verge.size)
   }
   ok(surfaces.size===4&&stamps.size===4,'missing terrain');
   for(let i=0;i<8;i++){
    const which=i%4;
    s=initial();s.track=i;s.count=3;s.type=0;draw();openArea('race');animateGuide(true);
    const checkRoad=(host,key,from)=>{
     ok(host&&Number(host.dataset.course)===key,from+' course '+i);
     if(!host)return;
     ok(host.querySelector('.land').src===courseBackdrop(key).toDataURL(),from+' landscape '+i);
     ok(!host.querySelector('.track img,.track svg'),'duplicate signal at start');
     const ends=host.querySelectorAll('canvas[class$="-banner"]');
     ok(ends.length===2,from+' markers '+i);
     for(const el of ends){
      const f=Number(el.dataset.frame?.split('-').at(-1));
      ok(el.toDataURL()===courseFlag(key,f,el.classList.contains('finish-banner')).toDataURL(),from+' root '+i);
      const rect=el.getBoundingClientRect(),strip=host.getBoundingClientRect();
      if(rect.width)ok(rect.left>=strip.left-1&&rect.right<strip.right+1,from+' outside '+i)
     }
    };
    checkRoad(document.querySelector('.race-strip'),which,'home');
    go('ChocoboRacing');animateGuide(true);
    ok(document.querySelector('.play-poster canvas').dataset.feature===coursePosters[which],'preview '+i);
    start('race');animateGuide(true);
    checkRoad(document.querySelector('.race-strip'),which,'queue');
    ok(ribbonInfo().track===which,'random queue '+i);
    miniToggle(true);updateRibbon(stageStamp+400,true);
    ok(+miniCanvas.dataset.course===which,'mini queue '+i);
    miniToggle(false);advance();animateGuide(true);
    const live=which===3?1:which;
    checkRoad(document.querySelector('.race-strip'),live,'live');
    ok(ribbonInfo().track===live,'matched track '+i);
    const road=document.querySelector('.race-strip'),runner=road.querySelector('.runner');
    for(const w of [232,328,496,668,852,1100]){
     let last=-1;road.style.width=w+'px';
     for(const q of [0,5,25,52,81,98,100]){
      s.run.elapsed=q*s.run.duration/100;displayRace(road,q,833,true,false,true);
      const x=Number(runner.dataset.x),b=runner.getBoundingClientRect(),r=road.getBoundingClientRect();
      ok(x>=last&&x>=0&&x+runner.clientWidth*74/78<=road.clientWidth+1,'runner outside '+w+' '+i+' '+q);
      ok(Math.abs(+road.dataset.progress-q)<.01&&Math.abs(ribbonInfo().p*100-q)<.01,'mismatched progress '+i+' '+q);
      ok(b.bottom<=r.bottom+.5&&b.top>=r.top,'vertical crop '+w);
      last=x
     }
    }
   }
   return fails
  });
  assert.deepEqual(checks,[],layout+' '+JSON.stringify(checks.slice(0,12)));
  await p.close()
 }
 // Put the real DOM components on a contact sheet. No hand-drawn substitutes.
 if(proof){
  const p=await page(1216,1014,'像素导览');
  await p.evaluate(async()=>{
   // Freeze the app's scheduler only. Draw all samples from one explicit animation clock.
   window.requestAnimationFrame=()=>0;
   const box=document.createElement('div');box.id='course-proof';
   const style=document.createElement('style');
   style.textContent='#course-proof{position:fixed;inset:0;z-index:9000;padding:22px 26px;display:grid;align-content:start;gap:18px;background-color:#15112b;background-image:radial-gradient(#2b2246 1px,transparent 1px);background-size:14px 14px}'+
    '#course-proof .set{display:grid;grid-template-columns:320px 274px 1fr;grid-template-rows:26px 120px 94px;gap:10px 16px;padding:12px 14px 16px;border:2px solid #655480;box-shadow:inset 0 0 0 3px #18122f,0 4px #0a0718;background:#252040}'+
    '#course-proof .cap{color:#ffdd84;display:flex;align-items:center;grid-column:1/-1;font-size:20px;padding:0 0 2px;gap:15px}'+
    '#course-proof .portrait{width:320px;height:224px;grid-row:2/4}'+
    '#course-proof .scene{grid-column:2/4;height:120px}'+
    '#course-proof .region-detail{height:94px;margin:0;display:block}'+
    '#course-proof .short-view{width:100%;height:94px}'+
    '#course-proof .set>.race-strip,#course-proof .set>canvas{box-shadow:0 0 0 2px #7d6b99,0 3px 0 2px #100b23;image-rendering:pixelated;border:none;border-radius:0}'+
    '#course-proof .key{display:flex;align-items:center;color:#ffdd84;font-size:24px;line-height:30px;gap:14px}'+
    '#course-proof .key span{color:#88eddc;font-size:18px;margin-left:auto}';
   document.head.append(style);document.body.append(box);
   const head=document.createElement('div');head.className='key';
   head.innerHTML='<img width="40" height="40" src="'+mark()+'">金碟夜航　·　陆行鸟广场<span>赛道预览　/　比赛　/　首页　/　任务小窗</span>';box.append(head);
   for(const t of [2,0,1]){
    s.track=t;s.run={kind:'race',page:1,track:t,phase:'race',duration:100,elapsed:42,course:t,done:0,paused:true};
    const row=document.createElement('div');row.className='set';box.append(row);
    row.innerHTML='<div class="cap">'+raceName()+'</div><canvas class="portrait" width="160" height="112"></canvas>'+sceneRoad()+sceneRoad(false)+'<canvas class="short-view" width="366" height="64"></canvas>';
    const ms=657,step=Math.floor(ms/53)%12;
    row.querySelector('.portrait').getContext('2d').drawImage(frameArt(coursePosters[t],step),0,0);
    displayRace(row.querySelector('.region-detail'),0,ms,false,false,true);
    displayRace(row.querySelector('.scene'),42,ms,true,false,true);
    paintRibbon(row.querySelector('.short-view'),ribbonInfo(),ms,false,true);
   }
   await document.fonts.ready;await Promise.all([...box.querySelectorAll('img')].map(img=>img.decode()))
  });
  await p.screenshot({path:temp('金碟夜航-赛道对照.png')});
  await p.close()
 }
 assert.deepEqual(errors,[]);
 console.log('PASS: all 8 course choices, matched vs queued scenes, 4 fixed grounds with distinct start and finish flags, 24 frames, 6 viewport widths, identical terrain, 0-100% progress.');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
