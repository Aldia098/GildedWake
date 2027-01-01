// Independent pixel comparison against the browser canvases. The game uses both
// the original pixel buffer and enlarged PNGs. Check every frame of both here.
const zlib = require('node:zlib');
const crypto = require('node:crypto');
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
  const root = path.resolve(__dirname, '../../GildedWake/Art/Pixel');
  const pack = fs.readFileSync(path.join(root, 'Guide.pixels'));
  assert.equal(pack.subarray(0,4).toString(), 'GWP1');
  const hash = data => crypto.createHash('sha256').update(data).digest('hex');
  const sheets = new Set();
  let cursor = 4, count = 0, posters = 0;
  while (cursor < pack.length) {
    const len = pack[cursor++];
    const key = pack.subarray(cursor,cursor+len).toString();
    cursor += len;
    assert(!sheets.has(key), 'duplicate '+key);
    sheets.add(key);
    const width = pack.readUInt16LE(cursor), height = pack.readUInt16LE(cursor+2);
    const frames = pack[cursor+4], sparse = !!pack[cursor+5];
    const size = pack.readUInt32LE(cursor+6), compressed = pack.readUInt32LE(cursor+10);
    cursor += 14;
    const words = zlib.inflateSync(pack.subarray(cursor,cursor+compressed));
    cursor += compressed;
    assert.equal(words.length, size, key);
    const src = 'data:image/png;base64,'+fs.readFileSync(path.join(root,key+'.png')).toString('base64');
    const expected = await page.evaluate(compareSheet, {key, width, height, frames, src});
    const portrait = key.startsWith('stage-') && !key.startsWith('stage-bird');
    if (portrait) {
      posters++;
      assert.deepEqual([width,height,frames],[160,112,24],key);
      assert.equal(new Set(expected).size,24,'duplicate poses in '+key);
    }
    let off = 0;
    for (let f = 0; f < frames; f++) {
      let data;
      if (sparse) {
        data = Buffer.alloc(width*height*4);
        const runs = words.readUInt32LE(off);
        off += 4;
        for (let n = 0; n < runs; n++) {
          const run = words.readUInt32LE(off), y = run>>>20, x = run&1023, r = (run>>>10)&1023;
          assert(x < r && r <= width && y < height, 'invalid sparse span in '+key);
          data.fill(words.subarray(off+4,off+8),4*(y*width+x),4*(y*width+r));
          off += 8;
        }
      } else {
        data = words.subarray(off,off+width*height*4);
        off += width*height*4;
      }
      assert.equal(hash(data), expected[f], 'Guide.pixels '+key+' frame '+f);
      if (portrait)
        for (let p = 3; p < data.length; p += 4)
          if (data[p] !== 255) assert.fail('transparent pixel in '+key+' frame '+f+' at '+((p-3)/4));
      count++;
    }
    assert.equal(off, words.length, key);
  }
  assert.equal(cursor, pack.length);
  assert.equal(sheets.size, 236);
  assert.equal(count, 3985);
  assert.equal(posters, 27);
  // The meter uses subregions in a single PNG outside the pixel pack.
  const src = 'data:image/png;base64,'+fs.readFileSync(path.join(root,'instruments.png')).toString('base64');
  await page.evaluate(compareSheet,{key:'instruments',width:1024,height:168,frames:1,src});
  console.log('Pixel comparison passed for '+sheets.size+' sheets, '+count+' frames and the meter atlas.');
}

// This function runs inside the standalone guide, independent of the exporter.
async function compareSheet({key, width, height, frames, src}) {
  async function load(url) {
    const img = new Image();
    img.src = url;
    await img.decode();
    return img;
  }
  function paint(f) {
    if (key.startsWith('stage-')) return frameArt(key.slice(6), f);
    if (key.startsWith('mini-')) return ribbonAtlas[key.slice(5)].paint(f);
    if (key === 'promenade') return promenadeSky(f);
    if (key.startsWith('glow')) return mapOverlay(key==='glow-wide',f);
    if (key === 'seal') return wakeArt();
    if (key === 'instruments') return gaugeArt();
    if (key.startsWith('road')) return courseBackdrop(+key.slice(-1));
    if (key.startsWith('floor') || key.startsWith('wide')) return load(planImage(+key.slice(-1),key.startsWith('wide')));
    if (key.startsWith('breeze')) return courseAtmosphere(+key.slice(-1),f);
    if (/^(finish|start)-flag/.test(key)) return courseFlag(+key.slice(-1),f,key.startsWith('finish'));
    if (key === 'runner') return runnerPose(f%12, f<12);
    return load(sprite(key));
  }
  const canvas = document.createElement('canvas');
  canvas.width = width;
  canvas.height = height;
  const ctx = canvas.getContext('2d',{willReadFrequently:true});
  ctx.imageSmoothingEnabled = false;
  const sheet = await load(src);
  const scale = sheet.width / width / (frames===1?1:6);
  if (!Number.isInteger(scale) || scale < 1 || sheet.height !== height*scale*(frames===1?1:4))
    throw Error('PNG dimensions '+key);
  async function digest(source, x, y, zoom) {
    ctx.clearRect(0,0,width,height);
    ctx.drawImage(source,x,y,width*zoom,height*zoom,0,0,width,height);
    const raw = ctx.getImageData(0,0,width,height).data;
    const hash = await crypto.subtle.digest('SHA-256',raw);
    return Array.from(new Uint8Array(hash),n=>n.toString(16).padStart(2,'0')).join('');
  }
  const result = [];
  for (let f = 0; f < frames; f++) {
    const image = await paint(f);
    if (image.width !== width || image.height !== height) throw Error('Browser dimensions '+key);
    const original = await digest(image,0,0,1);
    const packaged = await digest(sheet,(f%6)*width*scale,Math.floor(f/6)*height*scale,scale);
    if (original !== packaged) throw Error('PNG mismatch '+key+' frame '+f);
    result.push(original);
  }
  return result;
}
