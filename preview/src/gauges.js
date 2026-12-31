// Hand-drawn LCD cells on a 12 px grid. The browser and the ImGui renderer sample the same sheet.
// The progress value clips the light strip; a sweep or a sparkle never changes its length.
const gaugeKinds=['route','energy','xp','budget','task','speed','boost','power','guard','sense','income','expense'];
const gaugeTints=[1,2,3,3,1,1,3,2,5,4,2,4];
const gaugeRamp=[
 ['#18162c','#221e39','#292440','#322d4c','#403955','#574966'],
 ['#204077','#2a63af','#398de2','#66baff','#9adfff','#e1faff'],
 ['#115059','#177377','#1eac97','#42d9af','#85f5cd','#d6ffec'],
 ['#804121','#ad6127','#e78a2b','#ffb849','#ffdc78','#fff4bb'],
 ['#792d44','#b54d53','#de6856','#fe8f6b','#ffbb86','#ffe6b9'],
 ['#452879','#6842ae','#875ed7','#ac85f8','#d0b1ff','#f5e7ff'],
 ['#711835','#a72547','#dc344c','#ff5664','#ff97a1','#ffe6d3']
];
const gaugeColor=(kind,v)=>kind==='energy'&&v<=30?(v<=15?6:3):gaugeTints[gaugeKinds.indexOf(kind)]||1;
let meterSheet;
function gaugeArt(){
 if(meterSheet)return meterSheet;
 const {c,b}=inkGrid(1024,168);
 const outer='#0b081e',recess='#120f27';
 // Long strips use fixed-pitch polished cells. The frame and end rivets are separately drawn at either end.
 for(let frame=0;frame<3;frame++){
  const [edge,light,shade,well]=[
   ['#62547e','#a695c7','#43365e','#25203e'],
   ['#51736a','#86bda3','#2e504c','#19353c'],
   ['#775795','#bc9ad9','#523967','#332250']
  ][frame];
  const y=frame*12;
  b(0,y,960,12,outer);b(0,y+1,960,1,light);b(0,y+2,960,8,recess);b(0,y+10,960,1,edge);
  for(let i=0;i<80;i++){
   const x=i*12;
   b(x,y+3,11,6,well);b(x,y+3,11,1,'#19162c');b(x,y+8,11,1,shade);
   b(x+1,y+4,1,3,'#ffffff08');b(x+10,y+4,1,4,'#00000020');
   if(i%5===4&&i<79){b(x+10,y+1,2,1,edge);b(x+10,y+10,2,1,light)}
  }
  for(let r=0;r<2;r++){
   const x=960+6*r;
   function cap(u,v,w,h,col){b(x+(r?6-u-w:u),y+v,w,h,col)}
   cap(0,3,6,6,outer);cap(1,2,5,8,outer);cap(2,1,4,10,outer);cap(3,0,3,12,outer);
   cap(1,3,4,6,edge);cap(2,2,3,8,edge);cap(3,1,3,1,light);cap(2,2,1,1,light);cap(1,3,1,4,light);
   cap(2,8,1,2,shade);cap(3,9,2,1,shade);cap(3,10,3,1,edge);
   cap(2,4,3,4,recess);cap(2,5,2,2,'#cc7d36');cap(2,5,2,1,'#ffeb9a');
   cap(5,3,1,6,recess);cap(5,1,1,1,light)
  }
 }
 // Each fill has a lit ridge, a darker base, a pixel-cut highlight and a one-pixel gutter.
 for(let t=1;t<gaugeRamp.length;t++){
  const p=gaugeRamp[t],y=(t+2)*12;
  for(let i=0;i<80;i++){
   const x=i*12;
   b(x,y+3,11,6,p[2]);b(x,y+3,11,1,p[4]);b(x,y+4,10,2,p[3]);b(x,y+7,11,1,p[1]);b(x,y+8,11,1,p[0]);
   b(x,y+4,1,4,p[3]);b(x+1,y+3,4,1,p[5]);b(x+1,y+4,2,1,p[4]);
   b(x+9,y+7,2,1,p[0]);b(x+10,y+3,1,1,p[3]);b(x+7,y+6,3,1,p[3]);
   b(x+6,y+5,3,1,p[4]);b(x+7,y+4,3,1,p[4]);
   b(x+3,y+7,2,1,p[2]);b(x+2,y+8,4,1,p[1]);
   if(i%5===4)b(x+11,y+3,1,6,outer)
  }
 }
 // One manually plotted glyph per readout. Reuse the same drawing for the two stamina readouts.
 const glyphs=[
 ['.11...1111..','.1331133311.','.1543335331.','.1553335331.','.1335553331.','.1335553331.','.1553335551.','.1543335111.','.1211111....','.121........','.121........','.11.........'],
 ['..111..111..','.1455114441.','145444433331','155344333331','144433333221','.1333333221.','.1333333221.','..13333221..','...133221...','....1221....','.....11.....','............'],
 ['.....11.....','....1551....','...154431...','...154431...','.1115443111.','154444443331','.1334443321.','..13343321..','...134321...','...134321...','..13211221..','..111..111..'],
 ['...111111...','..15555431..','.1544444331.','.1443322231.','.1345444431.','.1233344431.','.1445554331.','154433322231','133445544331','123333333221','.1122222211.','...111111...'],
 ['....1111....','..11544511..','.1544443331.','.1433112331.','144311112331','144311112331','144312212331','133221122221','.1332222221.','.1233333221.','..11222211..','....1111....'],
 ['............','.......11111','....11155441','..115554431.','.154444311..','154311111...','143114431...','.13143311...','..144311....','..13311.....','..121.......','..11........'],
 ['......11111.','.....15541..','....15441...','...15431....','..154411111.','.1544444331.','.111133321..','....13321...','...13321....','...1321.....','..1321......','..111.......'],
 null,
 ['.....11.....','...115511...','.1155444311.','.1544443331.','.1543433231.','.1543433231.','.1443433231.','..14343321..','..13343221..','...133221...','....1221....','.....11.....'],
 ['.....11.....','....1541....','....1541....','...154431...','.1154444311.','154451143331','133341143321','.1123443211.','...133321...','....1321....','....1321....','.....11.....'],
 null,null
 ];
 const draw=(id,rows,color)=>{
  const colors=[outer,'#34233a',...gaugeRamp[color].slice(1)];
  rows.forEach((r,j)=>[...r].forEach((n,x)=>{if(n!=='.')b(12*id+x,120+j,1,1,+n===1?outer:colors[+n+1])}))
 };
 for(let i=0;i<glyphs.length;i++){
  if(i===0){
   const tones=[null,outer,'#d29243','#312746','#f6c174','#fff4cf'];
   glyphs[0].forEach((r,j)=>[...r].forEach((n,x)=>{if(n!=='.')b(x,120+j,1,1,tones[+n])}))
  }else draw(i,glyphs[i]||glyphs[i===7?1:3],gaugeTints[i])
 }
 draw(12,glyphs[1],3);draw(13,glyphs[1],6);draw(14,glyphs[1],6);
 b(14*12+2,122,3,1,'#fffde7');b(14*12+1,123,2,2,'#ffe9cc');b(14*12+7,122,3,1,'#ffe2c8');
 b(14*12+4,127,4,1,'#ffbb93');b(14*12+5,128,2,1,'#ffbb93')
 // Small trim marks sit above/below the slots, leaving the filled width entirely data driven.
 b(975,0,3,3,outer);b(975,0,3,1,'#ffe3a5');b(976,1,1,1,'#e69f48');
 b(979,9,3,3,outer);b(980,10,1,1,'#ffe4a6');b(979,11,3,1,'#b87545');
 for(let j=0;j<6;j++){
   const px=961+Math.floor((5-j)/2);
   b(px,48+j,7,1,'#fff8c715');b(px+2,48+j,2,1,'#fcf8d590');b(px+4,48+j,1,1,'#fff8ed39');
  }
 for(let k=0;k<5;k++){
  const a=960+12*k+5,y=65;
  if(k>0){const d=[0,1,3,2,1][k];b(a-d,y,2*d+1,1,'#ffe69a');b(a,y-d,1,2*d+1,'#ffeeae');b(a,y,1,1,'#fffbe8');if(k===2){b(a+3,y-3,1,1,'#fffce0');b(a-3,y+2,1,1,'#fffce0')}}
 }
 meterSheet=c;return c
}


// Position and highlights have separate clocks. No animation changes either the value or the limits.
const boundedMeter=n=>Number.isFinite(n)?Math.min(100,Math.max(0,n)):0;
function barSize(w,h,n){
 const cap=Math.min(Math.round(h*.5),Math.floor(w*.13)),room=w-cap*2;
 const length=n<=0?0:n>=100?room:Math.min(room-1,Math.max(1,Math.round(room*n/100)));
 const groups=Math.max(1,Math.min(16,Math.round(room/(5*h*.91))));
 return {cap,room,length,cells:groups*5}
}
function sigil(kind,n){
 return kind==='energy'&&n<=30?(n<=15?13:12):Math.max(0,gaugeKinds.indexOf(kind))
}
function meterIcon(kind,n){
 return `<canvas class="gauge-badge" data-badge="${sigil(kind,n)}" width="12" height="12" aria-hidden="true"></canvas>`
}
function instrument(kind,label,value,n,mini=false){
 n=boundedMeter(n);
 return `<span class="meter pixel-meter${mini?' compact':''}" role="progressbar" aria-label="${label}" aria-valuenow="${+n.toFixed(3)}" aria-valuemin="0" aria-valuemax="100" aria-valuetext="${value}" data-kind="${kind}" data-reading="${n}"><canvas class="gauge-track" aria-hidden="true"></canvas></span>`
}
function meter(label,value,percent,kind='task'){
 const n=boundedMeter(percent),tint=gaugeColor(kind,n);
 return `<div class="met" data-meter="${kind}" data-tone="${tint}"><div class="meter-label"><span>${meterIcon(kind,n)}${label}</span><b>${value}</b></div>${instrument(kind,label,value,n)}</div>`
}
const attributeKinds=['speed','boost','power','guard','sense'];
function birdStats(){
 return '<div class="ability">'+s.stats.map((v,i)=>{
  const label=attributes[i],kind=attributeKinds[i];
  return `<div class="skill-stat" data-tone="${gaugeColor(kind,v)}"><span>${meterIcon(kind,v)}${label}</span><span class="stars">★★★★</span>${instrument(kind,label,v*5+' / 500',v,true)}<strong>${v*5} <small>/ 500</small></strong></div>`
 }).join('')+'</div>'
}
function drawInstrument(g,w,h,kind,n,now,calm,changed){
 const sheet=gaugeArt(),{cap,room,length,cells}=barSize(w,h,n),k=gaugeColor(kind,n),tone=gaugeRamp[k];
 const unit=h/12,offset=12*Math.max(0,Math.min(2,skin));
 const span=(sx,sy,sw,sh,x,y,width,height)=>g.drawImage(sheet,sx,sy,sw,sh,Math.round(x),Math.round(y),Math.round(width),Math.round(height));
 const rect=(x,y,width,height,color)=>{g.fillStyle=color;g.fillRect(Math.round(x),Math.round(y),Math.max(1,Math.round(width)),Math.max(1,Math.round(height)))};
 const y=Math.round(unit*3),hh=Math.round(unit*9)-y,end=cap+length;
 g.clearRect(0,0,w,h);g.imageSmoothingEnabled=false;
 span(960,offset,6,12,0,0,cap,h);span(966,offset,6,12,w-cap,0,cap,h);
 span(0,offset,12*cells,12,cap,0,room,h);
 const main=kind==='energy'||kind==='route',stat=attributeKinds.indexOf(kind);
 if(length>0){
  g.save();g.beginPath();g.rect(cap,y,length,hh);g.clip();
  span(0,(k+2)*12,cells*12,12,cap,0,room,h);
  // The bright moving head is just inside the edge, even for one remaining pixel.
  if(n<100){
   rect(end-Math.ceil(unit*1.5),y,Math.ceil(unit*1.5),hh,tone[4]);
   rect(end-Math.ceil(unit*.65),y,Math.ceil(unit*.65),hh,tone[5]);
  }
  if(!calm){
   const low=kind==='energy'&&n<=15;
   const period=stat>=0?8500:main?4200:6300,elapsed=(now+period-(stat>=0?stat*100:kind==='energy'?640:0))%period;
   const phase=elapsed/(main?1800:1300);
   if(phase<1&&length>h*1.4){
    // Step the glint through the lit portion only. Stagger the five attributes as a single pass.
    let x=cap-h+Math.floor((length+h*2)*phase/unit)*unit;
    if(stat>=0)g.globalAlpha=.65;
    span(960,48,12,6,x,y,h,hh);
    g.globalAlpha*=.46;span(960,48,12,6,x-h*.70,y,h*.6,hh);
    g.globalAlpha=1
   }
   if(low&&n>0&&Math.floor(now/165)%8<3)rect(cap,y,length,hh,'#ffd6a436');
   if(changed>=0&&changed<900&&stat>=0)rect(end-Math.min(length,Math.max(unit,room*.05)),y,Math.min(length,Math.max(unit,room*.05)),hh,changed<350?'#fff5b7b5':'#fff5b766');
  }
  g.restore()
 }
 if(h>=16&&room>103){
  for(let j=1;j<4;j++){
   const x=cap+Math.round(room*j/4)-Math.round(unit*1.5);
   span(975,0,3,3,x,0,3*unit,y);span(979,9,3,3,x,y+hh,3*unit,h-y-hh)
  }
 }
 if(!calm&&length>0&&n>0){
  const enhanced=stat>=0&&changed>=0&&changed<990;
  const local=(now+(kind==='energy'?1050:0))%(kind==='energy'&&n<=15?1300:2850);
  const phase=enhanced?Math.floor(changed/95)%5:main?Math.floor(local/95):5;
  if(phase>0&&phase<5){
   const x=Math.max(0,Math.min(w-h,end-h*.6));
   span(960+12*phase,60,12,12,x,0,h,h)
  }
 }
}
const lastTraining=new Map();
function refreshMeters(now,calm,force=false){
 const root=popup&&!force?document.getElementById('modal'):document;
 if(!root)return;
 for(const icon of root.querySelectorAll('canvas.gauge-badge:not([data-set]),canvas.gauge-badge[data-badge="13"]')){
  let id=Number(icon.dataset.badge);
  if(id===13&&!calm&&[0,2].includes(Math.floor(now/155)%9))id=14;
  if(icon.dataset.set===String(id))continue;
  const ctx=icon.getContext('2d');ctx.clearRect(0,0,12,12);ctx.drawImage(gaugeArt(),12*id,120,12,12,0,0,12,12);icon.dataset.set=String(id)
 }
 const slot=calm?0:Math.floor(now/65);
 for(const el of root.querySelectorAll('span.pixel-meter')){
  const cv=el.firstElementChild,w=el.clientWidth,h=el.clientHeight;
  if(w<8||h<6)continue;
  const kind=el.dataset.kind;
  const n=kind==='route'&&raceActive()?sceneTime(s.run):+el.dataset.reading;
  if(kind==='route'&&+el.dataset.reading!==n){el.dataset.reading=n;el.setAttribute('aria-valuenow',n.toFixed(3))}
  if(!force&&cv.dataset.render){const box=el.getBoundingClientRect();if(box.bottom<0||box.top>innerHeight)continue}
  let changed=-1;
  if(attributeKinds.includes(kind)){
   let log=lastTraining.get(kind);
   if(!log||log.state!==s||log.n!==n){
    log={state:s,n,at:log&&log.state===s&&n>log.n&&!calm?now:-10000};lastTraining.set(kind,log)
   }
   changed=now-log.at;
  }
  const key=w+'-'+h+'-'+slot+'-'+skin+'-'+n+'-'+calm;
  if(!force&&cv.dataset.render===key)continue;
  if(cv.width!==w)cv.width=w;if(cv.height!==h)cv.height=h;
  drawInstrument(cv.getContext('2d'),w,h,kind,n,slot*65,calm,changed);
  cv.dataset.render=key
 }
}
