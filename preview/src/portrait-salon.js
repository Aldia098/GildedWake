function salonPortrait(d){
 switch(d.id){
  case 'mahjong':return domanPortrait(d);
  case 'lotto':case 'scratch':return ticketPortrait(d);
  case 'deck':case 'card':return cardPortrait(d);
  case 'compass':return voyagePortrait(d);
  case 'cup':case 'flags':return championshipPortrait(d)
 }
}
function domanPortrait(d){
 const {b,p,path,cut,sky,lantern,glint,play,t,I,C,G,S,Y,W}=d;
 sky(39,0,96,19,11);
 for(let j=0;j<14;j++){
  const x=j*13,y=17+(j*13%11);
  p([[x-19,36],[x,y],[x+22,36]],'#642657');
  p([[x-8,36],[x+12,y+8],[x+25,36]],'#371843')
 }
 function pagoda(x,y,n){
  b(x,y-6,1,11,G);b(x-1,y-6,3,2,Y);
  for(let j=0;j<n;j++){
   const u=y+7*j,w=7+3*j;
   b(x-w+2,u,w*2-3,9,'#8a2b39');
   for(let k=4-w;k<w-2;k+=4)b(x+k,u+1,2,4,j%2?Y:'#ee8463');
   p([[x-w-5,u-2],[x-w,u-1],[x-2,u-4],[x,u-7],[x+2,u-4],[x+w,u-1],[x+w+5,u-2],[x+w+2,u+2],[x-w-2,u+2]],'#10243c');
   path([[x-w-4,u-2],[x-w+1,u],[x+w-1,u],[x+w+4,u-2]],'#1d6775');
   b(x-w,u+1,w*2,1,G);b(x-w+3,u+1,5,1,W)
  }
 }
 pagoda(40,15,3);pagoda(123,21,2);pagoda(62,28,1);
 for(const dir of [-1,1]){
  const x=dir<0?0:147;
  b(x,0,13,36,I);b(x+1,0,11,36,'#5e1d2d');
  for(let i=1;i<=10;i+=4)b(x+i,0,1,36,'#bf5731');
  for(let i=3;i<=33;i+=10){b(x,i,13,2,'#da783c');b(x,i+2,13,1,'#6d2424')}
  for(let j=0;j<4;j++)b(78+dir*(71-j*4)-(dir>0?2:0),j*2,7,3,S);
  const a=80+dir*60;
  lantern(a,14,1);glint(a-1,14,dir*6,W)
 }
 b(0,0,160,3,'#532037');b(0,2,160,1,'#d77a32');
 // A flush lacquer lip. The concealed hands use the two short rails, leaving
 // space in the near row for a complete hand of thirteen plus a draw.
 b(0,33,160,79,'#672834');
 for(const [i,c] of [[0,I],[1,'#b04c24'],[2,Y],[3,'#743122'],[4,'#073135'],[5,'#19856b'],[6,'#09614d']])
  cut(i*.5,32+i,160-i,77-2*i,c,6);
 for(let j=0;j<5;j++)cut(15+j*4,43+j*3,130-j*8,51-j*6,j%2?'#126352':'#0e6854',9);
 for(const x of [26,134])for(let i=0;i<4;i++){
  const a=Math.PI*i/2,z=(r,w)=>[x+r*Math.cos(a)-w*Math.sin(a),69+r*Math.sin(a)+w*Math.cos(a)];
  p([z(0,0),z(9,-3),z(17,0),z(9,3)],'#1c8065')
 }
 play(39);
 b(0,104,160,8,I);b(0,104,160,2,'#f49339');b(0,104,160,1,Y);
 b(0,106,160,5,'#782434');b(0,110,160,1,C);
 for(let i=0;i<12;i++){const x=3+i*13;b(x,107,9,1,'#bc5436');b(x+2,108,5,1,G)}
 for(let j=0;j<9;j++){
  const q=d.age(j*4.7),x=(j*29+18)%150+Math.sin(t+j)*4;
  if(q<20){b(x,8+q,2,1,'#ffa9b1');b(x+1,7+q,1,1,'#ff7276')}
 }
}
function ticketPortrait(d){
 const {b,o,cut,path,gem,age,play,glow,marquee,glint,t,I,G,C,Y,W,A,K,S}=d;
 const daily=d.id==='scratch',felt=daily?'#05423e':'#4b1648',accent=daily?'#2de2ae':'#ff6873';
 b(0,0,160,112,daily?'#103231':'#38132f');
 for(let x=-3;x<175;x+=16)for(let j=0;j<6;j++){
  const u=x+8*(j%2),v=6+j*14;
  path([[u-7,v],[u,v-7],[u+7,v],[u,v+7],[u-7,v]],daily?'#12534b':'#622040');
  b(u-1,v-1,3,3,daily?'#217260':'#95314a')
 }
 for(const dir of [-1,1]){
  const x=80+dir*57;
  o(x,49,23,24,I);o(x,49,22,23,C);o(x,49,21,22,G);o(x,49,20,21,'#2c1030');
  b(x-20,47,41,34,'#1b1025');
  for(let i=0;i<13;i++){
   const a=i*Math.PI/12;b(x-20*Math.cos(a)-1,48-20*Math.sin(a),2,2,age(i*2)<4?W:G)
  }
  if(dir===1||daily){
   glow(x,57,24,'#00de92');marqueeCactus(d,x,81,dir>0);
   glint(x-3,50,x,A)
  }else{
   roseWindow(d,x,49,15,true);
   for(let j=0;j<3;j++){
    const u=x-16+j*11,y=65-3*(j%2);
    cut(u,y,10,16,I,1);b(u+1,y+1,8,14,j%2?K:'#19847d');b(u+2,y+2,6,10,Y);
    b(u+3,y+4,4,2,C);b(u+3,y+8,4,1,S)
   }
  }
 }
 for(const dir of [-1,1])velvet(d,dir<0?0:159,19,dir<0?1:-1,daily?'purple':'red',53);
 // Three inset rosettes form a vaulted, bulb-lit proscenium above the machine.
 for(const [x,y,r] of [[53,13,9],[107,13,9],[80,12,13]])roseWindow(d,x,y,r,daily);
 for(let i=0;i<31;i++){
  const x=5+i*5,y=2+Math.round(24*Math.cos(Math.PI*(x-80)/160));
  b(x-2,y,5,3,S);b(x-2,y,5,1,G);b(x,y+1,2,2,age(i*.8)<6?W:accent);
 }
 for(let x of [44,116]){brassPier(d,x,29,54,3);gem(x,29,3,Y)}
 b(0,81,160,31,I);marquee(81);b(0,87,160,25,felt);
 for(let j=0;j<10;j++)b(3+16*j,90,12,1,accent);
 for(const x of [6,128]){
  cut(x,92,26,12,I,2);b(x+1,93,24,10,C);b(x+2,94,22,8,daily?'#115646':'#7b1532');
  for(let j=0;j<3;j++)gem(x+6+j*7,98,2,(age(7*j)<6)?W:G)
 }
 cut(34,90,92,14,I,3);cut(36,91,88,11,G,2);cut(37,92,86,9,S,2);
 b(42,95,76,4,I);
 for(let j=0;j<3;j++){
  const x=50+j*23,y=96+Math.round(2*Math.sin(t+j));
  b(x,95,16,y-86,I);b(x+1,96,14,y-88,W);b(x+1,y+6,14,2,j===1?accent:G);
  for(let i=0;i<4;i++)b(x+3+i*3,y+2,1,3,S)
 }
 marquee(106);play(27)
}
function cardPortrait(d){
 const {b,cut,gem,glint,play,marquee,age,I,G,Y,C,A,W,N}=d;
 const deck=d.id==='deck',rng=sceneRoll(75);
 b(0,0,160,112,deck?'#3b1621':'#190f33');
 if(deck){
  for(let j=0;j<3;j++){
   const y=20+j*21;
   for(let x=0;x<160;){
    const w=4+rng(5),h=10+rng(9);
    b(x,y-h,w,h,I);b(x+1,y-h,w-1,h,['#6f223b','#632860','#07555a','#a3502b','#204e85'][rng(5)]);
    b(x+1,y-h,w-1,1,C);b(x+1,y-h+2,w-1,1,G);b(x+1,y-3,w-1,1,'#ca7f3c');b(x+1,y-h,1,h,'#ffe79736');
    x+=w
   }
   b(0,y,160,3,'#66263a');b(0,y,160,1,G)
  }
  for(let x of [6,54,106,154])brassPier(d,x,0,58,3);
  for(let x of [29,131])d.lantern(x,25,0);
  cut(56,6,49,35,I,5);cut(57,7,47,32,G,4);cut(58,8,45,30,'#34203e',4);
  for(let j=0;j<3;j++){
   const x=65+10*j,y=14+Math.abs(j-1)*3;
   cut(x-1,y-1,14,18,I,1);b(x,y,12,16,G);b(x+1,y+1,10,14,j===1?N:'#902440');gem(x+6,y+8,3,Y)
  }
 }else{
  for(let x of [18,142]){
   roseWindow(d,x,18,19);brassPier(d,x,36,27,5)
  }
  velvet(d,0,33,1,'purple',59);velvet(d,160,33,-1,'purple',59);
  // The three by three board remains visible above the hand of flipping cards.
  cut(40,1,81,54,I,4);cut(41,2,79,52,G,4);cut(42,3,77,50,'#321c43',3);
  for(let j=0;j<9;j++){
   const x=48+j%3*22,y=5+Math.floor(j/3)*16;
   cut(x,y,21,15,I,2);cut(x+1,y+1,19,13,'#49335a',2);
   const on=j===4?d.f>=9&&d.f<23:[0,2,3,5,7].includes(j);
   if(!on)continue;
   const red=j===2||j===3||(j===5&&d.f<10),top=j===4?Math.round(10*(1-d.smooth(9,12))):0;
   cut(x+2,y+1+top,17,13,red?'#d13242':'#2666b1',2);
   b(x+4,y+1+top,13,1,red?'#ffb74c':A);gem(x+10,y+7+top,3,red?Y:A);
   for(let i of [-1,1])b(x+10+i*6,y+7+top,1,2,W);
   if(j===5)glint(x+5,y+7,9,W,5)
  }
 }
 b(0,52,160,60,I);marquee(51);
 cut(0,56,160,52,'#9b582d',4);cut(1,57,158,50,Y,4);cut(2,58,156,48,deck?'#19454c':'#482052',4);
 for(let j=0;j<5;j++){
  const x=18+31*j;
  cut(x-14,59,29,46,deck?'#0b3033':'#261437',3);
  b(x-5,103,10,1,age(j*4.8)<5?W:G)
 }
 play(45);marquee(106)
}
function voyagePortrait(d){
 const {b,p,o,path,cut,sky,play,t,f,I,S,G,Y,W,A,K}=d;
 const {sin,cos,round:R}=Math;
 sky(58,2,37,21,12);
 for(let i=0;i<9;i++){
  const x=i*24+(f*2)%24-38,y=6+(i%3)*6;
  o(x,y,15,3,'#d5f4fb');o(x+4,y-2,7,4,W);b(x-14,y+1,34,2,'#a2d6ec')
 }
 for(let i=0;i<11;i++){
  const x=i*19-15,y=30+R(8*sin(i*13));
  p([[x-23,60],[x-4,y+2],[x+1,y],[x+17,56]],i%2?'#5199a6':'#378b97');
  p([[x-14,59],[x-2,y+6],[x+5,y+4],[x+19,59]],'#256780')
 }
 for(let x of [17,139]){d.pine(x,52,24,'#17606b');d.pine(x+8,54,17,'#276b65')}
 b(0,50,160,62,'#105285');b(0,50,160,2,A);
 for(let y=53;y<94;y+=4){
  b(0,y,160,2,y<70?'#168ba3':'#146d9b');
  for(let j=0;j<11;j++){
   const x=(j*47+y*13+R(5*sin(t+y)))%171-9;
   b(x,y+j%3,3+(j*7)%8,1,j%4?A:W)
  }
 }
 for(let i=0;i<3;i++){
  const x=94+i*10+5*cos(t),y=11+i*3+R(sin(t));
  path([[x-3,y],[x,y+1],[x+3,y]],I)
 }
 play(28);
 // The route chart unfurls on the ship rail, below the travelling compass.
 b(0,89,160,23,S);b(0,91,160,2,G);
 cut(12,88,136,28,I);cut(13,89,134,25,'#d5793e');b(15,91,130,22,'#ffcf7b');
 for(let x of [15,144]){cut(x-3,87,8,27,S);b(x-1,88,4,27,Y);b(x+2,88,2,26,G)}
 for(let i=0;i<24;i++){
  const x=24+i*5,y=101+R(4*sin(i*.6));
  b(x,y,3,1,'#803c33');if(i===f)d.star(x,y,W,4)
 }
 for(let x of [27,59,93,133]){o(x,101,3,3,I);o(x,101,2,2,x===133?K:A)}
}
function championshipPortrait(d){
 const {b,o,sky,city,play,carpet,marquee,sparks,I,Y,G,A,K,C,W}=d;
 const cup=d.id==='cup';
 if(cup){
  b(0,0,160,112,'#321238');
  for(let j=0;j<5;j++){
   const x=8+j*36;
   roseWindow(d,x,17,j===2?22:17,j%2);brassPier(d,x,34,38,3)
  }
  velvet(d,0,49,1,'red',68);velvet(d,159,49,-1,'red',68);
  for(let x of [44,116])d.lantern(x,16,0,true);
 }else{
  sky(54,3,46,24,13);city(58,58);sparks(101,14,2,16,Y);sparks(131,24,12,13,A);sparks(20,19,19,12,K);
  for(const dir of [-1,1])casinoSpire(d,80+dir*70,34,19,dir<0?A:K,63)
 }
 audience(d,0,160,72,51,3);carpet(72,cup?'#4a1c42':'#182442',cup?'#75324a':'#32466a');
 for(const [r,v,col]of [[73,95,I],[72,93,C],[71,92,Y],[69,92,'#61233c'],[62,92,G],[60,92,'#471b46']])o(80,v,r,10,col);
 play(30);
 for(let j=0;j<36;j++){
  const z=d.age(j*1.72)/24,x=(13+j*47)%160+Math.sin(z*12+j)*4,y=z*92;
  if(z>.08&&z<.89)b(x,y,j%3?1:2,2,[Y,K,A,W][j%4])
 }
 marquee(105)
}
