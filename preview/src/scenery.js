// The venues each have their own camera, movement cues and foreground props.
function regionScene(id,d){
 const {g,c,b,p,o,l,path,star,ring,cut,I,U,D,D2,L,V,A,E,N,X,S,C,B,G,Y,W,R,K,P,F,H,Q,f,t,sw,ripple,pt,trim,lights,sky,moon,skyline,stage,columns,gem,drape,burst,pedestal,sparkles,bits,disc,digit,pin}=d;
 const {floor,abs,round:rd,cos,sin,PI,max,min}=Math;
 function lantern(x,y,size=8){
  b(x,0,1,y,I);o(x,y,size+3,size+4,'#fd994b22');o(x,y,size,size+2,I);o(x,y,size-1,size+1,R);o(x,y,size-3,size+1,K);o(x,y,2,size+1,G);
  for(const j of [-1,1]){b(x-4,y+j*(size+1),9,2,S);b(x-3,y+j*(size+1),7,1,Y);b(x-size+2,y+j*3,size*2-3,1,R)}
  b(x,y+size+2,1,6,G);b(x-1,y+size+6,3,4,K)
 }
 function mahTile(x,y,face,w=18,turned=false){
  const hh=26,cx=x+floor(w/2),side=turned?'#7ad2b6':'#f6ebb7';
  cut(x-1,y-1,w+2,hh+3,I,3);cut(x,y,w,hh+1,N);cut(x,y+1,w,hh-1,E);
  cut(x,y,w,hh-3,turned?N:'#b7a882');cut(x,y,w-1,hh-5,side);b(x+2,y,w-4,1,W);b(x,y+2,1,hh-10,W);
  if(turned){ring(x+3,y+3,w-7,15,E);return}
  if(w<11)return;
  b(x+2,y+2,w-5,hh-10,'#fff8d5');
  if(face===0){ring(cx-6,y+6,12,10,R);ring(cx-5,y+7,10,8,K);b(cx-1,y+3,2,16,R);b(cx,y+4,1,12,'#d72e35')}
  if(face===1){for(const [a,u,v]of [[0,6,N],[-3,14,R],[3,14,N]]){o(cx+a,y+u,3,3,v);o(cx+a,y+u,1,1,W)}}
  if(face===2){for(let j=0;j<3;j++)for(let h=0;h<2;h++){b(cx-5+4*j,y+4+h*7,2,6,N);b(cx-6+4*j,y+6+h*7,4,1,E)}}
  if(face===3){ring(cx-5,y+3,10,15,F);ring(cx-4,y+4,8,13,X)}
  if(face===4){o(cx,y+10,6,6,N);o(cx,y+10,5,5,E);o(cx,y+10,4,4,W);o(cx,y+10,3,3,R);b(cx-1,y+9,3,3,K)}
 }
 function balloon(x,y,z=0){
  o(x,y,23,26,I);o(x,y,21,24,R);o(x,y-2,20,22,'#cd4145');o(x,y-3,15,21,G);o(x,y-3,10,21,K);o(x,y-3,4,21,Y);
  b(x-6,y-26,13,3,C);b(x-4,y-27,9,1,Y);
  for(let h of [-1,1]){
   l(x+17*h,y+12,x+7*h,y+31,C,2);l(x+17*h,y+12,x+7*h,y+31,Y);
   path([[x+21*h,y-4],[x+13*h,y+4],[x+8*h,y+4],[x,y-2]],S,3);
   path([[x+21*h,y-4],[x+13*h,y+4],[x+8*h,y+4],[x,y-2]],Y);
   b(x+h*11,y+5,2,5,Y)
  }
  trim(x-8,y+30,18,10,C);b(x-6,y+30,14,1,W);gem(x,y+2,6);b(x-2,y+19,5,5,S);
  if(z){let y1=26+rd(sin(f*.7)*2);b(x-1,y+y1,3,31-y1,G);b(x,y+y1,1,30-y1,W)}
  path([[x-17,y-11],[x-12,y-17],[x-8,y-18]],W,2)
 }
 if(id==='mahjong'){
  sky(2,62);moon(100,22,13);
  for(let j=0;j<9;j++){
   let x=j*22-12,y=29+rd(sin(j*4)*6);p([[x-25,57],[x-8,y+6],[x,y],[x+8,y+5],[x+26,57]],j%2?D2:L)
  }
  for(const [x,y,w] of [[36,23,15],[109,30,12],[124,20,10]]){
   for(let i=0;i<3;i++){let a=y+i*8; b(x-w+5,a+4,2*w-10,9,S);b(x-w+6,a+5,2*w-12,6,Y);
    for(let n=x-w+6;n<x+w-3;n+=4)b(n,a+5,2,6,R);
    p([[x-w-2,a+1],[x-w+5,a+1],[x,a-4],[x+w-5,a+1],[x+w+2,a+1],[x+w-2,a+5],[x-w+2,a+5]],X);l(x-w,a+4,x+w,a+4,G)
   }
  }
  for(const x of [3,136]){
   b(x,0,21,61,R);b(x+1,0,17,61,S);
   for(let i=1;i<19;i+=5)for(let j=0;j<55;j+=10)ring(x+i,j,4,10,B)
  }
  b(0,0,160,4,I);b(0,4,160,2,G);b(0,6,160,1,C);
  lantern(26,17+ripple,10);lantern(134,15-ripple,9);
  // Deep lacquer rail around a green felt table. A red dragon settles into the hand.
  b(0,49,160,63,S);b(0,49,160,3,G);b(0,52,160,2,C);
  p([[13,55],[146,55],[168,107],[-8,107]],I);p([[15,56],[144,56],[165,104],[-5,104]],N);
  p([[18,58],[141,58],[159,103],[0,103]],'#175858');path([[7,97],[20,59],[140,59],[152,97],[8,97]],'#348978');
  for(let j=0;j<12;j++){const x=21+j*10;cut(x,50,10,12,I,1);b(x+1,50,8,8,E);b(x+1,51,7,2,A);b(x+1,58,8,3,W)}
  for(const x of [11,133])for(let i=0;i<4;i++){
   let a=x+(x<50?-3:3)*i,y=60+8*i;cut(a,y,17,10,I);b(a+1,y+1,15,6,E);b(a+1,y+1,13,1,A);b(a+1,y+7,15,2,W)
  }
  for(let k=0;k<5;k++)mahTile(32+19*k,80,[1,2,3,0,4][k],18);
  for(let k=0;k<2;k++)mahTile(52+39*k,46,[4,2][k]);
  let fall=rd(f<6?0:f<11?((f-6)/5)**2*20:f<14?20-Math.sin((f-11)*1.1)*3:f<19?20:20*(1-(f-19)/5));
  o(81,74,13,3,X);mahTile(70,26+fall,0,21);star(75,30+fall,Y);if(f>=11&&f<18)bits(81,70,11,10,.79);
  for(let j=0;j<8;j++){let x=(j*29+f*2)%160,y=(j*7+f)%43;b(x,y,3,1,P);b(x+1,y+1,1,1,W)}
  b(0,106,160,6,S);b(0,106,160,2,Y);b(0,109,160,2,B)
 }else if(id==='keys'){
  sky(0);skyline(84);drape();stage(85);
  for(let j=0;j<9;j++){const x=26+j*12,y=10+rd(abs(j-4)*5);
   b(x,y,10,55,I);b(x+1,y+1,8,54,X);b(x+2,y+2,5,50,F);b(x+3,y+3,1,49,H);b(x+1,y+1,8,2,Y);b(x+2,y+9,5,4,I);b(x+2,y+12,5,1,H)}
  trim(19,51,122,41,D);trim(27,56,106,30,I,G);
  const key=[0,2,4,3,1,5,7,4,2,6,3,1][floor(f/2)];
  for(let j=0;j<8;j++){
   let x=32+j*12,y=62+(key===j?3:0);
   b(x,y,10,20,key===j?E:V);b(x,y,10,17,key===j?A:Q);b(x,y+14,10,1,key===j?Y:H);
  }
  for(const i of [0,1,3,4,5]){b(40+i*12,62,6,12,I);b(41+i*12,63,3,7,D2)}
  b(29,58,102,2,R);gem(80,51,6,F,H,N);lights(26,87,110,6);
  for(let i=0;i<6;i++){
   let n=(i*5+f)%24,x=34+i*17+rd(4*sin(t+i)),y=56-n*2;
   const col=[Y,A,'#ff94c4'][i%3];o(x,y,3,2,I);o(x,y-1,3,2,col);b(x+2,y-10,2,10,col);b(x+4,y-9,4,2,col);b(x+6,y-7,2,2,col)
  }
  for(let i=0;i<12;i++){let h=2+rd(abs(sin(t*3+i*.65))*10);b(33+i*8,106-h,6,h,D);b(33+i*8,106-h,6,2,i%2?A:Y);b(33+i*8,109-h,6,rd(h*.6),i%2?E:V)}
  star(37+key*12,64,W,3);sparkles(17,10,129,47)
 }else if(id==='gate'||id==='clock'){
  sky(id==='gate'?1:0,83);moon(id==='gate'?127:29,25,14);skyline(88);stage(89);burst(23,22,3,18,K);burst(140,35,11,16,A);
  for(let i=0;i<2;i++){
   const x=[13,126][i];b(x,59,22,30,D2);trim(x+1,62,20,23,U);b(x+5,63,11,16,N);
   for(let j=0;j<3;j++){b(x+6+j*4,67,2,9,j%2?G:Y)}
   p([[x-4,62],[x+10,42],[x+25,62]],I);p([[x,60],[x+10,44],[x+21,60]],i?N:R);gem(x+10,45,3);b(x,61,22,1,Y)
  }
  if(id==='clock'){
   trim(52,30,56,69,D);for(let i=0;i<5;i++){b(56+i*10,56,7,37,N);b(57+i*10,60,4,28,E);b(58+i*10,61,1,25,A)}
   pedestal(80,90,65);pedestal(80,96,75);pedestal(80,102,85);
   for(let i=0;i<2;i++)for(let j=0;j<3;j++){let x=i?111:49,u=i?1:-1,y=28+j*11;
    p([[x,y],[x+u*(22-4*j),y-6],[x+u*(16-4*j),y+4],[x,y+12]],C);
    path([[x,y+1],[x+u*(19-4*j),y-4],[x+u*(14-4*j),y+1],[x,y+8]],Y,2)}
   for(const [r,col]of [[35,I],[33,G],[32,C],[30,Y],[28,I],[26,X],[24,N],[23,'#1d425e']])o(80,45,r,r,col);
   for(let i=0;i<24;i++){let a=i*PI/12;l(...pt(80,45,i%2?23:20,a),...pt(80,45,25,a),i%2?B:W,i%2?1:2)}
   gem(80,10,5);l(79,44,69,34,Y,3);l(80,45,91,30,Q,2);l(...pt(80,45,-7,t-1.57),...pt(80,45,19,t-1.57),K);
   o(80,45,4,4,G);o(80,45,2,2,R);sparkles(41,24,76,35)
  }else{
   for(let j=0;j<3;j++){let u=48+j*15,v=61+8*j-ripple;
    o(u,v,9,8,I);o(u,v,8,7,j%2?E:R);b(u-2,v-6,4,13,Y);b(u-7,v+1,14,1,U);b(u-2,v+8,5,4,B)}
   path([[8,80],[46,73],[83,87],[123,73],[159,80]],G);
   for(let j=0;j<16;j++){let x=j*10+4,y=rd(80-sin(j*.6)*6);b(x,y,2,4,(j+floor(f/2))%5===0?W:G)}
   balloon(89+rd(sin(t)*9),37+rd(4*cos(t)),1);
   for(let i=0;i<2;i++){const x=23+i*102;trim(x,89,36,14,X);const k=i===0?0:1;path([[x+5+18*k,96],[x+25-18*k,96]],Y,2);
    p(k?[[x+5,96],[x+12,92],[x+12,100]]:[[x+30,96],[x+23,92],[x+23,100]],Y)}
   sparkles(32,14,106,52)
  }
 }else if(id==='air'){
  sky(1,95);moon(119,19,14);
  for(let j=0;j<8;j++){let x=rd(((j*71+f*8)%192)-16),y=35+11*(j%6);o(x,y,18,4,'#9d90c9');o(x-6,y-3,8,4,'#eab6cd');b(x-14,y-3,23,3,'#fbd6d0')}
  for(let j=0;j<3;j++){
   const x=21+j*56+rd(7*sin(t+j*2)),y=[28,18,41][j]+ripple;
   for(const [r,color] of [[10,I],[9,R],[7,W],[5,K],[2,Y]])o(x,y,r,r,color);
   b(x-4,y-12,8,2,G);l(x-8,y+9,x+8,y+9,S)
  }
  let x=80+rd(19*sin(t)),y=75+ripple,u=77+rd(7*sin(t+2));
  for(let i=0;i<4;i++){let a=(f+6*i)%24/24;let px=x+(u-x)*a,py=y-24-34*a;l(px,py,px-1,py+6,[Y,H,W,A][i],2)}
  const q=12+ripple;
  for(let j of [-1,1]){
   l(u-6,18+j*q,u+6,18+j*q,A);l(u+j*q,12,u+j*q,24,A);
   b(u-1,18+j*9,2,7,A);b(u+j*9-3,18,6,1,A)
  }
  burst(u,18,3,13,W);burst(u,18,15,14,A);skyline(111);
  for(let h of [-1,1]){
   p([[x,y-10],[x+44*h,y+8],[x+48*h,y+17],[x+6*h,y+11]],I);
   p([[x+3*h,y-7],[x+42*h,y+9],[x+46*h,y+15],[x,y+9]],F);
   p([[x+5*h,y-7],[x+40*h,y+9],[x+11*h,y+6]],H);
   path([[x+4*h,y-8],[x+40*h,y+8]],Q,2);
   const k=x+h*22;cut(k-5,y-3,11,23,I);cut(k-4,y-2,9,20,R);b(k-3,y,3,14,K);b(k-4,y+9,9,3,Y);o(k,y+17,4,4,D);
   o(k,y+19,3,3,A);b(k-1,y+18,3,6+rd(4*sin(4*t+h)),Q)
  }
  p([[x,y-31],[x-9,y-12],[x-6,y+18],[x+6,y+18],[x+9,y-12]],I);
  cut(x-6,y-18,13,32,G,5);cut(x-5,y-18,11,20,N,4);cut(x-4,y-17,8,11,E);b(x-3,y-14,2,7,W);
  p([[x,y-5],[x-14,y+18],[x,y+14],[x+14,y+18]],R);b(x-2,y-4,5,17,Y)
 }else if(id==='slice'||id==='wind'){
  sky(id==='slice'?2:1);moon(id==='slice'?39:119,22,19);skyline(79);stage(87);
  for(let j=0;j<4;j++){const ry=20-j*3;o(80,80,73-j*6,ry,[I,C,Y,'#a72f46'][j])}
  for(let i=0;i<9;i++)b(15+i*16,90+rd(Math.sin(i*PI/8)*7),3,3,G);
  if(id==='slice'){
   for(let x of [17,132,45,103]){
    const y=6+x%19;cut(x,y,10,72,X);b(x+1,y+2,8,68,'#5b9949');b(x+2,y+3,2,66,'#b7cc5a');for(let k=y+5;k<76;k+=13)b(x-1,k,12,2,'#b6a849');
    for(let j of [-1,1])p([[x+3,y+16],[x+12*j,y+10],[x+17*j,y],[x+6*j,y+6]],'#629045')
   }
   let cutX=f<12?0:(f-12)*2,cutY=f<12?0:rd((f-12)*(f-19)*.48);
   for(const [x,y,h] of [[72,42,44],[72+cutX,5+cutY,33]]){
    b(x,y,14,h,I);b(x+1,y+1,12,h-1,'#477934');b(x+2,y+1,7,h-1,'#91b544');b(x+3,y,2,h,Y);
    for(let m=7;m<h;m+=13){b(x-1,y+m,16,3,'#46724a');b(x-1,y+m,16,1,Y)}
    o(x+6,y,7,2,Y);o(x+6,y,4,1,C)
   }
   const a=.3+2.1*Math.min(1,Math.max(0,(f-6)/9))**2;
   const point=(r,k=0)=>[123-r*Math.cos(a)-k*Math.sin(a),83-r*Math.sin(a)+k*Math.cos(a)];
   p([point(9,-4),point(68,-5),point(86,0),point(65,4),point(10,3)],I);
   p([point(10,-3),point(67,-3),point(82,0),point(65,2),point(11,2)],H);
   path([point(13,-2),point(64,-3),point(82,0)],W,2);l(...point(9,-9),...point(9,9),G,3);l(...point(-16),...point(9),S,5);
   for(let j=0;j<6;j++)l(...point(-14+j*4,-1),...point(-12+j*4,3),K,2);
   if(f>=11&&f<16){l(11,62,139,20,A,4);l(3,63,145,18,W,2)}bits(78,42,12,18,2);sparkles(29,8,105,66)
  }else{
   for(let j=0;j<5;j++){
    const y=16+j*12,u=(j*79+f*10)%240-40+rd(4*sin(t+j)),r=j%2?7:9;
    b(u-58,y,58,3,X);b(u-47,y,47,2,A);b(u-36,y,36,1,W);
    for(let n=0;n<22;n++){let a=PI/2-n*.25;const R=r*(1-n*.025);l(...pt(u,y-r,R,a),...pt(u,y-r,R,a-.25),n%3?A:Q,2)}
    b(u-56,y+4,17,1,H);b(u-63,y+2,4,1,Q)
   }
   for(let j=0;j<12;j++){let x=(f*7+j*41)%168-4,y=20+(j*29)%55+rd(6*sin(t*2+j));p([[x-5,y-2],[x,y-3],[x+5,y+2],[x,y+1]],j%2?Y:K)}
   o(72,79,19,6,E);o(72,79,16,5,A);o(72,79,14,4,N);
   b(70,58,3,22,I);b(71,59,1,20,G);p([[73,59],[93,55+ripple],[99,63+ripple],[83,69],[73,69]],G);p([[73,60],[92,57+ripple],[96,62+ripple],[83,67],[73,68]],N);
   star(82,63,Q,3);sparkles(10,32,140,60)
  }
 }else if(id==='egg'){
  sky(3,74);moon(38,22,14);
  for(let i=0;i<9;i++){let x=i*21-2,y=33+rd(8*sin(i*3.6));p([[x-30,69],[x-8,y+7],[x+10,y],[x+23,y+24],[x+36,69]],N)}
  b(0,59,160,54,'#568453');
  for(let j=0;j<6;j++){const x=5+29*j;b(x,45,6,28,S);b(x,45,2,27,B);b(x,44,6,2,Y)}
  for(let h of [51,62]){b(0,h,160,4,S);b(0,h,160,2,B);b(0,h,160,1,Y)}
  for(let i=0;i<24;i++){
   let x=(i*47)%160,y=72+(i*23)%39;
   for(let v of [-1,1])l(x,y,x+v*4,y-5,i%2?'#92b951':'#376453',2);
   if(i%4===0)star(x+2,y-6,Y)
  }
  for(let x of [100,136]){b(x,6,9,78,S);b(x+2,10,2,65,G)}
  b(98,11,48,4,B);trim(101,14,38,21,C);gem(120,24,6);
  o(48,87,34,9,S);o(48,84,33,7,B);o(48,84,30,5,C);
  for(let i=0;i<2;i++){let u=39+16*i,v=73-i*6+(f===5&&i?2:0);o(u,v,11,14,S);o(u,v,10,13,G);o(u-1,v-1,9,11,Y);o(u-4,v-7,3,4,W);b(u+2,v-4,4,4,B);b(u-4,v+5,3,2,B);b(u+3,v+2,4,3,C)}
  for(let j=0;j<24;j++){let x=18+j*2.6,y=81+rd(7*sin(j*PI/24));l(x,y,x+8,y-4,[Y,G,C][j%3],2)}
  o(115,92,31,4,'#33503e');g.save();g.translate(157,28);g.scale(-1,1);g.drawImage(raceSprite(f%12,false),0,0,83,70);g.restore();sparkles(18,47,116,49)
 }else throw Error('unknown venue '+id)
}
