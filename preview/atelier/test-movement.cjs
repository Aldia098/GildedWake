// In the two foreground layouts, test the smallest viewport sharing that
// layout. Track real draw calls rather than approximate bounds of the artwork.
const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
const data=require('./pixels.json');
const {guide}=require('../src/build.cjs');
async function inspect(page){
 const html=guide()
   .replace('<head>','<head><script>window.setInterval=()=>0;window.requestAnimationFrame=()=>0;</script>');
 await page.setContent(html);
 return page.evaluate(partKeys=>{
  const hooks=CanvasRenderingContext2D.prototype,original=hooks.drawImage;
  const clips={},density={};
  const source=partKeys.map(k=>[atelier.part(k),k]);
  const parts=new Map(source);
  let actor='',narrow=false;
  hooks.drawImage=function(img,x,y,w,h){
   if(parts.has(img)){
    const id=actor+'/'+parts.get(img)+(narrow?'/176':'/336');
    // Account for the transformed origin and the axe’s rotating grip.
    const m=this.getTransform(),l=narrow?80:72,r=this.canvas.width-l;
    const unit=img.getContext('2d').getImageData(0,0,img.width,img.height).data;
    let overshoot=0;
    for(let i=0;i<unit.length;i+=4)if(unit[i+3]){
     const u=x+w*((i/4)%img.width+.5)/img.width,v=y+h*(Math.floor(i/4/img.width)+.5)/img.height;
     const a=u*m.a+v*m.c+m.e,b=u*m.b+v*m.d+m.f;
     overshoot=Math.max(overshoot,l-a,a-r,-b,b-64)
    }
    if(overshoot)clips[id]=Math.max(overshoot,clips[id]||0)
   }
   return original.apply(this,arguments)
  };
  const plays=ribbonActs.filter(x=>!['egg','train'].includes(x));
  try{
   for(const id of plays){
    actor=id;
    for(const compact of [false,true]){
     narrow=compact;
     const hashes=new Set();
     let minimum=Infinity,maximum=0,covered=0;
     for(let frame=0;frame<48;frame++){
      const image=panoramaFrame(id,frame/2,compact,atelier);
      const width=compact?176:336;
      const bytes=image.getContext('2d',{willReadFrequently:true}).getImageData((image.width-width)/2,0,width,64);
      let n=0,sum=0;
      for(const px of new Uint32Array(bytes.data.buffer)){
       if(px>>>24)n++;
       sum=Math.imul(sum^px,16777619)
      }
      hashes.add(sum);minimum=Math.min(minimum,n);maximum=Math.max(maximum,n);covered+=n
     }
     density[id+(compact?'/176':'/336')]=[hashes.size,minimum,maximum,Math.round(covered/48)]
    }
   }
  }finally{hooks.drawImage=original}
  // Compare the composed picture, not just the still background. A coin,
  // firework or even a little glint can obscure a one-pixel gold hat.
  function region(c,x,y,w,h){
   return new Uint32Array(c.getContext('2d').getImageData(x,y,w,h).data.buffer)
  }
  // Compare the full luminous silhouette and both bent arms against the
  // static layer. The single scratch implement never leaves the ticket.
  let examined=0;
  for(let width=176;width<=480;width++){
   const area=pixel(width,64).c;
   for(const id of ['lotto','scratch']){
    const count=[176,177,265,306,334,335,336,337,408,479,480].includes(width)?48:1;
    const samples=(id==='lotto'?[1]:[-1,1]).map(k=>{
     const sx=240+(width<336?62:152)*k-15;
     return [sx,region(stagePlate(id,width),sx,3,31,49)]
    });
    for(let frame=0;frame<count;frame++){
     paintRibbon(area,{id,p:frame/47},46*frame,false,true);
     for(const [sx,pixels] of samples){
      const x=sx+Math.round((width-480)/2);
      const actual=region(area,x,3,31,49);
      if(x<0||x+31>width||actual.some((value,i)=>pixels[i]!==value))
       throw Error('Obstructed neon cactus: '+[id,width,frame,sx]);
      examined++
     }
    }
   }
  }
  // A whole secondary target must fit before the pair enters view.
  // Inspect the antlers themselves, since checking the bounding box of
  // the central texture cannot catch clipping inside an animation frame.
  let plates=0,mainTargets=0;
  for(let f=0;f<24;f++){
   const disk=bonusPlate(f),w=disk.width,h=disk.height;
   const pixels=region(disk,0,0,w,h);
   if(!pixels.some(v=>v>>>24))throw Error('Missing plate '+f);
   for(let i=0;i<w*h;i++)if(pixels[i]>>>24){
    const x=i%w,y=Math.floor(i/w);
    if(x===0||x===w-1||y===0||y===h-1)throw Error('Clipped target finial '+[f,x,y])
   }
   for(let width=176;width<=480;width++){
    let sum=0;
    const keep=width<336?78:158;
    drawBonusPlates((name,k,x,y,sw,sh)=>{
     if(name!=='target'||k<0||k>=24||x<0||y<0||x+sw>width||y+sh>64||
       (x<width/2+keep-1&&x+sw>width/2-keep+1))
      throw Error('Clipped side target '+[width,f,k,x,y]);
     sum++
    },width,f);
    if(sum!==Math.min(4,Math.floor((width-2*keep)/74)*2))throw Error('Side target count '+width);
    plates+=sum
   }
  }
  const originalTarget=starPlate;
  try{
   starPlate=(d,x,y,r,...rest)=>{
    const half=d.c.width===336?88:168;
    if(y-r-7<1||y+r+1>62||Math.abs(x-240)+r+4>=half)throw Error('Clipped central target '+[x,y,r]);
    mainTargets++;
    originalTarget(d,x,y,r,...rest)
   };
   for(const narrow of [false,true])for(let i=0;i<48;i++)panoramaFrame('air',i/2,narrow,atelier);
  }finally{starPlate=originalTarget}
  if(mainTargets<300)throw Error('Too few moving targets');
  // The warm footpath must run continuously from the doorstep to the
  // front bank. Check the composed portrait so foreground poses count.
  for(let f=0;f<storyFrames;f++){
   const w=26,h=23;
   const hill=frameArt('axe',f).getContext('2d').getImageData(120,54,w,h).data;
   const trail=new Uint8Array(w*h);
   for(let i=0;i<trail.length;i++){
    const j=i*4;
    trail[i]=hill[j]>hill[j+1]&&hill[j+1]>hill[j+2]
   }
   const path=[131-120]; // door at x=131
   let grounded=false;
   while(path.length){
    const i=path.pop();
    if(!trail[i])continue;
    if(i>=w*(h-1)){grounded=true;break}
    trail[i]=0;
    if(i%w>0)path.push(i-1);
    if(i%w<w-1)path.push(i+1);
    path.push(i+w)
   }
   if(!grounded)throw Error('Detached woodland cabin at frame '+f)
  }
  // Protect the actual lamp, hollow and roof silhouettes. Scan all widths:
  // the moving pointer and the spinning blade extend past their resting poses.
  const groveZones={
   bower:[[44,25,58,45],[88,14,96,29],[119,9,127,24],[6,19,20,40]],
   'bower-short':[[39,15,53,34],[6,19,20,40]],
   lodge:[[23,12,108,51]],hut:[[13,24,54,51]]
  };
  const groveInk={};
  for(const [key,boxes] of Object.entries(groveZones)){
   const poses=new Set();
   groveInk[key]=Array.from({length:24},(_,f)=>{
    const c=ribbonTile(key,f),pixels=region(c,0,0,c.width,64);
    poses.add(c.toDataURL());
    return boxes.map(([x,y,r,b])=>{
     const points=[];
     for(let v=y;v<=b;v++)for(let u=x;u<=r;u++){
      if((pixels[v*c.width+u]>>>24)>229)points.push([u,v])
     }
     if(!points.length)throw Error('Missing timber decoration '+[key,f,x]);
     return {x,r,points}
    })
   });
   if(poses.size!==24)throw Error('Incomplete movement '+key+' '+poses.size)
  }
  let groveChecks=0;
  for(let pose=0;pose<48;pose++){
   const casts=[false,true].map(slim=>{
    const c=panoramaFrame('axe',pose/2,slim,atelier);
    const bits=region(c,0,0,c.width,64),pad=new Uint8Array(bits.length);
    for(let i=0;i<bits.length;i++)if(bits[i]>>>24)
     pad[i]=pad[i+1]=pad[i-1]=pad[i+c.width]=pad[i-c.width]=1;
    return {pad,stride:c.width}
   });
   for(let w=176;w<=480;w++){
    const {pad,stride}=casts[+(w<336)],sx=Math.round((w-stride)/2);
    let fixtures=0;
    drawClearing((key,f,x,y)=>{
     for(const box of groveInk[key][f]){
      if(x+box.r<0)continue;
      if(x+box.x<0||x+box.r>=w)throw Error('Cut fixture '+[key,w,x,box.x]);
      for(const [u,v] of box.points){
       const a=x+u-sx,b=y+v;
       if(b<0||b>=64||a>=0&&a<stride&&pad[b*stride+a])
        throw Error('Timber scenery touches actor '+[key,w,pose,x+u,b])
      }
      fixtures++
     }
    },w,pose>>1);
    const expected=w<248?2:w<430?3:5;
    if(fixtures!==expected)throw Error('Incomplete clearing '+[w,pose,fixtures]);
    groveChecks++
   }
  }
  // An actual glyph must have landed before it contributes to the charge.
  // Test the full input and recovery rather than just a moving decoration.
  const duel=Array.from({length:48},(_,j)=>duelTiming(j/2));
  const keys=duel.filter(q=>q.age===0).map(q=>duelWord[q.index]).join('');
  if(keys!=='SPARK'||duel[0].entered||duel[47].entered||
     duel.some((q,j)=>j/2>=q.release&&j/2<=q.impact&&q.entered!==keys.length))
   throw Error('Incorrect typing or spell timing');
  // Collect the actual painted components. A scarf tip outside the narrow
  // frame cannot be detected by checking the imported prop sheets alone.
  const bits={},partsToCheck={duelCaster,duelKeys,duelSentry,duelPrompt,duelShot};
  const chopping=[],oldDial=timberDial;
  try{
   timberDial=(d,beat)=>{chopping.push(beat);oldDial(d,beat)};
   for(const [name,paint] of Object.entries(partsToCheck)){
    window[name]=(d,...args)=>{
     d.g.clearRect(0,0,480,64);
     const value=paint(d,...args);
     bits[name]=region(d.c,0,0,d.c.width,64);
     return value
    }
   }
   for(let j=0;j<48;j++){
    panoramaFrame('axe',j/2,false,atelier);
    for(const compact of [false,true]){
     const c=panoramaFrame('keys',j/2,compact,atelier),margin=compact?80:72;
     const {duelCaster:caster,duelKeys:board,duelSentry:enemy,duelPrompt:word,duelShot:bolt}=bits;
     for(let i=0;i<board.length;i++){
      const x=i%c.width;
      if((x<margin||x>=c.width-margin)&&((caster[i]|enemy[i]|board[i]|word[i]|bolt[i])>>>24))
       throw Error('Duel clipped at '+[c.width,j,x]);
      if((caster[i]||enemy[i]||bolt[i])&&(board[i]||word[i]))
       throw Error('Duel obscures a key or prompt at '+[c.width,j,x])
     }
    }
   }
  }finally{Object.assign(window,partsToCheck);timberDial=oldDial}
  const cuts=chopping.filter(q=>q.phase===6.5);
  if(cuts.length!==2||cuts.some(q=>q.lean!==1||q.pressure!==1)||cuts[0].pointer===cuts[1].pointer||
     !(chopping[0].stock===1&&chopping[18].stock>0&&chopping[18].stock<1&&chopping[37].stock===0))
   throw Error('Pointer, strikes and remaining timber out of sync');
  const all=Object.keys(ribbonLand).filter(id=>ribbonLand[id]!==8);
  if(all.length!==23||all.some(id=>sceneBits(id)!==(['lotto','scratch'].includes(id)?16:8)))throw Error('Unexpected edition');
  const old=atelier.part;
  let layers=0;
  try{
   atelier.part=()=>{throw Error('Scenery must not sample imported props')};
   const plates=new Set();
   for(const n of new Set([...Object.values(ribbonLand),26,27])){
    if(n===8)continue;
    const c=ribbonWorld(n);
    if(region(c,0,0,480,64).some(v=>(v>>>24)!==255))throw Error('Transparent plate '+n);
    plates.add(c.toDataURL())
   }
   if(plates.size!==25)throw Error('Duplicate plate: '+plates.size);
   for(const width of [176,336,480])for(const id of all){
    const back=pixel(width,64).c,states=new Set();
    for(let pose=0;pose<24;pose++){
     paintRibbon(back,{id,p:.33},pose*92,false,true,'back');
     states.add(back.toDataURL())
    }
    if(states.size!==24)throw Error('Incomplete independent lighting '+[id,width,states.size]);
   }
  }finally{atelier.part=old}
  for(const w of [176,247,248,283,284,315,316,335,336,387,388,429,430,480]){
   const composite=pixel(w,64),fore=pixel(w,64),back=pixel(w,64);
   for(const id of all){
    const count=w===176||w===480||id==='axe'||id==='keys'?48:4;
    for(let frame=0;frame<count;frame++){
     const pose=Math.floor(frame*48/count),ms=46*pose,a={id,p:pose/47};
     paintRibbon(composite.c,a,ms,false,true,'all');
     paintRibbon(fore.c,a,ms,false,true,'front');
     paintRibbon(back.c,a,ms,false,true,'back');
     const mask=region(fore.c,0,0,w,64);
     if(!mask.some(p=>(p>>>24)===0)||!mask.some(p=>(p>>>24)===255))throw Error('Unusable cutout '+[w,id,pose]);
     back.g.drawImage(fore.c,0,0);
     const merged=region(back.c,0,0,w,64),sample=region(composite.c,0,0,w,64);
     for(let j=0;j<merged.length;j++){
      if(merged[j]===sample[j])continue;
      // Alpha compositing through an extra transparent surface can round
      // a translucent glint by one channel value on each pass.
      for(const sh of [0,8,16,24])if(Math.abs(((merged[j]>>sh)&255)-((sample[j]>>sh)&255))>2)
       throw Error('Incorrect composition at '+[id,w,pose,j%w,Math.floor(j/w)])
     }
     layers++
    }
   }
  }
  return {clips,density,examined,layers,plates,mainTargets,groveChecks}
 },Object.keys(data.props))
}
(async()=>{
 const browser=await chromium.launch({...(process.env.CHROME_PATH?{executablePath:process.env.CHROME_PATH}:{channel:'chrome'}),
  headless:true,args:['--disable-background-networking','--disable-sync']});
 try{

   const page=await browser.newPage({offline:true});
   const {clips,density,examined,layers,plates,mainTargets,groveChecks}=await inspect(page);
   await page.close();
   const issues=Object.entries(density).filter(([_,[seen,min]])=>seen<48||min<150);
   console.log(layers+' layer checks · '+Object.keys(density).length+' animation layouts, '+examined+' exact booth checks, '+groveChecks+' woodland layouts and poses, typing and chopping, '+mainTargets+' central and '+plates+' side targets',clips,issues);
   assert.equal(Object.keys(density).length,40);
   assert.deepEqual(clips,{},'essential object extends beyond the viewport');
   assert.deepEqual(issues,[],'an animation has a missing pose or an empty stage');
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
