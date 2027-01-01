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
    const silkColors=buf=>{
     let body=0,trim=0;
     for(let i=0;i<buf.length;i+=4){
      if(buf[i]===38&&buf[i+1]===185&&buf[i+2]===188)body++;
      if(buf[i]===139&&buf[i+1]===245&&buf[i+2]===228)trim++;
     }
     return [body,trim]
    };
    const left=silkColors(signal(center-27)),right=silkColors(signal(center+14));
    ok(left[0]>17&&left[1]>6&&right[0]===0,'map signals '+wide+' '+tone+' '+left+' '+right)
   }
   const stamps=new Set(),surfaces=new Set();
   for(let t=0;t<4;t++){
    const stake=new Set(),moving=new Set(),silk=new Set(),leftVerge=new Set(),rightVerge=new Set();
    const back=courseBackdrop(t);
    ok(back===courseBackdrop(t+4)&&ribbonTile('road'+t,0)===back,'backdrop '+t);
    surfaces.add(back.toDataURL());
    for(let f=0;f<24;f++){
     const flag=courseFlag(t,f,true),start=courseFlag(t,f,false),art=frameArt(coursePosters[t],f);
     stake.add(sample(flag,0,31,poleWidth,27));moving.add(sample(flag,9,11,21,19));
     silk.add(sample(start,9,11,21,19));
     // A tracking shot has no stationary stakes, course paint or race banners.
     leftVerge.add(sample(art,0,78,23,10));rightVerge.add(sample(art,134,78,26,11));
     const image=art.getContext('2d').getImageData(0,0,art.width,art.height).data;
     const signalColors=new Set([0xffc666,0x26b9bc,0x8bf5e4,0x079b94,0x40dcc3,0xb1fff0]);
     let painted=false;
     for(let i=0;i<image.length;i+=4){
      if(signalColors.has((image[i]<<16)|(image[i+1]<<8)|image[i+2])){painted=true;break}
     }
     ok(!painted,'marker in close-up '+t+' '+f);
     ok(sample(start,0,31,poleWidth,18)===sample(flag,0,31,poleWidth,18),'different stake '+t);
     // The silk narrows toward the tip. The chequered cloth stays rectangular.
     const column=(el,x)=>{
      const buf=el.getContext('2d').getImageData(x,10,1,20).data;
      let height=0,mint=0;
      for(let i=0;i<buf.length;i+=4){
       if(buf[i+3])height++;
       if(buf[i]===38&&buf[i+1]===185&&buf[i+2]===188)mint++;
      }
      return {height,mint}
     };
     const base=column(start,12),tip=column(start,32),check=column(flag,29);
     ok(base.height>tip.height&&tip.mint===1&&tip.height===3&&column(start,33).height===1&&
        column(start,34).height===0&&check.mint===0&&check.height===14,'start or finish shape '+t+' '+f);
     ok(flag.width===poleWidth&&flag.height===58,'flag bounds '+t);
     ok(ribbonTile('finish-flag'+t,f).toDataURL()===flag.toDataURL()&&ribbonTile('start-flag'+t,f).toDataURL()===start.toDataURL(),'wrong miniature flag '+t);
     const alpha=(x,y)=>flag.getContext('2d').getImageData(x,y,1,1).data[3];
     ok(alpha(poleCenter,46)>0&&alpha(poleCenter-4,46)>0&&alpha(poleCenter+3,46)>0,'pole has no contact '+t);
     ok(alpha(poleCenter+11,49)>0,'detached shadow '+t);
    }
    stamps.add([...stake][0]);
    ok(stake.size===1&&moving.size>12&&silk.size>12,'pole or cloth motion '+t+' '+stake.size+' '+moving.size);
    ok(leftVerge.size===24&&rightVerge.size===24,'stationary verge in close-up '+t)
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
    const poster=document.querySelector('.play-poster canvas');
    ok(poster.dataset.feature===coursePosters[which],'preview '+i);
    ok(!document.querySelector('.play-poster [class$="-banner"]')&&poster.toDataURL()===frameArt(coursePosters[which],+poster.dataset.frame).toDataURL(),'extra close-up overlays '+i);
    start('race');animateGuide(true);
    const queue=document.querySelector('.race-strip');
    checkRoad(queue,which,'queue');
    const checkLabels=(road,phase)=>{
     const title=road.querySelector('.track').getBoundingClientRect(),caption=road.querySelector('.distance').getBoundingClientRect();
     ok(title.right+4<=caption.left,phase+' overlap '+road.clientWidth+' '+i);
     for(const end of road.querySelectorAll('canvas[class$="-banner"]')){
      const a=end.getBoundingClientRect(),pole=a.left+a.width*poleCenter/poleWidth;
      const cap=pole+(end.classList.contains('start-banner')?1:-1)*a.width*3/poleWidth;
      ok(end.classList.contains('start-banner')?cap<title.left:cap>caption.right,phase+' hidden finial '+road.clientWidth+' '+i)
     }
    };
    for(const w of [232,276,320,360,368,530,1100]){
     queue.style.width=w+'px';displayRace(queue,0,0,false,false,true);checkLabels(queue,'queued')
    }
    queue.style.removeProperty('width');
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
      checkLabels(road,'live');
      const x=Number(runner.dataset.x),b=runner.getBoundingClientRect(),r=road.getBoundingClientRect();
      const flag=road.querySelector('.start-banner').getBoundingClientRect();
      ok(b.left+b.width*.14>=flag.left+flag.width*34/poleWidth,'tail overlaps flag '+w+' '+i);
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
  // Keep the full-height training preview and its hit target in the same slot.
  // Measure inside the panel, since stacked layouts scroll to the hovered row.
  if(layout==='像素导览'){
   const measure=()=>p.evaluate(()=>{
    animateGuide(true);
    const box=document.querySelector('#zoneBox'),mode=box.dataset.inspect;
    const art=box.querySelector(mode==='poster'?'.stable canvas':'.race-strip').getBoundingClientRect();
    const link=box.querySelector('[data-act="go:ChocoboBreeding"]').getBoundingClientRect();
    return {mode,width:art.width,height:art.height,top:link.top-box.getBoundingClientRect().top};
   });
   for(const width of [420,760,940,1040,1150]){
    await p.evaluate(width=>{
     applyFrame({left:20,top:20,width,height:782});
     s=initial();s.calm=true;s.level=50;go('Home');openArea('race');
    },width);
    await p.hover('#zoneBox [data-act="go:ChocoboRacing"]');
    const track=await measure();
    await p.hover('#zoneBox [data-act="go:ChocoboBreeding"]');
    const egg=await measure();
    assert.equal(track.mode,'track');assert.equal(egg.mode,'poster');
    assert(Math.abs(egg.top-track.top)<=1,'hover moved the training link at '+width);
    assert(Math.abs(egg.height-track.height)<=1&&Math.abs(egg.height-egg.width*.7)<=1,'stable aspect ratio at '+width);
    assert(Math.abs(egg.width-(width<=590?200:track.width))<=1,'undersized breeding preview at '+width);
   }
  }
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
 console.log('PASS: all 8 course choices, matched vs queued scenes, 4 flag-free tracking shots, fixed stakes and tapered pennants on progress views, 24 frames, narrow and wide labels, identical terrain, 0-100% progress.');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
