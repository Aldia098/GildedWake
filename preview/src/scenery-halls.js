// Private counters. Furniture is aligned to the window, never squeezed into it.
function ticketSalon(d,id,compact){
 const {b,o,cut,path,gem,I,G,Y,C,S,W,A}=d;
 const daily=id===20,rail=daily?'#005849':'#5a163c',shade=daily?'#023435':'#301036';
 // Gold leaf wallpaper behind the cashier, separated by a dark arcade.
 for(let j=0;j<4;j++)b(0,13*j,480,20,[shade,'#35102c','#310e2a','#240d29'][j]);
 for(let i=4;i<480;i+=14)for(let j=1;j<48;j+=13){
  const x=i+(j%2?0:7);
  path([[x-6,j],[x,j-6],[x+6,j],[x,j+6],[x-6,j]],'#521530');
  b(x-1,j,3,1,'#78273b');b(x,j-1,1,3,'#78273b')
 }
 // Inner arched transoms and two dark alcoves for the illuminated signs.
 const gap=compact?62:152;
 for(const dir of [-1,1]){
  const x=240+dir*gap,w=compact?21:26;
  o(x,20,w,w,I);o(x,20,w-1,w-1,'#db7b28');o(x,20,w-3,w-3,'#1c0b22');
  b(x-w,20,w*2+1,36,I);b(x-w+2,20,w*2-3,36,'#351126');b(x-w+4,15,w*2-7,40,'#190f22');
  for(let i=0;i<13;i++){
   const angle=(i-6)*Math.PI/12;
   b(x+(w-2)*Math.sin(angle)-1,19-(w-2)*Math.cos(angle),2,2,i%3?Y:W)
  }
  for(const s of [-1,1])brassPier(d,x+s*w,14,40,3);
  // The ticket booth has one real number wheel. Small paper stubs occupy
  // the other shelf, leaving the silhouette of the signs unobstructed.
  if(dir===1||daily)marqueeCactus(d,x,53,dir===1);
  else{
   roseWindow(d,x,23,15,true);
   b(x-17,47,34,6,S);b(x-18,46,36,2,Y);
   for(let j=0;j<3;j++){
    const u=x-14+j*10,v=37-j%2*4;
    cut(u-1,v-1,10,12,I,1);b(u,v,8,10,j===1?'#c83a4b':'#fbd99a');b(u+1,v+1,6,1,j===1?Y:C);
    b(u+2,v+4,4,4,j===1?Y:'#26776a');b(u+3,v+5,2,2,W)
   }
  }
  if(!compact){
   const edge=dir<0?0:480;
   b(edge+(dir>0?-55:0),0,55,55,'#460d25');
   roseWindow(d,240+dir*208,26,19,!daily);brassPier(d,240+dir*184,0,55,5);
   velvet(d,edge,52,-dir,daily?'red':'violet',57);
   const u=240+dir*85;
   o(u,5,36,21,'#561337');o(u,3,35,19,'#a52b42');o(u,1,36,19,'#611131');
   for(let i=-30;i<=30;i+=3){
    const v=20-Math.floor(i*i/86);b(u+i,v,2,2,i%2?Y:G);
    if(!((i+30)%15))b(u+i,v+3,1,3,'#d17e2f')
   }
   gem(u,20,4,A)
  }
 }
 const ends=compact?10:16;
 for(let i=-ends;i<=ends;i++){
  const u=240+i*7,y=2+Math.round(3*Math.cos(i*.42));
  b(u-3,0,7,y+2,'#881b33');b(u-3,y,7,1,C);b(u-1,y,2,2,Math.abs(i)%2===0?G:Y)
 }
 b(0,53,480,11,rail);b(0,53,480,1,'#d07a39');b(0,54,480,1,daily?'#08be8c':'#e15465');
 for(let j=0;j<480;j+=14)b(j,56,8,1,daily?'#0d805e':'#982742');
 brassBand(d,59,0,480,shade)
}

// The Miner’s Guild concession. Crystal outcrops frame the prospector’s dial.
function crystalGrove(d,x,y,h,green=false){
 const {b,l,p,path,I,W}=d;
 const colors=green?['#055447','#0f9f81','#35ea83','#85ffcf']:['#132970','#2852b5','#188cdd','#67effa'];
 for(let i of [-1,1,0]){
  const dx=i*h*.24,z=i===0?h:i===1?h*.49:h*.65,m=x+dx,tip=m+dx*.7,w=Math.round(z*.19);
  const a=[[m-w,y],[tip-w,y-z*.74],[tip,y-z],[tip+w,y-z*.76],[m+w,y]];
  p(a,I);path(a,I,2);
  p([[m-w+1,y],[tip-w+1,y-z*.74],[tip+w-1,y-z*.76],[m+w-1,y]],colors[1]);
  p([[m,y-2],[tip,y-z*.85],[tip+w-1,y-z*.76],[m+w-1,y]],colors[0]);
  p([[tip-w,y-z*.74],[tip,y-z],[tip+w,y-z*.76],[tip,y-z*.63]],colors[3]);
  l(tip-w+1,y-z*.73,m-w+1,y-3,colors[2]);l(tip,y-z*.63,m,y-4,colors[2]);
  b(tip-1,y-z+1,2,3,W)
 }
}
function mineShaft(d){
 const {b,o,p,cut,l,lamp,gem,I,S,G,Y}=d,roll=sceneRoll(804);
 b(0,0,480,56,'#121128');
 for(let j=0;j<2;j++)for(let x=-12;x<500;){
  const w=6+roll(15),h=3+roll(24);
  const c=j?'#191635':'#2b2350',k=j?'#352446':'#46325b';
  p([[x,0],[x+w,0],[x+w-6,h*.5],[x+4,h]],c);
  l(x+3,h,x+w-5,h*.48,k);b(x+3,h,2,1,'#74486a');
  x+=w
 }
 for(let i=0;i<45;i++){
  const x=roll(480),y=43+roll(13),r=4+roll(10);
  cut(x-r,y-r,r*2,2*r,I,4);cut(x-r+1,y-r+1,r*2-2,r*2-2,'#2f2643',4);
  l(x-r+2,y-r+4,x-r+5,y-r+1,'#7c4c57')
 }
 for(let dir of [-1,1]){
  const left=dir<0,edge=left?0:480;
  for(const step of [0,1]){
   const x=edge-dir*(18+step*131),v=x+dir*(step?3:8);
   l(x,0,v,59,'#261429',13);l(x+1,0,v+1,59,'#6a302b',10);
   l(x+2,0,v+2,59,'#a64d29',2);l(x+6,0,v+6,59,'#431e2c',2);
   l(x+3,31,x-dir*33,-1,I,8);l(x+4,31,x-dir*32,-1,'#95512b',5);
   l(x+4,28,x-dir*34,-3,'#f59a3b');
   for(let k of [11,32,49]){b(x+1,k,11,5,'#1e1830');b(x+1,k,11,1,'#945346');b(x+4,k+1,2,2,G)}
   b(Math.min(x-6,x-dir*49),0,57,6,'#70312a');b(Math.min(x-6,x-dir*49),5,57,1,G);
   const u=x-dir*24;b(u,0,1,18,S);o(u,18,11,12,'#ff792213');lamp(u,18)
  }
  crystalGrove(d,edge-dir*42,54,35);crystalGrove(d,edge-dir*66,54,19,true);
  crystalGrove(d,edge-dir*132,53,23,left);
  const bend=left?82:380;
  for(let j=0;j<4;j++)gem(bend+j*6,30+(j%2)*4,j%2?4:5,j%2?Y:G)
 }
 b(0,54,480,10,'#351d28');
 for(let i=-10;i<480;i+=18){
  b(i,56,14,8,'#693729');b(i+1,57,9,3,'#924320');
  b(i+3,59,2,2,S);b(i+1,61,12,1,'#b77839')
 }
 b(0,54,480,2,'#885b55');b(0,54,480,1,'#d5b576');b(0,62,480,1,'#ac7163')
}
function trainingRing(d){
 const {b,o,p,l,cut,gem,I,G,Y,S}=d,roll=sceneRoll(92);
 b(0,0,480,48,'#230f2c');
 for(let x of [25,120,346,447]){
  p([[x-2,6],[x+4,6],[x+42,39],[x+2,39]],'#e055342e');
  p([[x,5],[x+6,5],[x+26,39],[x+6,39]],'#ffb74616');
  cut(x-9,0,18,9,I);b(x-7,4,14,4,S);
  for(let i=-1;i<=1;i++)b(x-1+i*4,5,3,3,Y)
 }
 for(let j=0;j<4;j++){
  const x=23+136*j;
  b(x,6,19,27,'#601637');b(x,9,19,2,G);b(x,12,19,1,'#c76c31');gem(x+9,21,5,Y)
 }
 const outer='#933241';
 audience(d,0,480,40,717,2);b(0,38,480,10,'#1e0f29');b(0,39,480,2,outer);
 for(const v of [18,26,34]){
  b(12,v,456,3,I);b(12,v,456,2,'#851e37');b(12,v,456,1,'#ee6152')
 }
 for(const s of [-1,1]){
  const color=s===1?'#aa1b37':'#2738a9',hi=s===1?'#f38362':'#759cff';
  for(const [x,y,w] of [[240+s*146,6,12],[240+s*212,12,18]]){
   cut(x-w/2-2,y-1,w+4,55-y,I);
   cut(x-w/2,y,w,53-y,color);b(x-w/2+1,y+3,2,47-y,hi);
   b(x-3,y+2,6,45-y,'#ffd4a6');
   for(let k=y+5;k<43;k+=6){l(x-2,k,x+2,k+3,'#783436');l(x+2,k,x-2,k+3,'#783436')}
   for(let k=0;k<3;k++){b(x-w/2,y+4+k*13,w,2,I);b(x-w/2,y+4+k*13,w,1,'#ffaf64')}
   o(x,y,w/2,2,I);b(x-w/2+1,y-1,w-1,2,hi)
  }
 }
 b(0,44,480,20,'#46182b');b(0,44,480,13,'#8a2740');b(0,44,480,1,'#ed6856');
 for(let j=0;j<72;j++){const x=roll(480);b(x,46+roll(9),4+roll(6),1,j%5?'#a2323e':'#da5440')}
 o(240,51,106,5,'#d0813c');o(240,51,101,4,'#982739');
 for(const s of [-1,1]){l(240+s*145,44,240+s*211,56,G,2);l(240+s*178,44,240+s*242,55,I)}
 brassBand(d,57,0,480,'#581735')
}
function towerGame(d){
 const {b,l,p,gem,I,G,W,A}=d;
 for(let i=0;i<8;i++)b(0,i*7,480,7,['#140d36','#221745','#302467','#3a3573','#393675','#2a2561','#1a1942','#151637'][i]);
 for(let j=0;j<100;j++){const x=j*89%480,y=(j*41+11)%29;b(x,y,1,1,j%4?'#a688e2':W)}
 for(const s of [-1,1]){
  // Receding pointed vaults around the test-of-strength cabinet.
  for(const [dist,y,w] of [[196,2,46],[134,16,37],[80,27,31]]){
   const x=240+dist*s;
   p([[x-w,52],[x-w,y+19],[x,y],[x+w,y+19],[x+w,52]],'#181337');
   for(let j of [0,4,6])d.path([[x-w,y+19+j],[x,y+j],[x+w,y+19+j]],j===0?'#b06731':j===4?'#734563':'#513571');
   for(let j=-2;j<=2;j++){
    const u=x+j*9,v=y+15+Math.abs(j)*4;
    if(v<46){b(u,v,4,48-v,'#31286b');l(u,v,u+2,v-3,'#406ab8',2);b(u+1,v,2,4,'#5b8df5')}
   }
  }
  for(let x of [240+s*164,240+s*229]){
   brassPier(d,x,0,54,7,'#341b48');
   for(let j=0;j<3;j++)gem(x,12+j*14,4,j===1?A:G)
  }
  for(let j of [140,191])roseWindow(d,240+s*j,29,j===140?11:14);
  for(let x of [240+s*113,240+s*194,240+s*217])crystalGrove(d,x,55,25-(x%3)*4)
 }
 b(0,53,480,10,'#373878');b(0,53,480,1,A);
 for(let x=12;x<480;x+=19)l(x,54,x+(x-240)*.035,59,I);
 brassBand(d,58,0,480,'#291959')
}
function hoopsCourt(d){
 const {b,p,l,o,cut,I,Y,G,A,W}=d;
 b(0,0,480,64,'#1c1436');
 // The wire cage recedes into the shadows so the flight of the ball reads
 // against it. A pair of curved light trusses frame the banked spectator seats.
 for(let x=80;x<400;x+=8){
  l(x,1,x+39,40,'#382043');l(x,1,x-39,40,'#2d1b42')
 }
 for(let k=0;k<4;k++){
  const x=116+k*82;
  p([[x-3,4],[x+4,4],[x+23,37],[x-9,37]],'#988ce412');
  for(let j=0;j<5;j++){const v=35-j*4,u=x+26+j*6;b(u,v,4,j*4,'#42214b');b(u,v,3,1,'#934473')}
 }
 for(let dir of [-1,1]){
  for(let i=0;i<135;i++){
   const x=240+dir*i,y=2+Math.round(5*Math.sin(i/136*Math.PI));
   b(x,y-2,1,3,'#7a2744');b(x,y,1,1,'#bf5650');
   if(!(i%9))b(x-1,y+1,2,1,i%3===0&&i%2?A:G)
  }
 }
 for(let j=0;j<3;j++){
  const x=167+j*73;
  cut(x-10,0,21,7,I,2);b(x-8,1,17,3,'#853045');
  for(let k=-1;k<=1;k++){b(x+5*k-1,2,3,3,G);b(x+5*k-1,2,3,1,Y)}
 }
 audience(d,95,386,41,171,1);
 b(80,37,320,3,'#742444');b(80,37,320,1,'#b85052');
 for(let x=80;x<400;x+=12)b(x,38,5,1,x%8?G:A);
 for(const s of [-1,1]){
  const x=240+s*183;
  b(x-40,0,80,39,'#321e48');b(x-39,1,78,35,'#095348');
  cut(x-24,6,48,26,'#59163c',4);cut(x-23,7,46,24,'#b3373c',3);
  // Painted beast faces at the end of the lane, with triangular teeth.
  for(const k of [-1,1]){
   p([[x+8*k,8],[x+22*k,4],[x+19*k,16]],G);
   l(x+5*k,17,x+15*k,11,Y,3);b(x+9*k,16,2,3,I)
  }
  cut(x-13,21,26,7,I);for(let i=0;i<5;i++)p([[x-12+i*5,21],[x-8+i*5,21],[x-10+i*5,25]],W);
  for(let u of [x-32,x+31]){
   b(u,3,4,34,I);
   for(let j=0;j<5;j++)b(u+1,6+j*6,2,3,j%2?Y:A)
  }
  for(let a=0;a<4;a++)l(x-23+a*16,32,x-35+a*22,44,'#4a7663');
  brassPier(d,x+s*41,0,56,6);
  audience(d,x-52,x+54,49,x,1)
 }
 b(0,41,480,24,'#9b2c24');b(0,40,480,2,G);b(0,43,480,14,'#c84029');
 for(let x=0;x<480;x+=21)l(x,43,x+(x-240)*.05,58,'#a42a28');
 o(240,50,61,6,'#f5a244');o(240,50,58,5,'#bc3424');b(240,41,2,17,Y);
 for(let s of [-1,1]){
  let x=240+s*114;
  o(x,52,42,6,Y);o(x,52,39,5,'#a82c22');b(x-14,47,30,9,'#761c34');
  l(x-s*5,43,x+s*70,56,'#ef9c49')
 }
 brassBand(d,58,0,480,'#8d1a27')
}
function ballMachine(d){
 const {b,I,Y,A}=d;
 // Broad glass case with beveled steel trim. The lights and glass sit
 // in front of the travelling carriage and are painted in craneAct.
 b(0,0,480,64,'#173a55');b(1,4,478,52,'#082039');
 for(let j=0;j<7;j++)b(4,9+j*7,472,7,['#102347','#152955','#1c3163','#234577','#296289','#377b91','#417f92'][j]);
 for(let x=7;x<480;x+=21)for(let y=13;y<52;y+=9){
  const u=x+(y%2?6:0);
  b(u-2,y,5,1,'#42708b');b(u,y-2,1,5,'#42708b');b(u,y,1,1,'#5391a1')
 }
 for(let x of [48,425]){
  roseWindow(d,x,27,18,true);
  for(let s of [-1,1]){
   const u=x+s*25;b(u,4,6,49,'#29223f');b(u+2,6,2,45,'#4bc9d8');b(u+2,8,1,34,A)
  }
 }
 b(0,0,480,9,I);b(0,1,480,3,'#d24b43');b(0,1,480,1,Y);
 b(0,5,480,1,'#ccd9e9');b(0,6,480,1,'#4a6c8a');
 for(let j=0;j<480;j+=8)b(j,7,4,1,'#a4999b');
 b(0,56,480,8,'#411933')
}

// A wide cutaway of the parlor. The fixed table edge is at +/- 148 px;
// the hand and discard stacks have their own compact arrangement.
function domanParlor(d){
 const {b,cut,p,gem,o,path,I,Y,C,S,G}=d;
 b(0,0,480,64,'#751b33');
 for(let y=0;y<76;y+=14)for(let x=-12;x<500;x+=27){
  const u=x+(y%28?13:0);
  path([[u-13,y],[u,y-7],[u+13,y],[u,y+7],[u-13,y]],'#ae3641');
  path([[u-7,y],[u,y-4],[u+7,y],[u,y+4],[u-7,y]],'#4c192c');b(u-1,y-1,3,3,'#c35740')
 }
 for(const dir of [-1,1]){
  const x=240+dir*177;
  // Curved, quilted chair backs on a crimson carpet.
  cut(x-24,5,49,55,I,8);cut(x-22,7,45,51,C,7);cut(x-21,8,43,49,Y,6);cut(x-20,9,41,47,'#4e142c',6);
  cut(x-17,10,35,44,'#9b1730',5);b(x+dir*13-1,13,3,37,'#dd4350');
  for(let i=0;i<4;i++){
   let u=x-12+i*8;
   for(let j=0;j<4;j++){
    const v=18+j*10;path([[u-4,v],[u,v-5],[u+4,v],[u,v+5],[u-4,v]],'#72122a');b(u,v,1,1,G)
   }
  }
  for(let y of [9,52]){
   cut(x-20,y-3,42,7,S,3);b(x-17,y-1,33,2,'#f38849');b(x-9,y-1,16,1,Y);
   gem(x+dir*15,y,3,G)
  }
  const u=240+dir*223;
  b(u-14,0,29,64,I);b(u-11,0,23,64,'#481932');
  for(let j=-2;j<=2;j++)b(u+j*5,0,1,64,'#a84833');
  o(u,28,12,12,'#f5a12225');o(u,28,9,10,'#d3382e');o(u,28,6,9,'#ff9c52');
  b(u-8,22,17,1,Y);b(u-8,33,17,1,C);b(u,36,1,9,G);b(u-2,42,5,5,'#d24232');
  for(const v of [17,37])b(u-5,v,11,2,G);
  b(u-3,25,6,6,C);b(u-2,26,4,3,Y);b(u,23,1,10,C)
 }
 cut(87,-10,306,86,'#1e1321',14);cut(89,-6,302,78,'#de7f32',12);
 cut(91,-4,298,74,'#59212b',11);cut(94,-2,292,68,'#193132',9);
 cut(96,-1,288,66,'#007555',8);cut(98,0,284,64,'#075046',8);
 for(let i=0;i<4;i++){
  const k=i*3;cut(101+k,k,278-2*k,64-2*k,i%2?'#0d6858':'#0e6051',6)
 }
 for(let dir of [-1,1]){
  const x=240+dir*123;
  for(let j=0;j<4;j++){
   const z=j*Math.PI/2;
   p([[x,32],[x+6*Math.cos(z-.5),32+6*Math.sin(z-.5)],[x+14*Math.cos(z),32+14*Math.sin(z)],
    [x+6*Math.cos(z+.5),32+6*Math.sin(z+.5)]],'#18836b')
  }
  o(x,32,4,4,'#0e6858');o(x,32,2,2,'#18896c')
 }
}

function cardSalon(d,id){
 const archive=id===21;
 const {b,o,cut,path,gem,Y,G,I,C,A}=d;
 const roll=sceneRoll(id*14);
 b(0,0,480,64,archive?'#33101c':'#290e35');
 if(archive){
  // Each book gets its own binding, height and tooling, grouped by shelf.
  for(let k=0;k<3;k++){
   const y=k*18+14;
   for(let x=-3;x<480;){
    const h=8+roll(9),w=3+roll(5);
    b(x,y-h,w-1,h,['#752535','#2f5962','#ad5030','#6b3936','#49244b','#aa7944'][roll(6)]);
    b(x+1,y-h+1,1,h-2,'#ee9c5c44');
    if(w>=5){b(x+1,y-3,w-3,1,'#fda755');b(x+1,y-h+2,w-3,1,'#e49946')}
    x+=w
   }
   b(0,y,480,4,'#3c1622');b(0,y,480,1,'#98532d')
  }
  cut(72,2,336,55,I,8);cut(74,4,332,51,C,7);cut(75,5,330,50,'#461932',5);
  for(let j=0;j<5;j++){
   const u=116+j*62;
   cut(u-26,8,52,43,'#753335',8);cut(u-25,9,50,42,'#371831',8);
   path([[u-23,20],[u,9],[u+23,20]],'#ae5e3a')
  }
  for(let x of [64,416]){brassPier(d,x,0,55,5);d.lamp(x,14)}
  b(0,52,480,12,'#4f242d');b(0,52,480,2,'#985131');b(0,55,480,1,'#bf6d3d');
  for(let dir of [-1,1])for(let j=0;j<3;j++){
   const x=240+dir*197-(dir>0?21:11)-j*2,y=50-j*5;
   b(x,y,25,6,I);b(x+1,y+1,24,4,j%2?'#1f6471':'#b02933');b(x+3,y+2,22,2,Y);b(x+2,y,16,1,G)
  }
 }else{
  // A green baize table under a jewel-fringed canopy.
  for(let i=0;i<42;i++){
   const x=i*12,v=3+Math.round(Math.sin(i*.71)*2);
   b(x,0,11,v+1,'#6f214e');b(x,v,11,1,C);b(x+5,v+1,1,4,'#eb8b39');b(x+4,v+5,3,2,'#b76837')
  }
  for(let x=32;x<460;x+=65){
   for(const s of [-1,1])path([[x,6],[x+s*30,23],[x,42]],'#471443');
   gem(x,19,5,'#825668')
  }
  for(const s of [-1,1]){
   const x=240+s*185;
   roseWindow(d,x,20,16,true);brassPier(d,240+s*157,0,52,5);
   velvet(d,s===1?479:0,65,-s,'violet',54)
  }
  b(0,51,480,12,'#005349');b(0,51,480,1,'#c08346');b(0,52,480,1,'#198b70');
  o(240,57,170,5,'#0f7961');o(240,57,166,4,'#005a54');
  for(let x of [52,428]){
   o(x,54,19,2,I);cut(x-10,48,21,6,I);b(x-8,49,17,3,C);b(x-6,49,11,1,Y);b(x-3,36,7,13,'#e99635');
   gem(x,35,10,A);gem(x,35,6,'#078287');gem(x,35,3,Y);b(x-7,46,15,2,G)
  }
 }
 brassBand(d,58,0,480,archive?'#672328':'#164548')
}
function marinerChart(d){
 const {o,p,l,b,gem,path,I,Y,C,S,G}=d,roll=sceneRoll(500);
 const water='#0a526d',sand='#f9c475',coast='#c77942';
 b(0,0,480,64,'#4e1926');b(12,0,456,64,water);
 for(let j=0;j<86;j++){
  const x=roll(480),y=roll(64);
  path([[x,y],[x+2,y-1],[x+4,y],[x+7,y-1],[x+9,y]],'#16758a')
 }
 for(const [x,y,w,h]of [[48,11,43,19],[36,37,23,26],[144,1,50,9],[192,61,33,11],[282,0,35,13],[349,64,44,11],[430,8,44,17],[457,40,42,29],[86,53,29,14],[301,39,13,7]]){
  const a=[];
  for(let j=0;j<23;j++){
   let angle=j*Math.PI*2/23,z=.66+roll(5)*.095;
   a.push([x+w*z*Math.cos(angle),y+h*z*Math.sin(angle)])
  }
  path([...a,a[0]],'#409a9c',4);p(a,sand);path([...a,a[0]],coast);
  for(let j=0;j<5;j++){
   const u=x+roll(w)-w/2,v=y+roll(h)-h/2;
   p([[u-4,v],[u,v-5],[u+4,v]],'#aa6a37');l(u,v-5,u+4,v,'#fae0a6')
  }
 }
 for(let x of [77,396]){
  const y=x===77?34:45;
  for(let j=0;j<8;j++){
   const angle=j*Math.PI/4;
   l(x,y,x+13*Math.cos(angle),y+13*Math.sin(angle),'#68b2ae')
  }
  o(x,y,6,6,'#123e54');o(x,y,5,5,'#2a8996');gem(x,y,4,Y)
 }
 for(let j of [0,1]){
  const x=j===0?18:462;
  b(x-16,0,32,64,'#59212b');b(x-14,0,28,64,coast);b(x-10,0,20,64,sand);b(x+5,0,4,64,Y);
  for(const y of [9,54]){
   o(x,y,15,9,I);o(x,y,13,8,coast);o(x,y,11,7,sand);o(x,y,8,5,C);o(x+1,y,6,4,sand);o(x+1,y,3,2,coast);b(x,y,3,1,Y)
  }
  b(x-14,26,28,9,S);b(x-14,28,28,4,'#bd2e3c');gem(x,30,5,G)
 }
 for(const y of [0,63])for(let i=30;i<450;i+=10){b(i,y,9,1,G);b(i,y?61:2,2,1,Y)}
}
function openArena(d){
 const {o,p,l,b,gem,I,Y,G,W,B}=d;
 for(let i=0;i<6;i++)b(0,i*9,480,10,['#19548f','#3285c9','#57b7e7','#a2dde9','#ffe5ad','#fcaa6a'][i]);
 for(let x of [101,183,291,352]){
  let v=4+x%14;o(x,v,14,3,B);o(x-5,v-2,6,3,W);b(x-14,v,34,1,W)
 }
 for(const s of [-1,1]){
  const x=s===-1?0:480;
  for(let k=0;k<4;k++){
   const z=7+k*12,span=68+k*26;
   b(s===1?480-span:0,z,span,16,'#703242');
   b(s===1?480-span:0,z,span,4,'#dd9144');b(s===1?480-span:0,z,span,1,Y);
   audience(d,s===1?480-span+2:0,s===1?480:span-2,z,k*59+span,1)
  }
  for(let j=0;j<3;j++){
   const u=x-s*(9+j*29),v=5+j*4;
   brassPier(d,u,v,57-v,4);
   p([[u-10,v],[u+11,v],[u+8,v+27],[u,v+36],[u-8,v+27]],I);
   p([[u-8,v+1],[u+9,v+1],[u+7,v+24],[u,v+32],[u-6,v+24]],s>0?'#b0273d':'#263d8d');
   l(u-8,v+2,u+8,v+2,G,2);gem(u,v+16,5,Y)
  }
  d.cord(240+s*170-52,0,240+s*170+52,-2,8);
 }
 b(0,51,480,12,'#963237');b(0,51,480,1,Y);b(0,53,480,1,'#e97647');
 for(let j=-3;j<=3;j++)b(166+24*(j+3),55,6,2,'#d55536');
 brassBand(d,58)
}
function trophyHall(d){
 const {o,b,p,l,gem,I,G,Y,C}=d;
 b(0,0,480,64,'#450d2c');
 for(let v=0;v<5;v++){
  const x=36+102*v;
  roseWindow(d,x,13,21,!!(v%2));b(x-30,26,61,31,'#6b0f2b');
  for(let i=-2;i<=2;i++){b(x+i*9,29,5,27,'#921732');b(x+i*9,29,1,27,'#b92436')}
 }
 for(let j of [-1,1]){
  const x=240+j*173;
  for(let s of [-1,1])brassPier(d,x+17*s,0,55,6);
  velvet(d,j===1?479:0,61,-j,'red',58);
  p([[240+79*j,0],[240+101*j,0],[240+19*j,53],[240-8*j,53]],'#ffbf4227');
  p([[240+83*j,0],[240+90*j,0],[240+10*j,53],[240+1*j,53]],'#ffed8c25');
  o(x,47,12,4,I);o(x,45,13,3,C);o(x,44,11,2,Y);gem(x,34,9,'#ea5c35');gem(x,34,5,Y)
 }
 for(let i=0;i<3;i++){const y=49+4*i;b(0,y,480,5,'#85172f');b(0,y,480,1,'#e5603b');b(0,y+3,480,1,'#60122f')}
 for(let s of [-1,1]){l(240+s*81,49,240+106*s,63,G,2);l(240+s*90,49,240+114*s,63,Y)}
 brassBand(d,59,0,480,'#761327')
}
