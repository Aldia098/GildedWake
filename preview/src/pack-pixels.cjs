// Export the same canvases at their logical resolution. DX11's linear sampling
// would otherwise erase most of a one-pixel spark on a transparent overlay.
// Each record is independently compressed so opening a panel only decodes its art.
const { deflateSync } = require('node:zlib');
const fs = require('node:fs');

module.exports = async function packPixels(page, sprites, output) {
  const parts = [Buffer.from('GWP1')];
  for (const key of Object.keys(sprites).sort()) {
    // Gauges select small subregions with their own UV coordinates.
    if (key === 'instruments') continue;
    const [w,h,frames] = sprites[key];
    const name = Buffer.from(key, 'ascii');
    if (name.length > 127 || !/^[a-z0-9-]+$/.test(key)) throw Error('Unexpected sprite ' + key);
    const sparse = /^(glow|glow-wide|breeze\d+|mini-night|mini-sky|mini-light\d+)$/.test(key);
    const base64 = await page.evaluate(({key,w,h,frames,sparse}) => {
      const {sheet, scale} = window.nativeSheets.get(key);
      const canvas = document.createElement('canvas');
      canvas.width = w;
      canvas.height = h;
      const ctx = canvas.getContext('2d', {willReadFrequently:true});
      ctx.imageSmoothingEnabled = false;
      const pixels = new Uint32Array(w*h*frames);
      let pos = 0;
      for (let frame=0; frame<frames; frame++) {
        ctx.clearRect(0,0,w,h);
        ctx.drawImage(sheet, (frame%6)*w*scale, Math.floor(frame/6)*h*scale, w*scale,h*scale, 0,0,w,h);
        const rgba = new Uint32Array(ctx.getImageData(0,0,w,h).data.buffer);
        if (!sparse) {
          pixels.set(rgba,pos);
          pos += rgba.length;
          continue;
        }
        // Store the lit horizontal runs only. Coordinates fit within 10 bits.
        const start = pos++;
        for (let y=0; y<h; y++) {
          for (let x=0; x<w;) {
            const a=x, color=rgba[y*w+x++];
            if (!(color>>>24)) continue;
            while (x<w && rgba[y*w+x]===color) x++;
            pixels[pos++]=a | x<<10 | y<<20;
            pixels[pos++]=color;
          }
        }
        const count = (pos-start-1)/2;
        if (count>1024 || pos>pixels.length || w>1023 || h>1023) throw Error('Overlay too dense ' + key);
        pixels[start] = count;
      }
      const raw = new Uint8Array(pixels.buffer,0,pos*4);
      if (raw.toBase64) return raw.toBase64();
      let binary='';
      for (let n=0; n<raw.length; n+=32768) binary += String.fromCharCode(...raw.subarray(n,n+32768));
      return btoa(binary);
    }, {key,w,h,frames,sparse});
    const raw = Buffer.from(base64,'base64'), zipped = deflateSync(raw,{level:9});
    const header = Buffer.alloc(14);
    header.writeUInt16LE(w,0);
    header.writeUInt16LE(h,2);
    header[4]=frames;
    header[5]=Number(sparse);
    header.writeUInt32LE(raw.length,6);
    header.writeUInt32LE(zipped.length,10);
    parts.push(Buffer.from([name.length]), name, header, zipped);
  }
  fs.writeFileSync(output,Buffer.concat(parts));
  await page.evaluate(() => {delete window.nativeSheets});
};
