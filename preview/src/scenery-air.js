// Exteriors are built back to front. Far silhouettes use a short value range
// to keep the sprites legible and the evening skyline visible behind them.
// Side scenery is anchored to the ends of the terrace. Both cabinets stand
// on the same floor, with a separate silhouette for the brass above the lid.
function terraceProp(organ){
 const {c,b,l,o,p,path,cut,I,U,S,C,G,Y,W,A}=ribbonTools(48,46);
 o(24,43,22,2,I);
 for(const x of [9,35]){b(x,40,5,4,I);b(x+1,41,3,2,C)}
 cut(5,32,38,10,I,1);b(7,33,34,7,'#702746');
 b(8,35,32,1,'#ba5143');b(9,39,30,1,C);
 for(const x of [8,38]){b(x,34,2,6,C);b(x,34,1,5,G)}
 b(4,30,40,4,I);b(5,31,38,1,Y);b(6,32,36,1,C);
 if(organ){
  for(let i=-3;i<=3;i++){
   const x=21+5*i,y=2+4*Math.abs(i);
   b(x,y,6,29-y,I);b(x+1,y+1,4,27-y,C);b(x+1,y+1,3,26-y,G);
   b(x+2,y+2,1,24-y,Y);b(x+1,y+1,4,2,S);b(x+1,y+1,4,1,Y);
   b(x+1,y+4,4,2,'#883632');b(x+1,y+6,4,1,W);b(x+1,24,4,2,S)
  }
  b(4,25,40,6,I);b(5,26,38,1,Y);b(6,27,36,2,C);
  for(let x=8;x<42;x+=5)b(x,28,2,1,G);
  b(11,32,26,6,I);
  for(let j=0;j<12;j++){
   b(12+j*2,33,2,4,'#d0a18d');b(12+j*2,33,1,3,W);
   if(![2,6].includes(j%7))b(13+j*2,33,1,2,U)
  }
 }else{
  // The horn is a bell with a slanted elliptical lip, a bore and a
  // continuous bent neck. Keep the record visible under the wide bell.
  const neck=[[13,28],[9,26],[7,22],[7,18],[10,15],[16,15],[19,17]];
  for(const [off,w,col] of [[-2,6,I],[-1,4,C],[-1,3,G],[0,1,Y]])
   path(neck.map(([x,y])=>[x+off,y+off]),col,w);
  p([[12,12],[18,11],[22,6],[23,3],[42,20],[34,23],[25,22],[15,18]],I);
  p([[13,13],[20,11],[23,5],[40,20],[34,22],[24,21],[14,17]],C);
  p([[14,14],[23,7],[35,21],[25,18],[14,16]],G);
  l(15,14,22,10,Y);l(16,16,27,17,Y);
  for(let y=-12;y<=12;y++)for(let x=-12;x<=12;x++){
   const u=x+y,v=x-y,r=u*u+5*v*v;
   if(r>300)continue;
   b(31+x,12+y,1,1,r>255?I:r>157?(y<0?Y:G):r>124?C:r>45?'#a3392b':S)
  }
  l(24,5,26,4,W);l(28,13,34,17,'#df6934');b(29,12,3,2,U);
  b(11,26,6,5,I);b(12,27,4,3,G);b(11,30,6,1,C);
  o(28,29,12,3,I);o(28,28,10,2,'#503461');o(28,28,5,1,U);b(27,27,3,2,A);
  path([[15,26],[19,23],[23,23],[26,27]],I,2);
  path([[15,26],[19,23],[23,23],[26,27]],Y);b(24,26,3,2,G);
  b(15,35,18,4,I);b(16,36,16,2,S);b(22,36,4,2,G);b(23,36,2,1,Y)
 }
 return c
}
function festivalSky(d,id){
 const {o,b,p,l,path,G,Y,C,W,A,K,I}=d;
 const jazz=id===19,midnight=id===25;
 const dusk=['#181336','#321856','#592466','#963864','#d75266','#fa8664','#ffb561'];
 const violet=['#110e29','#211444','#382269','#632884','#a5357a','#f15774','#ff935e'];
 const blush=['#201340','#351957','#652267','#a73266','#d44b55','#ff785f','#ffca64'];
 duskCity(d,id,jazz?dusk:midnight?violet:blush,jazz?65:midnight?340:153,false);
 if(jazz){
  // The skyline remains continuous behind both layouts of the duel.
  for(const [x,v,w] of [[96,29,14],[131,25,19],[155,23,9],[195,20,12],[278,24,16],[337,22,14],[377,26,21],[406,29,15]]){
   const color='#331f45';
   b(x-(w>>1),v,w,49-v,color);
   if(w>=16){
    o(x,v,w>>1,5,color);b(x-1,v-9,2,5,color);b(x,v-10,1,1,Y);
    b(x-(w>>1)-1,v,w+2,1,'#b45b55')
   }else{
    p([[x-(w>>1)-1,v],[x,v-6],[x+(w>>1)+1,v]],color);
    b(x,v-7,1,1,G)
   }
   for(let j=2;j<w-1;j+=4)for(let k=v+2;k<43;k+=4)b(x-(w>>1)+j,k,1,2,(j+k)%3?'#89577e':'#ffd084')
  }
  // The two pieces of stage furniture have independent edge anchors.
  b(0,50,480,9,'#44264c');b(0,49,480,1,'#df7b57');
  for(let x=-10;x<480;x+=18)l(x,50,x+(x-240)*.035,58,'#221433');
  b(0,55,480,1,'#7f4264');brassBand(d,58,0,480,'#342144');
  d.cord(-7,-2,58,-6,8,true);d.cord(403,-7,490,-1,9,true)
 }else if(midnight){
  for(const [x,v,w,col]of [[4,34,18,A],[22,22,21,'#e63569'],[99,30,22,'#e69c44'],[147,24,16,A],[261,34,20,'#9c59c8'],[370,21,24,'#f54c68'],[438,30,18,A],[474,21,22,'#d94d71']])casinoSpire(d,x,v,w,col,49);
  festivalWheel(d,409,26,22,true);
  // Green neon on an amber crown over the western hotel.
  b(43,43,35,10,I);b(42,42,37,2,Y);b(40,45,41,2,C);
  marqueeCactus(d,60,43,false);
  for(const x of [119,131,282,305,454]){
   const v=25+x%9;b(x-3,v,8,20,I);b(x-1,v-1,4,2,G);b(x,v-7,1,6,G);
   for(let j=0;j<4;j++)b(x-2,v+2+j*4,6,1,j%2?K:A)
  }
  b(0,47,480,17,'#251739');
 }else{
  festivalWheel(d,67,29,19);casinoSpire(d,26,24,26,'#c95745',52);
  casinoSpire(d,100,35,26,A);casinoSpire(d,453,26,32,'#ac2767');
  casinoSpire(d,369,32,21,'#e7a347');casinoSpire(d,404,22,37,A);
  for(let j=0;j<12;j++){
   const angle=Math.PI*j/6;o(404+11*Math.sin(angle),35+11*Math.cos(angle),2,2,I)
  }
  o(404,35,12,12,I);o(404,35,11,11,G);o(404,35,10,10,'#40173e');
  for(let i=0;i<12;i++)b(404+8*Math.cos(i*Math.PI/6),35+8*Math.sin(i*Math.PI/6),1,1,Y);
  path([[399,32],[404,35],[408,29]],W,2);o(404,35,1,1,K);
  d.cord(0,-6,88,-4,10);d.cord(390,-1,484,-5,8);
  b(0,52,480,12,I);brassBand(d,54,0,480,'#3c2247')
 }
}

function coastalPalm(d,x,y,h,far=false){
 const {l,p}=d,ink=far?'#234763':'#103944',tip=far?'#477262':'#68a536';
 const cx=x+Math.round(h*.16),cy=y-h;
 l(x,y,cx,cy,ink,2);l(x+1,y-1,cx+1,cy+1,'#7b5b37');
 for(const sign of [-1,1])for(let j=0;j<3;j++){
  const end=cx+sign*h*(.35+.09*j),v=cy-3+j*3;
  p([[cx,cy],[cx+sign*3,v-3],[end,v-2],[end+sign*2,v+2],[cx+sign*3,v+1]],ink);
  l(cx+sign,cy-1,cx+sign*4,v-3,tip)
 }
}
function islandBay(d){
 const {b,p,o,l,A}=d,roll=sceneRoll(317);
 const layers=['#308bdc','#54aff6','#70c5fc','#93d9ff','#b2e7ff','#ddf3fa'];
 layers.forEach((h,i)=>b(0,i*6,480,8,h));
 for(const [x,y,size]of [[17,10,9],[67,15,6],[131,7,5],[201,22,4],[273,5,3],[363,14,6],[455,9,10]]){
  const s=size;
  for(let i=0;i<6;i++){
   const h=roll(s-1)+2,u=x+(i-2)*s*.9;
   o(u,y,s,h,'#dbf1f8');o(u,y-1,s,h-1,'#fffde8')
  }
  b(x-4*s,y,7*s,2,'#ddf5ff');b(x-2*s,y+2,6*s,2,'#96c8ea');b(x-2*s,y+4,5*s,4,layers[Math.min(5,Math.floor((y+4)/6))])
 }
 // Three green headlands separated by a sunlit passage.
 for(let j=0;j<2;j++)for(let x=0;x<480;x++){
  const q=Math.sin(x*.047+j)*2+Math.cos(x*.11)*1.6+Math.cos(x*.24)*.7;
  const y=Math.round(16+j*8+Math.max(0,19-Math.abs(x-246)*.109)+q+roll(2));
  if(y>39)continue;
  b(x,y,1,42-y,j?'#184956':'#468294');
  b(x,y,1,roll(4)+2,j?'#44764b':'#76ab80');b(x,y,1,1,j?'#7aaf43':'#aecb85');
  if(j&&roll(5)===4)b(x,y+5,1,3,'#2d6467')
 }
 for(let x of [15,29,56,89,389,413,463])coastalPalm(d,x,34,12+roll(9));
 for(let y=36;y<64;y+=4)b(0,y,480,4,['#3ac5d7','#119bbd','#1985af','#11759b','#09668d','#135877','#124562'][(y-36)/4]);
 b(0,36,480,1,'#b4f7e8');
 for(let j=0;j<120;j++){
  const x=roll(480),y=38+roll(26);
  b(x,y,2+roll(11),1,Math.abs(x-221)<17?A:j%4?'#2b9bbac7':'#6fdde3')
 }
 for(let x of [11,28,46,65,91,414,442,467]){
  const y=40+roll(12),r=5+roll(11);
  o(x,y+3,r+3,1,'#60d5d4');cutRock(x,y,r)
 }
 function cutRock(x,y,r){
  p([[x-r,y+3],[x-r*.42,y-r*.65],[x+r*.38,y-r*.77],[x+r,y+3]],'#153c4b');
  p([[x-r,y+2],[x-r*.42,y-r*.65],[x+r*.38,y-r*.77],[x-r*.25,y-r*.28]],'#4d7b66');
  l(x-r*.42,y-r*.65,x+r*.38,y-r*.77,'#8eae52')
 }
}
function cloudRuins(d){
 const {o,b,l,p,cut,Y}=d,roll=sceneRoll(797);
 const sky=['#443675','#8c5594','#dd6287','#fa8580','#ffae78','#ffe499'];
 sky.forEach((ink,j)=>b(0,j*6,480,64-j*6,ink));
 d.sun(352,20,13);
 for(let j=0;j<24;j++){
  const x=roll(480),y=roll(26);b(x,y,6+roll(32),1,'#ffc080');b(x+4,y-2,10+roll(12),1,'#ffdf9d')
 }
 // Far floating ruins with roots; crossing a gulf of clouds.
 for(const x of [21,72,125,222,311,386,454]){
  const y=23+roll(16),r=10+roll(12);
  p([[x-r,y],[x+r,y],[x+r-6,y+5],[x+2,y+10],[x,y+14],[x-r+5,y+4]],'#825682');
  b(x-r,y,2*r,2,'#a86989');b(x-r,y,2*r,1,'#ffcc78');
  for(let j=0;j<3;j++){
   const u=x-8+j*7,h=2+roll(10);
   b(u,y-h,4,h,'#955784');b(u+3,y-h,1,h,'#cf8293');b(u-1,y-h,6,1,'#ffd38a')
  }
 }
 for(let j=0;j<3;j++){
  for(let x=-25;x<515;x+=17){
   const y=44+8*j+roll(5),h=3+roll(7);
   o(x,y,22,h+2,['#ffe0a7','#ffbb99','#bd8aa9'][j]);
   o(x+2,y+2,23,h,['#f7a69d','#df819c','#b16991'][j])
  }
 }
 for(let s of [-1,1]){
  for(let j=0;j<2;j++){
   const x=240+(222-j*19)*s,y=(s===1?3:0)+j*10;
   b(x-5,y+3,11,50,'#623960');b(x-4,y+3,8,50,'#c48b86');b(x-3,y+3,2,44,'#fed99a');
   cut(x-8,y,17,6,'#85445e',2);b(x-6,y+1,13,2,Y);
   for(let k=0;k<13;k++){let u=x+Math.sin(k*.54)*6,v=y+2+k*2;b(u,v,2,4,'#276b5d');b(u+1,v,2,1,'#aab645')}
  }
 }
 for(const [x,y] of [[99,24],[175,12],[261,19],[368,17]]){l(x,y,x+3,y-2,'#8a4361');l(x+3,y-2,x+6,y,'#8a4361')}
}
function mountainSpring(d){
 const {p,b,pine,B,A,W}=d,roll=sceneRoll(53);
 for(let j=0;j<6;j++)b(0,j*6,480,64-j*6,['#16599a','#2486ce','#53b5dc','#87d8ed','#c5f5ef','#ffefa4'][j]);
 for(let j=0;j<15;j++){
  const x=roll(480),y=roll(18),w=10+roll(32);
  b(x,y,w,1,B);b(x+4,y-1,w*.5,1,W);b(x+12,y+2,w*.7,1,'#bce8ff')
 }
 for(let j=0;j<3;j++)for(let x=0;x<480;x++){
  const v=Math.floor(17+j*8+Math.sin(x*.05+j*1.5)*5+Math.cos(x*.117)*2+roll(2));
  b(x,v,1,64-v,['#629dba','#317e94','#1b525e'][j]);
  b(x,v,1,roll(4)+1,['#96c8c5','#4ca095','#49934c'][j])
 }
 for(let j=0;j<18;j++){const x=roll(480);pine(x,40,7+roll(17),'#14484e','#399963')}
 for(const [x,y,w] of [[-20,10,108],[87,26,37],[328,22,44],[371,12,124]]){
  p([[x,y+6],[x+w,y+4],[x+w-11,64],[x,64]],'#192b46');
  for(let i=1;i<w-2;i+=6){
   const z=y+roll(5);b(x+i,z+3,6,48,'#253850');b(x+i,z+5,3,12+roll(20),'#3a4f5a');
   b(x+i,z,7,7,'#16733d');b(x+i,z,7,3,'#84b840');b(x+i,z,5,1,'#dbe44a')
  }
 }
 for(const [x,y,w]of [[56,13,19],[90,31,10],[338,25,14],[382,15,9]]){
  b(x,y,w,64-y,'#155c8a');b(x+1,y,w-4,64-y,'#3cbeb8');b(x+2,y,3,64-y,A);b(x+w-7,y,2,64-y,'#82edea');
  b(x-3,y,w+6,2,W);
  for(let j=0;j<16;j++)b(x+roll(w),y+roll(41),1,3+roll(5),j%2?'#a4f6e0':'#3f8faf')
 }
 for(let x=90;x<=355;x+=4){
  const t=(x-90)/265,y=Math.round(21+4*t*(1-t)*12);
  b(x,y,4,1,'#54372c');b(x,y+7,4,3,'#533437');b(x,y+7,3,1,'#aa703a');
  if((x-90)%12===0)b(x,y,1,8,'#453443')
 }
 for(let x of [12,27,76,410,443,462])coastalPalm(d,x,15,10+roll(7));
 b(0,57,480,8,'#0f483e');for(let i=0;i<65;i++)b(roll(480),57+roll(7),3+roll(10),1,'#146966')
}
