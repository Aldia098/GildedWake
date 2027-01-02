function arcadePortrait(d){
 switch(d.id){
  case 'axe':return forestPortrait(d);
  case 'pick':return quarryPortrait(d);
  case 'claw':return cranePortrait(d);
  case 'toss':return courtPortrait(d);
  case 'punch':return ringPortrait(d);
  case 'hammer':return towerPortrait(d)
 }
}
function forestPortrait(d){
 const {b,o,l,g,sky,f,t,glint,play,prop,Y}=d;
 const {sin,cos,round:R}=Math,rng=sceneRoll(105);
 const {spruce,fern,leaves,cap}=grovePlants(d);
 sky(53,3,88,23,13);
 for(let j=0;j<3;j++){
  const ink=['#273054','#102943','#082132'][j];
  for(let x=-5;x<166;x+=7){
   const v=37+j*9+R(6*cos(.082*x+j));
   o(x,v,9,6,ink);spruce(x,v,8+rng(17),ink)
  }
 }
 b(0,57,160,55,'#072732');
 for(let j=0;j<22;j++)leaves(rng(161),49+rng(22),.7+rng(6)*.11,['#09242d','#0e3f38','#206441','#468040']);
 g.drawImage(oakBower(f,true),-16,0);
 forestHillside(d);
 for(let x=0;x<=160;x+=11)leaves(x,1+rng(5),1.2,['#072a2b','#10432f','#216039','#48933b']);
 for(let x of [7,18,40,53,111,130,156]){
  const y=8+rng(11),u=x+R(2*sin(t+x));
  l(x,3,u,y,'#165534');b(u-2,y-1,3,3,'#237446');b(u,y+1,1,2,'#6c9e39');
 }
 for(let j=0;j<12;j++){
  const u=57+j*5+R(4*sin(t+j)),v=17+rng(33)+4*cos(t+j);glint(u,v,j*2,Y,2)
 }
 b(0,84,160,28,'#3e2330');b(0,86,160,13,'#683427');
 for(let i=0;i<73;i++){
  const x=rng(160),y=82+rng(23);b(x,y,2+rng(8),1,['#c06629','#81421e','#3c2432','#a85529'][rng(4)])
 }
 for(let x=-6;x<=160;x+=8){
  leaves(x,81+rng(5),.8,['#092833','#135135','#397733','#85b238']);
  fern(x,84,5+rng(5),x%3===0)
 }
 for(let [x,y] of [[9,80],[140,83],[147,84],[38,81]])cap(x,y,3);
 play(36);
 for(let x=-3;x<175;x+=10)leaves(x,109+rng(5),1.35,['#0a1d2a','#103936','#17603a','#328840']);
 for(let i=0;i<22;i++)fern(rng(160),107+rng(8),4+rng(8),i%2);
 prop('logs',144,94,27,20);cap(14,106,5);cap(6,108,3);cap(88,111,3);cap(96,109,4)
}
// In the portrait the cabin is uphill from the track. The turf meets
// the sill and the footpath widens as it winds down behind the ferns.
function forestHillside(d){
 const {b,p,g,f}=d,{fern,leaves}=grovePlants(d);
 const fir='#0e4036',moss='#245e3a',grass='#467c3e';
 p([[103,80],[114,58],[123,52],[147,51],[159,54],[159,85],[103,85]],'#0b3433');
 p([[110,71],[119,54],[137,52],[159,54],[159,67],[144,72],[115,80]],fir);
 p([[114,64],[122,53],[159,54],[155,58],[140,62],[132,59]],moss);
 g.drawImage(woodcutterCabin(f,true),0,0,56,53,102,2,56,53);
 // Broken stone footing just below the side wall.
 b(137,53,15,3,'#202430');
 for(const [x,w] of [[138,4],[143,3],[147,5]]){
  b(x,53,w,2,'#40353a');b(x,54,w-1,1,'#675043')
 }
 // The threshold casts a short shadow. Only the top steps catch lamplight.
 p([[127,55],[135,55],[130,59],[139,62],[144,64],[144,67],[134,72],[130,76],[133,83],
    [116,83],[116,76],[122,72],[134,67],[134,65],[124,62],[122,60],[122,58]],'#452f33');
 p([[128,55],[134,55],[129,58],[129,60],[141,63],[143,65],[143,67],[130,73],[127,77],
    [128,81],[118,81],[117,76],[134,68],[136,66],[135,64],[125,61],[123,59]],'#75503a');
 p([[128,55],[134,55],[128,59],[139,63],[142,65],[140,67],[136,68],[138,65],
    [126,61],[123,59]],'#8a5937');
 for(const [x,y,w] of [[127,55,8],[125,57,6],[124,59,4],[129,61,3],[135,63,4],[140,65,2],[136,68,3],[128,71,4],[124,74,2]])
  b(x,y,w,1,y<60?'#d08b44':'#ab7040');
 const bush=['#0a3030',fir,moss,grass];
 for(const [x,y,k] of [[117,60,.53],[146,58,.65],[156,56,.72],[152,65,.85],[121,68,.76],[145,73,.89],[157,70,1],[135,79,.9]])
  leaves(x,y,k,bush);
 for(const [x,y,w] of [[119,58,3],[136,57,4],[150,57,3],[125,65,3],[147,67,5],[135,73,2],[131,76,5]])
  b(x,y,w,1,grass);
 for(const [x,y,w] of [[128,66,3],[146,62,4],[149,63,5],[122,69,4],[132,74,3]]){
  b(x-1,y,w+2,2,'#143536');b(x,y-1,w,2,'#435453');b(x+1,y-1,w-2,1,'#72775d')
 }
 fern(119,65,4);fern(151,64,5);fern(138,75,4)
}
function quarryPortrait(d){
 const {b,p,o,l,path,cut,glint,glow,lantern,play,I,C,G,Y,A}=d;
 const rng=sceneRoll(7482);
 b(0,0,160,112,'#0e0e25');
 // Two rows of hanging basalt teeth, timber braces, narrow gold seams.
 for(let j=0;j<9;j++)for(let i=-1;i<11;i++){
  const u=i*16+(j%2)*8,v=j*12;
  const c=['#211b38','#251d42','#19162c','#292040'][rng(4)];
  cut(u,v,16,12,c,3);b(u+3,v,9,1,'#413254');b(u+2,v+2,4,1,'#302849')
 }
 for(let i=0;i<22;i++){
  const x=i*8,h=12+rng(19);
  p([[x-7,0],[x+9,0],[x+1,h]],'#100c25');p([[x-5,1],[x+1,2],[x+1,h-4]],'#4f3554');
  l(x-5,1,x,h-6,'#2a2860')
 }
 for(let dir of [-1,1]){
  const x=dir<0?6:145;
  b(x,8,10,94,I);b(x+1,9,8,90,'#73362c');b(x+2,9,2,84,C);
  l(x+2,41,x+3-dir*32,10,I,7);l(x+3,41,x+3-dir*32,10,'#a14c2c',4);
  l(x+4,42,x+4-dir*32,11,'#dc7432');
  for(let y of [13,47,83]){b(x-1,y,13,6,I);b(x,y+1,11,4,'#3e3c56');b(x+1,y+2,2,2,Y)}
  lantern(x+4-dir*21,28,12);
  const z=80+dir*9;
  path([[z,20],[z+dir*16,29],[z+dir*13,33],[z+dir*23,42],[z+dir*36,48]],'#78403b',2);
  for(let j=0;j<6;j++){const u=z+dir*(j*5+6),v=28+3*j;b(u,v,2,1,G);glint(u,v,u)}
 }
 b(0,5,160,11,I);b(0,6,160,8,'#743334');b(0,6,160,2,'#e58739');
 for(let i=0;i<26;i++)b(rng(157),9+rng(5),3+rng(14),1,'#a95431');
 for(let x of [10,149]){cut(x-6,4,13,14,I,2);cut(x-5,5,11,12,'#575671',1);b(x-3,6,7,1,'#c2bdd6');o(x,11,3,3,I);b(x-1,9,3,3,G)}
 for(let [x,y,h] of [[3,69,29],[154,67,32],[35,84,35],[122,81,28],[63,28,20],[79,27,22],[95,28,17]]){
  glow(x,y-h/2,h*.7,'#318fff');crystalGrove(d,x,y,h,x===79||x===122);glint(x-1,y-h+3,x,A)
 }
 b(0,88,160,24,'#2e1a31');
 for(let i=0;i<13;i++){b(i*14,90,10,18,'#905133');b(i*14,90,2,18,'#cc6936')}
 for(let y of [92,102]){b(0,y,160,4,I);b(0,y,160,2,'#594e6a');b(0,y,160,1,'#cfb6ab')}
 play(35);
 for(let x of [0,9,15,37,71,100,126,149,155]){const h=2+rng(5);o(x,110,h+4,h+1,I);o(x-1,109,h+1,h-1,'#423049');b(x-3,109-h,5,1,'#70507b')}
 crystalGrove(d,154,114,25,true);crystalGrove(d,7,114,15)
}
function cranePortrait(d){
 const {b,l,cut,o,star,g,glow,play,glint,f,I,G,Y,W,A}=d;
 b(0,0,160,112,'#321047');
 // Painted back wall under a single unbroken pane; the claw's shadow and
 // diagonal highlights belong inside that pane, in front of the rail.
 for(let i=0;i<9;i++)b(0,24+i*7,160,7,['#1d1746','#1b2058','#183776','#17417f','#155084','#16598a','#1b6098','#3183bf','#46adca'][i]);
 for(let j=0;j<23;j++){
  const x=(37*j+1)%155,y=31+(j*33%34);
  star(x,y,j%3?'#5a96c6':'#ffe590',1+j%3);glint(x,y,j*2,A)
 }
 for(let x of [19,46,78,110,143]){o(x,74,15,12,'#3a85a5');o(x+5,75,14,15,'#4595b0')}
 b(0,24,160,3,I);b(0,26,160,1,A);
 play(24);
 const side=caseJamb();g.drawImage(side,0,24);g.drawImage(side,152,24);
 b(0,0,160,24,'#5e1736');cut(1,1,158,21,I,5);cut(2,2,156,19,G,5);cut(3,3,154,17,'#bd2548',5);
 for(let i=0;i<11;i++){
  const x=10+i*14;
  if(i===5)continue;
  const hot=d.age(i*3)<7;
  o(x,11,6,6,I);o(x,11,5,5,['#12aabd','#ff5565','#f6a233','#9043c3'][i%4]);
  b(x-3,8,4,2,hot?W:Y);b(x-2,14,4,1,'#72305b');
  if(hot){star(x,11,W,3);glow(x,11,9)}
 }
 // Winged prize ball at the crown and a recessed prize hatch below.
 for(let s of [-1,1])for(let i=0;i<3;i++)l(80+s*6,11+i*2,80+s*(14-i*2),6+i*4,W,2);
 o(80,11,10,10,I);o(80,11,9,9,G);o(80,11,8,8,'#04868f');d.medal(80,11,7);
 b(0,86,160,26,'#6a1940');b(0,87,160,3,'#ed425c');b(0,87,160,1,Y);
 for(let i=0;i<16;i++)b(i*10,91,7,17,i%2?'#ad2751':'#85214c');
 for(let i=0;i<4;i++){cut(26+i*16,94,15,9,I,2);b(28+i*16,95,11,4,i%2?G:A);b(29+i*16,95,8,1,W)}
 cut(102,92,54,17,I,3);cut(104,93,50,14,G,2);cut(105,94,48,13,'#220e26',2);b(107,95,44,3,'#501c39');
 if(f>=23||f<5){
  const y=Math.min(102,95+3*d.age(23));o(129,y,6,6,'#2970d2');b(123,y,13,2,Y);b(126,y-4,4,1,W);glint(136,98,0)
 }
 b(103,106,52,2,'#ffad44');b(0,108,160,4,I);b(0,108,160,1,G)
}
function courtPortrait(d){
 const {b,p,l,o,cut,play,sky,glint,I,Y,G,W}=d;
 sky(54,1,108,18,12);d.city(56,14);
 for(let x of [9,149])casinoSpire(d,x,21,14,'#ca5a5b',54);
 d.cord(0,0,160,1,8);
 audience(d,0,160,66,314,3);b(0,65,160,6,I);b(0,66,160,1,G);b(0,68,160,3,'#73234e');
 // The glowing scoreboard increments only as the shot passes through the hoop.
 cut(53,12,55,22,I,4);cut(54,13,53,20,G,4);cut(55,14,51,18,'#331531',3);
 for(let i=0;i<5;i++){const x=61+10*i;d.medal(x,23,4,d.f>=15&&d.f<=21?Y:'#af5164');glint(x,23,15+i,W)}
 b(0,71,160,41,'#82332a');
 for(let j=0;j<15;j++){
  const u=j*12-8;
  p([[u,71],[u+11,71],[u*1.35-24,112],[u*1.35-39,112]],['#96502e','#b85d32','#c76b37'][j%3])
 }
 for(let j=0;j<4;j++)b(0,73+j*11,160,1,'#78372f');
 o(143,92,40,15,Y);o(143,92,38,14,'#923333');o(143,92,24,9,Y);o(143,92,22,8,'#c94b35');
 l(4,74,0,105,W,2);b(0,106,160,2,Y);play(35)
}
function ringPortrait(d){
 const {b,p,l,o,cut,play,glint,age,marquee,I,G,C,Y}=d;
 b(0,0,160,112,'#27102c');
 for(let x of [0,32,128,160]){
  roseWindow(d,x,24,16);
  for(let dir of [-1,1])brassPier(d,x+dir*17,0,49,2)
 }
 for(let j=0;j<12;j++){const x=8+j*13;b(x,0,3,5,G);b(x-1,4,5,2,age(j*2)<8?Y:C)}
 for(let dir of [-1,1]){
  const x=80+dir*56;
  p([[x-4,3],[x+4,3],[80+dir*11,81],[80-dir*30,81]],'#fff19624');
  for(let j=0;j<3;j++)l(80+dir*9,24-j*4,80+dir*(19+3*j),22-j*6,G,3)
 }
 o(80,18,17,17,I);o(80,18,15,15,G);o(80,18,13,13,'#931935');d.medal(80,18,11);glint(80,13,6);
 audience(d,0,160,69,294,6);b(0,69,160,43,'#59233d');
 o(80,88,90,16,'#fa7647');o(80,88,87,15,'#79203b');o(80,88,60,12,'#9a2e42');o(80,88,56,11,'#6c1834');
 for(let y of [51,64,76]){b(0,y,160,4,I);b(0,y,160,2,'#c02c46');b(0,y,160,1,'#ff9658')}
 for(let x of [0,149]){
  cut(x,41,11,50,I);for(let j=0;j<3;j++){
   const y=44+15*j;cut(x+1,y,9,13,x===0?'#196199':'#d02943');b(x+2,y+1,6,1,Y)
  }
 }
 play(33);marquee(101);b(0,109,160,2,C)
}
function towerPortrait(d){
 const {b,p,o,l,sky,city,glint,play,marquee,I,W,A,B}=d;
 sky(61,3,116,19,13);city(65,36);
 for(let x of [16,33,126,143]){
  const h=x%2?36:22;
  p([[x-7,67],[x-5,h+9],[x,h],[x+5,h+9],[x+7,67]],I);
  p([[x-3,h+10],[x,h+2],[x+3,h+10],[x,15+h]],'#28b2ff');
  l(x-3,h+10,x,h+2,W);b(x-4,h+14,9,1,'#a484ff');
  for(let y=h+17;y<60;y+=5)b(x-2,y,5,2,'#5470cb')
 }
 for(let i=0;i<6;i++){
  const v=6+i*11;
  l(0,v,30,v+10,'#5a5a992e');l(160,v,130,v+10,'#5a5a992e')
 }
 d.carpet(67,'#261445','#493579');
 for(let j=0;j<3;j++){
  const v=83+j*7;
  o(80,v,62+j*6,7,I);o(80,v-1,61+j*6,6,j%2?'#237293':'#3e528f');o(80,v-2,58+j*6,5,'#231848')
 }
 for(const x of [19,54,80,105,140])glint(x,13+(x*11)%23,x,A,4);
 d.sparks(58,17,11,15,A);d.sparks(137,14,18,10,B);
 play(31);marquee(105,'#252868')
}
