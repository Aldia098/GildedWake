// Exercise the browser widgets on the real standalone page. No game connection.
const path=require('node:path'),url=require('node:url'),assert=require('node:assert/strict');
const {chromium}=require('playwright-core');
const address=url.pathToFileURL(path.resolve(__dirname,'../金碟夜航-像素导览.html')).href;
(async()=>{
 const b=await chromium.launch({executablePath:process.env.CHROME_PATH||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true,args:['--disable-background-networking','--disable-default-apps','--disable-sync']});
 try {
  const p=await b.newPage({offline:true,viewport:{width:1220,height:1150}});
  const errors=[];p.on('pageerror',e=>errors.push(e.message));p.on('request',r=>{if(/^https?:/.test(r.url()))errors.push(r.url())});
  await p.addInitScript(()=>{const raf=requestAnimationFrame.bind(window);window.requestAnimationFrame=cb=>cb.name==='spin'?0:raf(cb)});
  await p.goto(address+'#race');await p.evaluate(()=>document.fonts.ready);
  const geometry=await p.evaluate(()=>{
   let tests=0;
   for(const w of [56,97,104,153,201,318,620,990,1200,2048]){
    for(const h of [12,16,18,24,30,48]){
     let last=-1;
     for(const f of [-6,0,.1,1,5.5,6,12,15,20,30,50,68.31,98,99.5,100,111]){
      const a=barSize(w,h,boundedMeter(f));
      const {cap,room,length,cells}=a;
      if(!(cells>=5&&cells<=80&&cells%5===0&&room+2*cap===w&&length>=last&&length>=0&&length<=room&&Math.abs(length-boundedMeter(f)*room/100)<=1))throw Error(JSON.stringify({w,h,f,a}));
      if((f>0)!==(length>0)||(f>=100)!==(length===room))throw Error('False empty/full at '+f);
      last=length;tests++;
     }
    }
   }
   return [tests,[0,6,15,15.1,30,30.1,100].map(n=>gaugeColor('energy',n)),gaugeColor('power',6)]
  });assert.deepEqual(geometry,[960,[6,6,6,3,3,2,2],2]);console.log('Checked 960 fill widths plus both stamina thresholds.');
  const sizes=[320,340,355,390,480,545,546,574,580,581,695,790,791,805,840,940,970,980,1024,1216,1600,1920];
  for(const w of sizes){
   await p.setViewportSize({width:w,height:1500});
   const failed=await p.evaluate(()=>{
    const issues=[];
    const inspect=(root,count,what)=>{
     const els=Array.from(root.querySelectorAll('.pixel-meter'));
     if(els.length!==count)issues.push([what,els.length,'expected',count]);
     const edge=document.documentElement.clientWidth;
     if(document.body.scrollWidth>edge+1)issues.push(what+'/scroll');
     for(const el of els){
      const cv=el.querySelector('.gauge-track'),r=el.getBoundingClientRect();
      if(!cv?.dataset.render||cv.width!==el.clientWidth||r.width<65||r.left<0||r.right>edge+1||r.height<10)issues.push([what,el.dataset.kind,'size',r.width,r.height,cv?.width]);
      if(!cv.getContext('2d').getImageData(0,0,cv.width,cv.height).data.some(x=>x!==0))issues.push(what+'/blank');
      const label=el.getAttribute('aria-label'),n=+el.getAttribute('aria-valuenow');
      if(!label||n<0||n>100||!el.getAttribute('aria-valuetext'))issues.push(what+'/aria');
      if(el.closest('.skill-stat')){
       const row=el.closest('.skill-stat'),value=row.querySelector('strong').getBoundingClientRect(),label=row.firstElementChild.getBoundingClientRect(),stars=row.querySelector('.stars').getBoundingClientRect();
       if(Math.abs(row.getBoundingClientRect().right-value.right)>1||row.scrollWidth>row.clientWidth+1||label.right>stars.left+1||stars.right>value.left+1)issues.push([what,el.dataset.kind,'labels']);
       if(value.bottom>r.top+2&&r.right>value.left+2)issues.push([what,el.dataset.kind,'overlap'])
      }
     }
    };
    s=initial();s.calm=true;go('Home');zoneId='race';draw();inspect(document.querySelector('main'),1,'map');
    go('ChocoboRacing');inspect(document.querySelector('main'),6,'setup');modalFor('stats');inspect(document.querySelector('#modal'),6,'detail');dismiss();
    action('start:race');inspect(document.querySelector('main'),7,'queue');
    action('advance');s.run.elapsed=s.run.duration;draw();inspect(document.querySelector('main'),8,'finish');
    const energy=document.querySelector('[data-meter="energy"]'),course=document.querySelector('[data-meter="route"]');
    if(energy.dataset.tone!=='6'||energy.querySelector('b').innerText!=='6%'||course.querySelector('b').innerText!=='100%')issues.push('final state');
    action('stop');go('ChocoboBreeding');inspect(document.querySelector('main'),6,'breeding');
    return issues
   });
   assert.deepEqual(failed,[],w+'px '+JSON.stringify(failed).slice(0,230))
  }
  console.log('Checked 22 widths, map, queue, race, training, setup and attribute dialog.');
  await p.setViewportSize({width:1240,height:1510});
  const readings=await p.evaluate(()=>{
    s=initial();s.calm=false;go('ChocoboRacing');action('start:race');action('advance');s.run.elapsed=s.run.duration*.926;draw();
    const bar=k=>document.querySelector('.pixel-meter[data-kind="'+k+'"] canvas');
    const at=t=>animateGuide(false,stageStamp+t+1);
    let seen={};
    for(const k of ['route','energy','xp',...attributeKinds]){
      let frames=new Set();for(let f=0;f<65;f++){at(f*65);frames.add(bar(k).toDataURL())}
      seen[k]=frames.size
    }
    const visual=()=>Array.from(document.querySelectorAll('main canvas.gauge-track, main .gauge-badge')).map(x=>x.toDataURL()).join('|');
    at(189);action('pause');const stop=visual();at(920);const paused=stop===visual();action('pause');
    s.calm=true;draw();at(123);const first=visual();at(1444);const calm=first===visual();
    const last=bar('route').toDataURL();s.run.elapsed=s.run.duration*.971;at(1590);const updated=bar('route').toDataURL()!==last;
    action('stop');s=initial();s.train=true;s.calm=false;s.sessions=1;go('ChocoboBreeding');
    const preceding=s.stats.slice();action('start:raise');if(s.run.phase!=='train')throw Error('training was not started');action('advance');
    const changes=attributeKinds.filter((key,i)=>s.stats[i]!==preceding[i]);
    const gain=changes[0],stamp=lastTraining.get(gain).at;
    const readStats=()=>attributeKinds.map(key=>bar(key).toDataURL());
    refreshMeters(stamp+222,false,true);
    const flash=readStats();
    refreshMeters(stamp+1650,false,true);
    const done=readStats();
    const gainLight=flash[attributeKinds.indexOf(gain)]!==done[attributeKinds.indexOf(gain)];
    return {seen,paused,calm,updated,changes,gainLight}
  });
  console.log('Animation checks',JSON.stringify(readings));
  assert(readings.paused&&readings.calm&&readings.updated&&readings.gainLight);
  assert.equal(readings.changes.length,1);assert(Object.values(readings.seen).every(n=>n>2));
  assert.deepEqual(errors,[]);console.log('Meter checks passed.')
 }finally{await b.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
