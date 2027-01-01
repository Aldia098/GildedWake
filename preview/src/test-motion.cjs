// Compare actual browser hovers with the fixture-driven ImGui frames from tools/verify.ps1.
// Both sides use their own hit testing. Neither makes calls to the game.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {pathToFileURL} = require('node:url');
const {chromium} = require('playwright-core');

async function run() {
  const browser = await chromium.launch({
    executablePath: process.env.CHROME_PATH || 'C:/Program Files/Google/Chrome/Application/chrome.exe',
    headless: true,
    args: ['--disable-background-networking', '--disable-default-apps', '--disable-sync']
  });
  try {
    const page = await browser.newPage({offline:true, viewport:{width:1260, height:838}, deviceScaleFactor:1});
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    page.on('request', request => {
      if (/^https?:/.test(request.url())) errors.push(request.url());
    });
    const html = path.resolve(__dirname, '../金碟夜航-像素导览.html');
    await page.goto(pathToFileURL(html).href+'#evening');
    await page.evaluate(() => document.fonts.ready);
    await check(page);
    assert.deepEqual(errors, []);
  } finally {
    await browser.close();
  }
}
run().catch(e => {console.error(e); process.exitCode=1});

async function check(page) {
  const trace = process.argv[2] || path.resolve(__dirname, '../../artifacts/native/motion.json');
  const native = JSON.parse(fs.readFileSync(trace,'utf8'));
  const {keys,areas} = await page.evaluate(async () => {
    applyFrame({left:55,top:55,width:1150,height:728});
    s.calm = false;
    go('Home');
    await document.fonts.ready;
    return {keys:directory.map(x=>x[1]), areas:zones.map(z=>z.id)};
  });
  const states = [
    ...keys.map(key=>({key})), ...areas.filter(z=>z!=='race').map(zone=>({key:'Home',zone})),
    ...areas.map(zone=>({key:'Home',zone,wide:true})),
    ...Object.entries({ChocoboRacing:['prefs','goal','stats'],ChocoboBreeding:['color','forms','firstName','secondName'],GateRunner:['schedule','fill'],About:['help'],Home:['library','log']}).flatMap(([key,ids])=>ids.map(modal=>({key,modal}))),
    ...['path','skills','raceItems','more'].map(fold=>({key:'ChocoboRacing',modal:'prefs',fold})),
    ...Object.entries({GateRunner:['extras'],KeyboundBrawler:['typing'],TripleTriad:['cardExtras'],Mahjong:['rating'],Timeline:['tournamentTimes'],Deck:['optimize'],ChocoboBreeding:['training','costs']}).flatMap(([key,ids])=>ids.map(fold=>({key,fold}))),
    ...keys.slice(1,7).map(key=>({key,fold:'machine'})),
    {key:'Home',pins:true},{key:'Home',pins:true,modal:'library'},
    {key:'Settings',modal:'reset'},{key:'ChocoboBreeding',modal:'stats'}
  ];
  const solo = ['AirForceOne','SliceIsRight','AnyWayTheWindBlows','LeapOfFaith','Cliffhanger'];
  const fill = [...keys.slice(1,7),'TripleTriad','Mahjong','MiniCactpot','JumboCactpot','ChocoboRacing','ChocoboBreeding'];
  function iconId(action, cls) {
    const [kind,n] = action.split(':');
    if (/^gate\d$/.test(action)) return 'Choose'+solo[+action.slice(-1)];
    switch (kind) {
      case 'skin': return 'Palette'+n;
      case 'go': return (cls==='dest'?'Place':'Entry')+n;
      case 'page': return {0:'Home',13:'Stats',5:'Settings'}[n];
      case 'mini': return 'Near'+fill[+n];
      case 'solo': return 'Near'+solo[+n];
      case 'fill': return 'Add'+fill[+n];
      default: throw Error('Unmapped hover '+action+' '+cls);
    }
  }
  const targets = new Map(native.moves.map(m=>[m.state+'/'+m.id,m]));
  const mouse = await page.context().newCDPSession(page);
  const move = (x=3,y=3) => mouse.send('Input.dispatchMouseEvent',{type:'mouseMoved',x,y});
  let visits = 0, images = 0, still = 0;
  const inspections = new Set();
  for (const spec of states) {
    const state = [spec.key,spec.pins?'pins':'',spec.wide?'wide':'',spec.zone,spec.modal,spec.fold].filter(Boolean).join('-');
    await move();
    const rows = await page.evaluate(prepare, spec);
    for (const row of rows) {
      const name = state+' '+row.action;
      const point = await page.evaluate(aim, row.index);
      assert(point, 'Unreachable '+name);
      await move(...point);
      const over = await page.evaluate(sample, row.index);
      assert(over.enter, 'No hover '+name);
      if (row.cls==='dest') {
        await page.evaluate(inspectDistrict, row.index);
        inspections.add((spec.wide?'wide':'normal')+'/'+row.action);
      }
      await move();
      assert(await page.evaluate(released, row.index), 'Hover persisted '+name);
      visits++;
      if (over.offsets) {
        const id = iconId(row.action, row.cls);
        const target = (state==='Home'?'Home-race':state)+'/'+id;
        const item = targets.get(target);
        assert(item, 'No native match for '+target);
        assert.deepEqual(over.offsets.map(y=>Math.round(y)||0),item.offsets,target);
        images++;
        if (over.offsets.every(y=>y===0)) still++;
      }
    }
  }
  assert(visits >= 1500);
  assert.equal(images,357);
  assert.equal(still,13);
  assert.equal(inspections.size,48); // all 24 links in both layouts
  await page.reload();
  await page.setViewportSize({width:1540,height:1210});
  const panels = native.panels.filter(panel=>panel.scale===1);
  const measured = await page.evaluate(geometry,panels);
  assert.equal(measured.length,162);
  panels.forEach((panel,i) => {
    const label = panel.key+' at '+panel.w;
    assert(Math.abs(measured[i].width-panel.width)<=3,'Poster width '+label);
    assert.equal(measured[i].sky,panel.sky,'Skyline '+label);
  });
  const grids = await gridBounds(page,native.grids);
  assert.equal(grids.length,58);
  grids.forEach((box,i)=>{
    const target = native.grids[i];
    const name = box.dest+' at '+box.width;
    for (const id of ['dest','width','columns']) assert.equal(target[id],box[id],name+' '+id);
    for (const id of ['w','h','x','y','icon'])
      assert(Math.abs(target[id]-box[id])<=1,name+' '+id+' '+target[id]+' vs '+box[id]);
  });
  console.log(grids.length+' menu grids matched across arcade and event breakpoints.');
  console.log(states.length+' states, '+visits+' browser hovers, '+images+' icon timelines and '+measured.length+' poster layouts matched.');
}

async function prepare({key,zone,modal,fold,wide,pins}) {
  s.mode = fold==='costs'||(modal && key==='ChocoboBreeding') ? 1 : 0;
  s.colour = 2;
  s.nameFirst = modal==='secondName'?1:0;
  s.calm = false;
  zoneId = zone || 'race';
  s.pins = pins ? directory.slice(1,25).map(x=>x[1]) : [];
  panoramaMode = !!wide;
  go(key);
  if (modal) modalFor(modal);
  if (fold) { s.open = fold; draw(); }
  if (key==='About' && !modal) document.querySelectorAll('#main details').forEach(node=>{node.open=true});
  await document.fonts.ready;
  await Promise.all([...document.images].map(image=>image.decode()));
  document.activeElement?.blur();
  await new Promise(r=>requestAnimationFrame(r));
  const root = modal ? '#modal ' : key==='Home' && zone ? '#main ' : '#app ';
  window.auditTargets = [...document.querySelectorAll(root+':is(button,select,input,summary,.credit)')].filter(e=>{
    const rect = e.getBoundingClientRect();
    return !e.disabled && rect.width>0 && rect.height>0 && e.id!=='resize-main' && !e.closest('#ribbon,#reopen');
  });
  window.auditIcon = e => e.querySelector('img') || e.closest('label')?.querySelector('img');
  window.auditActive = e => e.matches(':hover') || !!e.closest('label')?.matches(':hover');
  window.auditShiftY = img => {
    const style = getComputedStyle(img);
    const y = parseFloat(style.translate.split(' ')[1]) || 0;
    return y + (style.transform==='none' ? 0 : new DOMMatrixReadOnly(style.transform).m42);
  };
  return window.auditTargets.map((e,index)=>({
    index, cls:e.className, action:e.dataset.act||e.dataset.key||e.id||e.getAttribute('href')||e.innerText.trim().slice(0,16)
  }));
}

function aim(index) {
  const e = window.auditTargets[index];
  e.scrollIntoView({behavior:'instant',block:'center',inline:'center'});
  const r = e.getBoundingClientRect();
  for (const [fx,fy] of [[.5,.5],[.25,.5],[.8,.5],[.5,.7],[.5,.25]]) {
    const x = r.left+r.width*fx, y = r.top+r.height*fy, hit = document.elementFromPoint(x,y);
    if (e.contains(hit) || e.closest('label')?.contains(hit)) return [x,y];
  }
  return null;
}

function sample(index) {
  const e = window.auditTargets[index], img = window.auditIcon(e);
  const enter = window.auditActive(e);
  if (!img) return {enter};
  // Use CSS's own easing and step timing, independent of the machine's refresh rate.
  const animations = img.getAnimations();
  for (const a of animations) a.pause();
  const offsets = [0,80,155,240,324,450,575].map(time=>{
    for (const a of animations) a.currentTime = time;
    return window.auditShiftY(img);
  });
  return {enter,offsets};
}

function inspectDistrict(index) {
  const button = window.auditTargets[index], before = button.getBoundingClientRect();
  const key = button.dataset.act.slice(3);
  const id = key==='Cliffhanger' ? rescueMaps[s.rescueMap].scene : zoneInfo(key)[3];
  animateGuide(true);
  const visible = [...document.querySelectorAll('#zoneBox .vignette,#zoneBox .race-strip')]
    .filter(el=>el.getBoundingClientRect().width && el.getBoundingClientRect().height);
  const shown = visible.map(el=>el.dataset.feature||'bird');
  if (shown.length!==1 || shown[0]!==id) throw Error(key+' preview '+shown+' expected '+id);
  const after = button.getBoundingClientRect();
  if (Math.abs(after.top-before.top)>1 || Math.abs(after.height-before.height)>1)
    throw Error(key+' changed the layout on hover');
}

function released(index) {
  const e = window.auditTargets[index], img = window.auditIcon(e);
  if (img) for (const a of img.getAnimations()) a.finish();
  return !window.auditActive(e) && (!img || window.auditShiftY(img)===0);
}

async function geometry(panels) {
  await document.fonts.ready;
  const result = [];
  for (const {w,h,key} of panels) {
    // The ImGui test includes a 10px frame on each edge.
    applyFrame({left:10,top:10,width:w-20,height:h-20});
    go(key);
    const width = document.querySelector('.vignette').getBoundingClientRect().width;
    const sky = !!document.querySelector('.print-sky canvas')?.getBoundingClientRect().width;
    result.push({width:Math.round(width),sky});
  }
  return result;
}

async function gridBounds(page, grids) {
  // Match the test window's 10px trim and 45px margin on each side.
  const result = [];
  for (const panel of new Set(grids.map(g=>g.width))) {
    await page.setViewportSize({width:panel+110,height:1190});
    const group = grids.filter(g=>g.width===panel);
    result.push(...await page.evaluate(async group=>{
      await document.fonts.ready;
      const boxes = [];
      for (const {dest,width} of group) {
        applyFrame({left:10,top:10,width,height:1080});
        go(dest);
        await Promise.all([...document.images].map(img=>img.decode()));
        const element = document.querySelector(dest==='OutOnALimb'?'[data-act="mini:0"]':'[data-act="solo:3"]');
        const cell = element.getBoundingClientRect(), img = element.querySelector('img').getBoundingClientRect();
        const columns = [...element.parentElement.querySelectorAll('button')]
          .filter(b=>Math.abs(b.getBoundingClientRect().top-cell.top)<1).length;
        boxes.push({width,dest,columns,w:cell.width,h:cell.height,x:img.x-cell.x,y:img.y-cell.y,icon:img.width});
      }
      return boxes;
    },group));
  }
  return result;
}
