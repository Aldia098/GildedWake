function showPortrait(d){
 if(d.id==='air')return flightPortrait(d);
 if(d.id==='slice'||d.id==='wind')return ringShow(d);
 const {b,o,path,sky,city,sparks,play,t,marquee,prop,I,Y,G,W,K,A,B}=d;
 const {sin,cos,round:R}=Math,keys=d.id==='keys';
 sky(keys?64:71,keys?0:3,keys?44:121,keys?27:19,keys?16:13);
 sparks(keys?107:73,18,15,17,Y);sparks(keys?24:26,14,4,12,A);sparks(143,23,7,10,K);
 city(keys?73:85,keys?856:93,true);
 if(keys){
  casinoSpire(d,62,40,17,A,75);casinoSpire(d,8,47,21,K,75);
  // String lights overhead, an uninterrupted view of the skyline between
  // the caster and the target, and a keyboard on the lip of the theatre.
  for(let s of [-1,1]){
   const y=x=>R(10-11*Math.pow(x/61,2));
   for(let x=0;x<64;x++)b(80+s*x,y(x),1,1,'#913755');
   for(let x=5;x<65;x+=8){const u=80+s*x,v=y(x);b(u-1,v,3,3,x%3?G:K);b(u,v,1,2,W)}
  }
  for(let i=0;i<4;i++){
   const x=16+i*19+R(2*cos(t+i)),y=10+i%2*5+R(2*sin(t*2+i)),c=[K,B,Y,A][i];
   o(x,y,2,1,c);b(x+1,y-5,1,6,c);b(x+1,y-6,3,2,c)
  }
  d.carpet(74,'#28152f','#50274c');
  for(let i=0;i<16;i++){
   const x=3+i*10,h=2+R(6*(1+sin(t*5+i*.8)));
   b(x,87-h,4,h,'#115358');b(x,87-h,4,1,A);
   for(let j=2;j<h;j+=3)b(x,87-h+j,4,1,'#241737')
  }
  b(0,88,160,12,I);b(0,88,160,2,'#ab4a32');b(0,88,160,1,Y);
  play(40);marquee(104);
 }else{
  festivalWheel(d,38,54,24,true);casinoSpire(d,107,49,24,K,86);casinoSpire(d,143,50,19,A,86);
  prop('zeppelin',79+R(13*cos(t)),11+R(3*sin(t*2)),29,17);
  // A train crosses an elevated lit viaduct in front of the rides.
  b(0,85,160,27,'#291935');
  for(let j=0;j<60;j++){
   const x=j*31%164-4,y=91+(j*17)%20;
   b(x+R(3*sin(t*2+j)),y,2+j%5,1,j%4?'#6f3253':G)
  }
  for(let i=0;i<6;i++){
   const x=2+i*31;
   b(x-1,86,5,26,I);b(x,87,3,24,'#783644');b(x,87,1,24,G);
   path([[x,108],[x+4,99],[x+9,96],[x+21,96],[x+27,99],[x+31,108]],'#65283f',3);
   path([[x,107],[x+4,98],[x+9,95],[x+21,95],[x+27,98],[x+31,107]],Y)
  }
  marquee(86);b(0,84,160,3,I);b(0,84,160,1,G);play(30);
  b(0,109,160,3,I);b(0,109,160,1,'#e57738')
 }
}
function ringShow(d){
 const {b,o,p,path,l,gem,lantern,sky,city,play,t,age,glow,I,C,S,G,Y,W,A}=d;
 const {PI,cos,sin,sqrt,round:R}=Math,blade=d.id==='slice';
 const tiles=['#ffa558','#ffde55','#d9e963','#23dc9c','#4ddfff','#977bf0','#f6649c'];
 b(0,0,160,112,blade?'#48152b':'#231432');
 if(blade){
  sky(42,0,79,23,15);city(55,362);
  // A pagoda balcony, red lattice and bronze bells frame the bamboo cut.
  for(let s of [-1,1]){
   const x=80+s*57;
   b(x-15,0,31,51,I);b(x-14,0,29,51,'#71182d');
   for(let i=-3;i<=3;i++){b(x+4*i,3,2,48,'#b14527');b(x+4*i,4,1,47,'#f08d34')}
   for(let y of [6,25,42]){b(x-14,y,29,4,'#3b1631');b(x-14,y,29,1,C)}
   velvet(d,s<0?0:159,29,-s,'red',57);
   lantern(80+s*38,26,0);lantern(80+s*58,17,0)
  }
  for(let j=0;j<6;j++)b(32+2*j,j*2,96-4*j,2,j%2?'#4f1f34':'#311426');
  b(26,10,108,1,G);b(36,12,88,1,C);
  for(let i=0;i<13;i++){const x=32+i*8;gem(x,10,i===6?4:2,i===6?A:Y)}
 }else{
  for(const x of [2,42,80,118,158]){
   const r=x===80?20:15;
   o(x,24,r+3,r+5,I);roseWindow(d,x,21,r,x===80);
   for(const s of [-1,1])brassPier(d,x+s*18,0,55,3)
  }
  for(const x of [22,138]){
   o(x,49,12,4,I);o(x,48,10,3,C);o(x,47,8,2,Y);
   glow(x,33,15,'#64e5fc');
   for(let i=-5;i<=5;i++){
    const h=19+R(8*cos(t+i*.36));
    l(x+i,46,x+i*2,h,'#79fcef45');b(x+i*2,h,1,2,A);
    b(x+i,47-age(i*2,12)*2,1,2,W)
   }
  }
 }
 b(0,51,160,62,I);audience(d,0,160,60,420,2);b(0,60,160,2,'#bc521e');b(0,60,160,1,Y);
 for(let j=0;j<11;j++)for(let i=-1;i<30;i++){
  const x=i*6+j%2*3,y=62+j*5;
  p([[x-5,y],[x,y-3],[x+5,y],[x,y+3]],tiles[(i+j*3+7)%7]+(blade?'4a':'66'))
 }
 // The runner's feet, floor warnings and bamboo impacts all share the
 // projection used for the stained glass rim.
 o(80,85,79,20,I);o(80,88,78,17,'#ce7228');
 for(let x=-78;x<=78;x++){
  const y=80+R(17*sqrt(1-(x/78)**2));
  b(80+x,y,1,10,I);b(80+x,y,1,2,C);
  for(let k=0;k<4;k++)b(80+x,y+2+k,1,1,tiles[Math.floor((x+78+k)/4)%7]);
  b(80+x,y+6,1,1,G);b(80+x,y+7,1,1,S);
  if(age((x+78)/6.5)<.55)b(80+x,y+1,1,6,W)
 }
 const floor=blade?'#4a172b':'#231627';
 for(let [r,h,c]of [[79,18,I],[78,17,G],[76,16,S],[72,15,Y],[70,14,floor],[64,12,'#9d5324'],[62,11,floor]])o(80,79,r,h,c);
 const at=(a,r,h)=>[80+cos(a)*r,79+sin(a)*h];
 for(let j=0;j<20;j++){
  const a=PI*j/10;path([at(a,19,3),at(a+.13,43,8),at(a,60,11),at(a-.13,43,8),at(a,19,3)],'#904b2a');
  b(...at(a,68,13),2,1,G)
 }
 play(39);
 for(let i=0;i<17;i++)d.glint((13+i*31)%160,45+(i*7)%15,2*i,blade?Y:A,2)
}
function flightPortrait(d){
 const {b,o,p,l,sky,play,t,age,I,S,W,A,G}=d;
 const {sin,cos,round:R}=Math,rng=sceneRoll(977);
 sky(64,2,123,16,10);
 for(let i=0;i<11;i++){
  const x=i*20-18+R(4*cos(t)),v=8+rng(19);
  o(x,v,13,3,'#d9fbff');o(x+5,v-2,8,4,'#f5feeb');b(x-13,v+2,31,1,'#b8e4fb')
 }
 for(let j=0;j<2;j++)for(let i=0;i<13;i++){
  const x=i*15-12,y=31+rng(16)+j*8;
  p([[x-26,68],[x-5,y+6],[x,y],[x+6,y+2],[x+26,68]],j?'#276657':'#3d829b');
  p([[x-20,68],[x-1,y+1],[x+6,y+4],[x+16,68]],j?'#426f3d':'#4a9e9a');
  for(let k=0;k<14;k++)b(x+rng(14)-7,y+7+rng(8),2,2,j?'#66a849':'#74baa8')
 }
 for(let x of [6,18,131,152])coastalPalm(d,x,66,12+rng(13),x%3>0);
 b(0,65,160,47,'#06446a');
 for(let i=0;i<8;i++)b(0,65+i*3,160,2,['#1dbcb9','#259ca4','#0d8098','#1a6a87'][i>>1]);
 for(let j=0;j<64;j++){
  const q=age(2*j)/24,x=80+(rng(160)-80)*(.88+.29*q),v=66+R(25*q*q);
  b(x,v,rng(7)+2,1,j%5===0?W:'#63dbd8')
 }
 play(34);
 // The top of the dashboard comes from the shooting animation. Continue
 // the curving brass lip into the lower instrument bank.
 for(let j of [-1,1]){
  p([[80+j*80,91],[80+j*41,95],[80+j*35,112],[80+j*80,112]],I);
  l(80+j*79,92,80+j*46,96,G,2);l(80+j*79,94,80+j*46,98,S,3);
  const x=80+j*35;
  for(let [r,c]of [[8,I],[7,G],[6,S],[5,'#13355a']])o(x,103,r,r,c);
  for(let k=-2;k<=2;k++)b(x+4*sin(k*.65),103-4*cos(k*.65),1,2,A);
  l(x,103,x+4*sin(j+t),100,'#ff5150');b(x-1,102,3,2,W);
  for(let i=0;i<4;i++){const u=80+j*(58+i*5);b(u,103,3,5,j<0?A:G);b(u,103,3,1,W)}
 }
 b(55,98,51,14,I);b(57,99,47,10,'#322e4b');
 for(let i=0;i<7;i++){
  const x=60+6*i,h=3+R(2*cos(t*4+i));
  b(x,101,4,6,'#141c34');b(x,107-h,4,h,i<4?A:G)
 }
}
