// The 24 major beats also form the rescue readout. Pose 7 waits on solid
// ground for the fuse, 21 reaches the ledge, 22 is the confirmed rescue.
function climbPortrait(d){
 const {id,b,g,p,o,star,glow,glint,age,sparks,t,f,G,Y,W,A}=d;
 const {sin,cos,PI,round:R}=Math;
 const mode=id==='leap'?0:id==='rescue'?1:2;
 const ledges=mode?[[17,92],[52,76],[89,61],[133,45]]:[[17,89],[55,64],[93,79],[135,53]];
 if(mode===2)columnBackdrop(d);
 else if(mode===1)mountainBackdrop(d);
 else ruinBackdrop(d);
 for(let i=0;i<4;i++){
  const [x,y]=ledges[i];
  const goal=i===3,bomb=mode&&i===2&&f>=4&&f<11;
  const prize=!mode&&i>0&&f<i*7;
  const phase=goal?16+f%8:bomb?Math.max(0,f-4):prize?f%8:8+(f+i)%8;
  const tile=ribbonIsland(mode,phase);
  if(goal){
   glow(x+6,y-13,19,'#fff078');
   for(let j=0;j<7;j++){
    const v=age(j*4),u=x+R(12*cos(t+j));
    if(v<20)b(u,y-4-v,1,2,j%2?Y:A)
   }
  }
  g.drawImage(tile,x-20,y-21);
  if(goal||i===0){
   b(x-16,y,32,2,'#a6602b');b(x-15,y,30,1,Y);b(x-11,y,8,1,W)
  }
  if(!mode&&i!==0&&i!==3)glint(x,y-10,i*7-3,Y,5);
  if(bomb&&f>=9)sparks(x,y-12,5,14,G)
 }
 let k,q;
 if(mode){
  if(f<5){k=0;q=f/5}
  else if(f<11){k=1;q=0}
  else if(f<16){k=1;q=(f-11)/5}
  else{k=2;q=Math.min(1,(f-16)/5)}
 }else{
  k=Math.min(2,Math.floor(f/7));q=Math.min(1,f/7-k)
 }
 const [x0,y0]=ledges[k],[x1,y1]=ledges[k+1];
 const arc=sin(PI*q),u=R(x0+(x1-x0-(k===2?12:0))*q),v=R(y0+(y1-y0)*q-arc*(k===2?14:17));
 const stride=q>0&&q<1?f%12:12+f%12;
 if(!arc||arc<.2)o(u,v,8,1,'#381c3e');
 g.drawImage(ribbonTraveller(stride),u-16,v-31);
 if(f>=21){
  for(let j=0;j<6;j++){
   const x=130+R(18*cos(j*PI/3+t)),y=ledges[3][1]-24+R(9*sin(j*PI/3+t));
   star(x,y,j%2?W:Y,1+(j+f)%3)
  }
  if(mode&&f>=22){
   const x=140,y=19-(f-22)*4;
   p([[x-4,y-2],[x-2,y-4],[x,y-2],[x+2,y-4],[x+4,y-2],[x+4,y],[x,y+4],[x-4,y]],'#fe4b68');b(x-3,y-2,2,1,W)
  }
 }
}
function ruinBackdrop(d){
 const {sky,b,o,path,p,glint,gem,t,I,G,Y,A}=d;
 const {sin,round:R}=Math;
 sky(111,1,40,27,15);
 const rock='#39346c';
 for(let j=0;j<4;j++){
  const x=15+j*44,y=37+(j*29)%47,w=17+j%2*7;
  b(x-5,y-17,10,24,'#6665a7');
  for(let s of [-1,1])b(x+s*5,y-17,2,20,'#9996c1');
  b(x-6,y-18,13,3,'#bdb9cc');
  p([[x-w,y],[x+w,y],[x+8,y+10],[x+3,y+24],[x-3,y+19]],'#57508c');
  p([[x-w,y],[x+w,y],[x+2,y+16]],'#7c72ab');b(x-w,y,2*w,2,'#8ddbe5');b(x-w,y+2,2*w,2,'#595d9e')
 }
 for(let j=0;j<13;j++){
  const x=(j*29+R(4*sin(t))+14)%181-10,y=40+(j*31)%67,w=11+j%6;
  o(x,y,w,3,'#dca5cb');o(x+3,y-1,w*.72,3,'#ffe1c7');b(x-w,y,w*2,1,'#ffe5cd')
 }
 for(let s of [-1,1]){
  const x=80+s*78;
  b(x-5,0,11,40,rock);b(x-2,0,3,39,'#645397');b(x-s*5,0,2,40,'#a17bb2');
  for(let y of [2,9,28]){b(x-9,y,19,4,I);b(x-8,y,17,1,G)}
  gem(x-s*4,19,4,A);
  path([[x,9],[x-11*s,7],[x-17*s,1]],rock,3)
 }
 for(let j=0;j<22;j++)glint((j*73)%160,11+(j*13)%90,j*3.3,j%3?A:Y,2);
 for(let i=0;i<6;i++){
  const x=i*29,y=107+R(3*sin(t+i));
  o(x,y+6,24,9,'#a35988');o(x,y+10,22,11,'#ff9b82');b(x-9,y,23,1,'#ffce97')
 }
}
function mountainBackdrop(d){
 const {b,p,path,sky,cord,glint,f,Y,A}=d;
 const {round:R}=Math,roll=sceneRoll(93);
 const {spruce,cap,fern,leaves}=grovePlants(d);
 sky(78,0,44,26,16);
 for(let j=0;j<3;j++){
  const ink=['#702d58','#382447','#17273e'][j],base=47+j*19;
  for(let i=0;i<10;i++){
   const x=i*20-6,v=base-9+roll(23);
   p([[x-33,112],[x-7,v+8],[x,v],[x+3,v+1],[x+21,112]],ink);
   if(j===2)spruce(x,v+10,15+roll(18),ink)
  }
 }
 // Waterfall threads run behind the rock face, never through a ledge.
 for(let x of [71,74,79,82]){
  b(x,65,3,47,'#1b6e8c');b(x,65,1,47,'#3faeb5');
  for(let j=0;j<3;j++){const v=65+(f*2+j*17+x)%48;b(x,v,1,5,A)}
 }
 p([[51,112],[81,83],[97,80],[112,49],[144,41],[160,47],[160,112]],'#24152f');
 for(let j=0;j<3;j++){
  const x=85+j*28,v=[81,51,47][j];
  p([[x-23,112],[x,v+2],[x+22,v-1],[x+9,v+31],[x-2,112]],'#653143');
  p([[x-22,112],[x,v+2],[x+9,v+1],[x+5,v+22]],'#a24c3a');
  path([[x-19,109],[x-6,v+13],[x+3,v+10]],'#d6713c',2)
 }
 for(let i=0;i<42;i++){
  const x=90+roll(70),y=89+roll(25)-R((x-90)*.45);
  b(x,y,3+roll(7),1,'#863e43');
  if(i%5===0)leaves(x,y,.67,['#0e2a31','#16563e','#509143','#aac547'])
 }
 for(let x of [7,40,68,118,148])leaves(x,110,1.5,['#0c2330','#104438','#1d783e','#7ab43f']);
 for(let x of [38,46,115,154]){fern(x,109,8,true);cap(x-4,108,3)}
 cord(87,-6,163,4,12);
 for(let j=0;j<12;j++)glint(4+roll(153),12+roll(87),j*2,Y,2)
}
function columnBackdrop(d){
 const {b,cut,lantern,glint,I,C,G,Y,A}=d;
 b(0,0,160,112,'#24152e');
 for(let i=0;i<6;i++){
  const x=i*32;
  roseWindow(d,x,26,13,i%2);brassPier(d,x-15,0,73,3,'#432341');
  cut(x-12,44,25,34,I,5);
  for(let j=-2;j<=2;j++){const v=46+Math.abs(j)*3;b(x+j*4-1,v,3,73-v,['#33345c','#735998','#2b777d','#664681','#33345c'][j+2])}
 }
 audience(d,0,160,85,433,2);b(0,83,160,29,'#421b36');
 for(let y of [84,94,106]){b(0,y,160,4,I);b(0,y+1,160,1,G);b(0,y+3,160,1,C)}
 for(const [x,y,w] of [[14,97,17],[52,85,16],[90,76,16],[136,49,26]]){
  b(x-w,y,w*2,111-y,I);
  for(let j=-w+3;j<w-1;j+=5){
   const r=Math.abs(j)/w,v=1+Math.round(3*r*r);
   b(x+j,y,4,112-y,r>.65?'#063744':'#086164');b(x+j,y,1,112-y,r>.65?'#0f7277':'#2ca98c');
   b(x+j+2,y+8+v,1,5,Y);b(x+j+2,y+15+v,1,7,C)
  }
  for(let v of [y+2,y+27,y+49]){
   cut(x-w-2,v,2*w+4,7,I);b(x-w-1,v+1,2*w+2,1,G);b(x-w,v+2,2*w,2,'#983e28');b(x-w-1,v+5,2*w+2,1,Y)
  }
 }
 for(let i=0;i<8;i++)glint(i*23,80+i%4*6,i*5,A);
 d.cord(-8,3,112,-4,8);lantern(34,24,8);lantern(80,16,2,true)
}
