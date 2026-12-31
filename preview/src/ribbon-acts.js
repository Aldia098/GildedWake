// Short, independently animated acts at the centre of the panorama.
// These are new wide compositions. No crop of the guide or the detail posters.
function ribbonAct(id,f){
 const d=ribbonTools(160,64),{b,g,c,p,o,cut,l,path,star,ring,gem,lamp,cord,I,U,D,L,M,G,Y,W,S,C,K,P,A,E,N,F,B}=d;
 const {sin,cos,abs,round:R,PI}=Math,t=f*PI/12,v=sin(t),u=cos(t);
 function stand(x,y,w,col=D){
  cut(x-1,y-1,w+2,8,I,1);b(x,y,w,6,col);b(x,y,w,1,Y);b(x,y+1,w,1,C);b(x,y+5,w,1,S);
  for(let i=3;i<w-2;i+=5)b(x+i,y+3,2,1,(i+f)%5?G:W)
 }
 function coin(x,y,w=4){
  w=Math.max(1,R(w));o(x,y,w+1,7,I);o(x,y,w,6,C);o(x,y-1,w,5,G);o(x,y-1,w-1,4,Y);b(x-1,y-3,2,5,C);b(x,y-3,1,3,G);b(x-1,y-5,2,1,W)
 }
 function debris(x,y,n,col=Y){
  if(n<0||n>10)return;
  for(let i=0;i<13;i++){
   const m=i*.96,dist=n*(i%3+3)/2;
   b(x+cos(m)*dist,y-abs(sin(m))*dist*1.8+.12*n*n,1+i%3,i%2+1,i%3?col:W)
  }
  if(n<3)star(x,y,W,7-2*n)
 }
 function bubble(x,y,r,col=K){
  o(x,y,r+1,r+1,I);o(x,y,r,r,S);o(x-1,y-1,r-1,r-1,col);o(x-r*.37,y-r*.47,r*.35,r*.23,W);
  b(x+2,y+r*.6,2,1,Y)
 }
 function card(x,y,w,col,i){
  w=Math.max(2,R(w));
  cut(x-w-1,y-1,2*w+3,32,I,3);cut(x-w,y,2*w+1,29,Y,2);cut(x-w+1,y+1,2*w-1,27,C,2);
  if(w<4)return;
  cut(x-w+2,y+2,2*w-3,25,col,2);b(x-w+3,y+3,2*w-5,1,W);
  if(w>6){gem(x,y+14,5,i%2?A:G);for(let j=0;j<3;j++)b(x-5+j*4,y+24,2,1,Y)}
 }
 function trophy(x,y){
  for(const h of [-1,1]){path([[x+h*9,y+4],[x+h*17,y+4],[x+h*17,y+11],[x+h*12,y+16],[x+h*8,y+16]],C,3);path([[x+h*9,y+4],[x+h*17,y+4],[x+h*17,y+11],[x+h*12,y+16],[x+h*8,y+16]],Y)}
  b(x-3,y+20,7,11,C);b(x-1,y+20,3,11,Y);cut(x-11,y+29,23,5,G,1);b(x-9,y+30,19,2,Y);
  p([[x-13,y],[x+13,y],[x+10,y+17],[x+5,y+22],[x,y+23],[x-6,y+21],[x-11,y+15]],C);
  p([[x-11,y],[x+10,y],[x+6,y+18],[x,y+22],[x-7,y+18]],G);b(x-7,y+3,3,14,Y);
  b(x-14,y,29,3,G);b(x-14,y,29,1,W);gem(x+1,y+10,4,K);star(x-8,y+4,W,2+R(v))
 }
 function drum(x,y,r){
  for(const [i,z] of [[r+1,I],[r,G],[r-2,S],[r-3,U]])o(x,y,i,i,z)
 }
 function note(x,y,q){
  o(x,y,3,2,I);o(x,y-1,2,1,q);b(x+2,y-9,2,8,q);b(x+4,y-9,3,3,q)
 }
 if(id==='home'||id==='gate'){
  // A night train crosses the elevated station with its lamps reflected underneath.
  const a=id==='home'?80:48;
  b(0,49,160,12,U);b(0,49,160,1,Y);b(0,53,160,2,C);
  for(let j=0;j<19;j++)b(j*9,57,3,1,(j+Math.floor(f/2))%4?Y:W);
  for(let i=0;i<3;i++){
   const y=43-i*11,w=33-i*8,x=a;
   cut(x-w+6,y-5,w*2-11,13,I);p([[x-w,y],[x-w+10,y-8],[x,y-12],[x+w-9,y-8],[x+w,y]],N);
   path([[x-w+2,y-1],[x-w+12,y-7],[x,y-11],[x+w-11,y-7],[x+w-2,y-1]],A);
   b(x-w,y,2*w,4,C);b(x-w,y,2*w,1,Y);
   for(let j=-w+4;j<w-2;j+=5)b(x+j,y+2,2,2,(j+f)%5?G:W)
  }
  gem(a,10,6);star(a-2,7,W,3+R(v));cord(0,27,a-32,39,9);cord(a+32,39,159,27,9);
  if(id==='gate'){
   let x=113+R(v*6),y=19+R(u*5);o(x,y,14,16,I);o(x,y,13,15,K);o(x,y,9,15,G);o(x,y,6,15,C);gem(x,y,6,A);
   l(x-8,y+12,x-4,y+21,Y);l(x+8,y+12,x+4,y+21,Y);cut(x-6,y+20,13,6,S);b(x-6,y+20,13,2,Y);b(x-4,y+23,9,1,G)
  }
  const x=f*10-65;
  for(let j=0;j<3;j++){cut(x+j*21,42,21,9,I,2);cut(x+j*21+1,43,19,7,j===2?K:E,1);for(let m=0;m<3;m++)b(x+j*21+3+5*m,44,4,3,W);b(x+j*21+1,48,19,1,Y)}
 }else if(id==='egg'||id==='train'){
  const train=id==='train';
  o(75,55,64,3,'#1c3035');
  // A resting and a training pose use the same authored bird as the race.
  g.save();if(!train){g.translate(157,0);g.scale(-1,1)}
  g.drawImage(raceSprite(f%12,train),16,3);g.restore();
  if(train){
   for(let j=0;j<3;j++){let x=101+18*j,y=31+(j%2?7:1)+R(3*sin(t+j));coin(x,y,4*abs(cos(t+j)));star(x-1,y-6,Y,2+(j===f%3?1:0))}
   for(let j=0;j<9;j++)b(42-(f*3+j*5)%42,51+j%6,3,1,Y)
  }else{
   for(let j=0;j<7;j++)o(25+j*6,52+(j%2),7,3,j%2?G:C);
   for(let j=0;j<3;j++){
    const x=32+j*13,y=(j===1?35:42)+R(Math.sin(t+j)*2);
    o(x,y,8,11,S);o(x,y-1,7,10,W);o(x+4,y+3,2,4,'#e89559');o(x-4,y-5,2,2,G);b(x-4,y+2,2,2,P)
   }
   for(let j=0;j<8;j++)l(20+j*6,50+j%2,26+j*6,55,Y);
   star(58,23+R(2*v),W,3);star(26,19+R(2*u),Y,2)
  }
 }else if(id==='axe'||id==='pick'){
  const mine=id==='pick',x=mine?59:54;
  stand(18,51,120);
  if(mine){
   const a=[[30,49],[40,38],[35,27],[58,4],[81,27],[76,38],[86,49]];path(a,I,5);path(a,C,3);path(a,Y);gem(59,30,10,G);
   for(let x of [19,30,86,97]){p([[x-6,49],[x-4,37],[x+1,31],[x+7,42],[x+6,49]],F);p([[x-5,49],[x-4,37],[x+1,31],[x,49]],A);l(x,34,x+5,42,W)}
  }else{
   b(41,9,22,42,I);b(44,10,16,41,C);b(47,17,5,34,G);b(58,21,3,30,S);
   for(let k=0;k<5;k++)l(34+8*k,50,50,37,C,2);
   for(const [x,y] of [[32,13],[48,8],[70,13],[51,15]]){o(x,y,17,9,'#122c32');o(x,y-3,15,8,'#29714f');o(x-3,y-5,11,6,'#66b04e');b(x-7,y-10,8,2,'#bfd967')}
   b(57,32,7,3,I)
  }
  const a=-1.23-.82*(1+cos(t)),ax=108,ay=45,X=R(ax+41*cos(a)),Z=R(ay+41*sin(a));
  l(ax+1,ay+1,X,Z,I,6);l(ax,ay,X,Z,C,4);l(ax,ay,X,Z,Y,2);
  if(mine){let h=13*cos(a+PI/2),k=13*sin(a+PI/2);path([[X+h,Z+k+3],[X+1,Z-2],[X-h,Z-k+3]],I,5);path([[X+h,Z+k+3],[X+1,Z-2],[X-h,Z-k+3]],B,3);b(X,Z,4,4,G)}
  else {p([[X-2,Z-4],[X+12,Z+2],[X+6,Z+14],[X-8,Z+7],[X-9,Z-2]],I);p([[X-1,Z-3],[X+10,Z+2],[X+5,Z+11],[X-6,Z+6],[X-6,Z-2]],F);path([[X-7,Z-2],[X-7,Z+6],[X+4,Z+12]],B,3);l(X-8,Z-2,X-8,Z+5,W)}
  debris(x+11,32,f,mine?A:G)
 }else if(id==='punch'||id==='hammer'){
  const hammer=id==='hammer';stand(15,51,130);
  if(hammer){
   for(let x of [24,64]){b(x,15,5,34,S);b(x,16,2,34,G);gem(x+2,14,5,A)}
   b(35,9,22,42,C);b(37,10,18,41,I);gem(46,9,6,B);
   for(let j=0;j<10;j++)b(39,47-3*j,14,2,j<10*(1+cos(t-.85))*.5?[E,A,Y,G,K][j>>1]:D);
   cut(69,44,36,7,S);cut(74,41,25,6,K);b(76,41,21,2,P);
   const a=PI+1.04*(1-u),x=R(127+40*cos(a)),y=R(30+18*sin(a));
   l(128,30,x,y,I,6);l(128,30,x,y,C,4);l(128,30,x,y,G,2);
   cut(x-12,y-10,24,22,I);cut(x-10,y-9,20,20,C);cut(x-8,y-8,16,17,G);cut(x-6,y-7,12,16,S);gem(x,y,4,K);debris(87,42,f,P)
  }else{
   for(let x of [20,89]){b(x,6,8,45,I);b(x+2,7,4,44,C);b(x+2,7,1,44,Y)}
   stand(15,3,87);b(57,9,3,9,Y);let x=57-13*Math.max(0,cos(t-.7)),y=29;
   l(58,13,x,y,S,3);bubble(x,y,13);b(x-10,y+5,20,2,Y);b(x-2,y+12,4,7,G);
   const hand=111-R(39*u);cut(hand+16,25,58,13,I);b(hand+19,27,58,9,F);b(hand+19,29,58,3,B);
   cut(hand-12,16,29,27,I,6);cut(hand-10,18,24,22,K,5);cut(hand+7,30,10,11,C);b(hand-5,19,13,3,P);
   b(hand+12,20,7,21,G);b(hand+13,20,2,20,Y);debris(60,28,f)
  }
 }else if(id==='toss'){
  stand(4,51,151);path([[139,50],[139,14],[120,14]],I,6);path([[139,50],[139,14],[120,14]],F,3);
  cut(112,2,16,28,I);b(114,4,11,23,B);b(116,6,7,19,W);b(116,7,4,17,K);
  for(let j=0;j<5;j++){l(92+j*5,23,98+j*3,37,W);l(93+j*5,23,99+Math.max(0,j-2)*4,37,B)}
  const q=(f+4)%24/24,x=16+Math.min(1,q/.72)*87,y=q<.72?46-31*q-26*sin(PI*q/.72):24+23*sin((q-.72)*9);
  o(x,y,9,9,I);o(x,y,8,8,'#e76d34');o(x-2,y-2,5,5,G);l(x-7,y-4*v,x+7,y+4*v,S);l(x+4*v,y-7,x-4*v,y+7,S);b(x-4,y-5,5,1,W);
  b(89,21,28,3,I);b(89,21,28,2,K);b(90,21,25,1,Y);debris(101,24,f-14);
  for(let j=0;j<4;j++)b(x-12-j*3,y+2*j,2,1,Y)
 }else if(id==='claw'){
  stand(18,51,124);stand(14,2,132);for(const x of [23,132]){b(x,8,5,43,U);b(x,8,2,43,G)}
  for(let i=0;i<11;i++)bubble(34+i*9,44-i%2*3,6,[A,F,K,G][i%4]);
  const x=80+R(sin(t)*33),y=16+R(7*(1+u)),k=4+R(3*(1+u));
  b(x-1,7,3,y-7,D);b(x,7,1,y-7,W);cut(x-8,6,16,6,N);b(x-5,6,11,2,A);
  if(f>2&&f<15)bubble(x,y+11,6,K);
  for(let j of [-1,1]){const a=[[x,y],[x+10*j,y+4],[x+k*j,y+15]];path(a,I,4);path(a,B,2);path(a,W)}
  gem(x,y,4);star(49,28,Y,2+R(v))
 }else if(id==='slice'){
  o(80,49,74,12,I);o(80,47,73,11,G);o(80,46,67,10,'#ad3550');o(80,45,58,7,S);
  for(let j=0;j<7;j++){
   let x=15+j*21,y=15+(j*7)%12,k=(f+24-j*2)%24,d=k<10?k:0;
   const cane=(n,h)=>{b(n-4,h,9,20,I);b(n-3,h,7,20,'#43873c');b(n-1,h,2,19,'#92cf49');b(n-4,h+1,9,2,Y);b(n-3,h+4,2,1,A)};
   cane(x,26);g.save();g.translate(x,25);g.rotate(.13*d);g.translate(0,-d*.65);cane(0,-18);g.restore();
   if(k<6)debris(x,27,k,A)
  }
  const x=10+f*7;
  p([[x-51,4],[x,19],[x+9,25],[x-34,15]],B);l(x-30,14,x+9,25,W,2);l(x-40,5,x-23,11,G,3);star(x,22,W,4)
 }else if(id==='wind'){
  o(80,46,74,13,I);o(80,44,73,13,G);o(80,43,69,12,'#ac3754');o(80,44,59,9,S);
  for(let j=0;j<7;j++)o(21+j*20,42+6*sin(j),4,1,Y);
  const x=56+R(v*27);
  b(x-1,28,2,18,I);p([[x,29],[x+12,32],[x+9,37],[x,36]],Y);o(x,46,9,2,A);
  for(let j=0;j<4;j++){
   let q=(j*43+f*8)%192-24,z=8+j*7;
   b(q-54,z,45,1,W);b(q-38,z+2,31,2,A);o(q,z-3,7,6,W);o(q-1,z-4,5,4,E);o(q+1,z-4,3,2,W);b(q-7,z-9,5,6,B)
  }
 }else if(id==='air'){
  let x=79+R(37*v);
  for(let i=0;i<3;i++){
   let h=32+48*i,y=13+4*sin(t+i);
   if(i===1&&f>=9&&f<16){debris(h,y,f-9);continue}
   o(h,y,10,10,I);o(h,y,9,9,K);o(h,y,6,6,W);o(h,y,3,3,K);star(h,y,W,2)
  }
  for(let j of [-1,1]){
   let h=x+j*13;p([[x,35],[x+22*j,44],[x+28*j,51],[x,48]],I);
   p([[x,36],[x+23*j,46],[x+24*j,48],[x,45]],B);l(x,38,h+8*j,46,W);
   cut(h-4,35,9,16,I);b(h-2,37,5,11,K);b(h-2,47,4,2,W);b(h-1,50,3,7+R(3*cos(f*PI/3)),A);
   if(f%6<5){let y=34-f%6*6;b(h-1,y,3,7,E);b(h,y,1,6,W)}
  }
  p([[x-7,52],[x-5,34],[x,24],[x+5,34],[x+7,52]],I);p([[x-5,50],[x-4,34],[x,27],[x+4,34],[x+5,50]],K);
  cut(x-2,32,5,10,Y);b(x-1,33,3,7,A);b(x-3,45,7,5,G)
 }else if(['card','deck','compass','flags','cup'].includes(id)){
  if(id==='flags'){
   for(let i of [-1,1]){
    const x=79+i*21;b(x,9,2,41,G);gem(x,8,3,Y);
    for(let k=0;k<36;k++){let y=11+R(3*sin(t+k*.22));b(x+k*i,y,1,21,S);b(x+k*i,y,1,18,i===1?K:F);b(x+k*i,y,1,2,Y);b(x+k*i,y+18,1,1,G)}
    gem(x+i*17,19,5)
   }
   stand(20,50,120);trophy(80,15)
  }else if(id==='cup'){
   trophy(80,11+R(3*v));stand(25,50,110);card(39,18,10,F,2);card(121,18,10,K,1);debris(80,38,f)
  }else if(id==='compass'){
   cut(27,10,105,42,S);cut(30,12,99,38,Y);
   for(let i=0;i<4;i++)o(49+20*i,27+6*cos(i*3),15,9,'#da9b50');
   for(let j=0;j<19;j++)b(38+4*j,30+R(8*sin(j*.46)),2,2,j===Math.floor(f*.8)?W:S);
   drum(107,34,19);p([[107+16*u,34+16*v],[107-4*v,34+4*u],[107-16*u,34-16*v],[107+4*v,34-4*u]],K);star(107,34,Y,2);card(39,14,9,F,1)
  }else{
   for(const j of [0,1,3,4,2]){
    const n=(f+24-j*4)%24;
    const x=24+28*j,y=18-(n<12?R(Math.sin(n*PI/12)*9):0),w=n>11?11:11*abs(cos(n*PI/12));
    card(x,y,w,[F,K,E,K,F][(j+(n>=6?1:0))%5],j);
    if(n===6)star(x,y+8,W,4)
   }
   stand(8,51,144)
  }
 }else if(id==='keys'){
  b(10,22,140,30,I);b(10,22,140,2,G);
  for(let j=0;j<14;j++){
   const x=12+10*j,n=(f-j*4+48)%24,y=n<4?3:0;
   b(x,26+y,8,22-y,y?A:W);b(x,44+y,8,4-y,y?E:B);
   if(j%7!==2&&j%7!==6)b(x+6,25,5,13,I);
   if(j%2===0)note(x+4,8+R(8*(1+sin(t+j))),[A,K,Y][j%3])
  }
  stand(8,50,144)
 }else if(id==='mahjong'){
  for(let j=0;j<8;j++){
   const n=(f+24-j*3)%24,x=j*18+9,y=24-(n<8?R(sin(n*PI/8)*13):0);
   cut(x-1,y-1,19,30,I);cut(x,y,17,27,N);cut(x,y,17,25,A);cut(x,y,17,22,W);b(x+3,y+1,11,1,Y);
   if(j%3===0){ring(x+3,y+6,11,9,K);ring(x+4,y+7,9,7,K);b(x+8,y+3,2,16,K)}
   if(j%3===1){for(let k=0;k<3;k++){let xx=x+4+k*4; b(xx,y+6,2,12,E);b(xx,y+10,2,2,N)}}
   if(j%3===2){for(let k=0;k<3;k++){o(x+4+4*k,y+6+5*k,3,3,k===1?K:F);o(x+4+4*k,y+6+5*k,1,1,W)}}
  }
  for(let x of [9,144])lamp(x,10);
 }else if(id==='scratch'||id==='lotto'){
  for(let j=0;j<9;j++){let x=11+j*17,y=25+R(10*sin(t+j*2));coin(x,y,4*cos(t+j)**2)}
  if(id==='scratch'){
   cut(50,4,60,53,I);cut(51,5,58,51,Y);cut(53,7,54,47,S);
   for(let j=0;j<9;j++){
    let x=55+j%3*17,y=9+Math.floor(j/3)*15,h=f>=j*2;
    cut(x,y,16,14,h?W:N);if(h)gem(x+8,y+7,4,j%2?E:G);else{o(x+8,y+6,5,5,A);o(x+8,y+7,4,4,E)}
   }
   const k=Math.min(8,Math.floor(f/2));coin(69+k%3*17,16+Math.floor(k/3)*15,7);star(66+k%3*17,14+Math.floor(k/3)*15,W,3)
  }else{
   drum(80,29,25);for(let j=0;j<10;j++){let a=t+j*.2*PI;let x=80+R(18*sin(a)),y=29+R(18*cos(a));o(x,y,5,5,j%2?A:Y);b(x-1,y-2,2,4,j%2?N:C)}
   gem(80,29,8,K);stand(54,51,52);star(63,11,W,3);star(95,17+R(2*v),Y)
  }
 }else throw Error('Unknown activity '+id);
 return c
}
