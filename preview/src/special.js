function palaceScene(id,d){
 const {g,c,b,p,o,l,path,ring,star,cut,I,U,D,D2,L,V,A,E,N,X,S,C,B,G,Y,W,R,K,P,F,H,Q,f,t,sw,ripple,pt,trim,lights,sky,moon,skyline,stage,columns,gem,drape,burst,pedestal,sparkles,bits,disc,digit,pin}=d;
 const {floor,abs,round:rd,cos,sin,PI,max,min}=Math;
 const bd=(x,y,w,h,z)=>{cut(x-1,y-1,w+2,h+3,I,2);cut(x,y,w,h+1,C,2);cut(x,y,w,h,Y,2);cut(x+1,y+1,w-2,h-2,z,1)};
 function card(x,y,w,h,face=0){
  const cx=rd(x+w/2),cy=rd(y+h/2),tone=[F,N,R,D2][face%4];
  if(w<5){b(x,y,w,h,Y);return}
  bd(x,y,w,h,tone);if(w<10)return;
  cut(x+2,y+2,w-4,h-4,U,1);b(x+3,y+3,w-6,h-6,tone);
  for(let i of [x+1,x+w-4])for(let j of [y+1,y+h-4])b(i,j,2,2,Y);
  let v=rd(w*.26);
  if(w>13){
   if(face===3){
    for(let j=0;j<4;j++)ring(x+3+j,y+3+j,w-6-2*j,h-6-2*j,j%2?D2:V);
    gem(cx,cy,rd(w*.19),V,H,L)
   }else if(w>=24){
    if(face===0){
     p([[cx-10,cy+8],[cx-7,cy-7],[cx+2,cy-10],[cx+9,cy-4],[cx+4,cy],[cx+7,cy+9]],X);
     path([[cx-8,cy+9],[cx-3,cy+3],[cx-1,cy-5],[cx+4,cy-4],[cx+5,cy]],W,3);
     b(cx+4,cy-4,2,2,I);p([[cx+6,cy-3],[cx+11,cy],[cx+7,cy]],G);
     p([[cx-5,cy+6],[cx-10,cy-5],[cx-5,cy-2],[cx+1,cy+9]],H)
    }else if(face===1){
     gem(cx,cy,7,E,A,F);b(cx-1,cy+9,3,5,G);path([[cx-8,cy+4],[cx,cy+12],[cx+8,cy+4]],Y)
    }else{
     p([[cx,cy-12],[cx+10,cy],[cx,cy+11],[cx-10,cy]],S);path([[cx-7,cy+5],[cx,cy-9],[cx+7,cy+5],[cx-7,cy+5]],Y,2);star(cx+1,cy+2,W,4)
    }
    digit(x+3,y+4,face+4,W);digit(x+w-6,y+h-9,8-face,W);b(x+7,y+h-6,w-14,1,Y)
   }else{p([[cx,cy-v-2],[cx+v,cy],[cx,cy+v+2],[cx-v,cy]],Y);b(cx-1,cy-2,3,5,face%2?N:K)}
  }
  b(x+4,y,w-8,1,W)
 }
 function cup(x,y){
  for(const j of [-1,1]){o(x+j*20,y+14,14,13,I);o(x+j*20,y+14,13,12,G);o(x+j*20,y+14,11,10,C);o(x+j*20,y+14,9,8,U);b(x+j*21-5,y+3,12,2,Y)}
  trim(x-25,y+52,50,12,S);b(x-12,y+56,24,5,G);
  p([[x-16,y+52],[x-6,y+45],[x-6,y+33],[x-21,y+22],[x-24,y],[x+24,y],[x+21,y+22],[x+6,y+33],[x+6,y+45],[x+16,y+52]],I);
  p([[x-14,y+51],[x-5,y+44],[x-5,y+32],[x-20,y+21],[x-22,y+1],[x+22,y+1],[x+20,y+21],[x+5,y+32],[x+5,y+44],[x+14,y+51]],B);
  p([[x-11,y+50],[x-4,y+44],[x-4,y+31],[x-17,y+20],[x-20,y+1],[x+16,y+1],[x+12,y+21],[x+3,y+31],[x+3,y+44],[x+10,y+50]],G);
  path([[x-17,y+6],[x-14,y+19],[x-9,y+24]],Y,4);b(x-17,y+7,2,9,W);b(x-2,y+30,2,16,Y);
  trim(x-24,y-3,49,8,B);b(x-10,y+37,21,4,C);b(x-10,y+37,21,2,Y);gem(x,y+16,7,R,K,S);
  star(x-17,y+9,W,3)
 }
 function wheel(cx,cy,r,a,col=G){
  for(let j=0;j<12;j++){
   const q=a+PI*j/6;
   p([pt(cx,cy,r-2,q-.15),pt(cx,cy,r+4,q-.11),pt(cx,cy,r+4,q+.11),pt(cx,cy,r-2,q+.15)],col)
  }
  o(cx,cy,r,r,C);o(cx,cy,r-1,r-1,col);o(cx,cy,r-3,r-3,S);o(cx,cy,r-5,r-5,U);
  for(let j=0;j<6;j++){
   const q=a+j*PI/3,[x,y]=pt(cx,cy,r-3,q);l(cx-1,cy-1,x-1,y-1,col,3);b(x,y,1,1,W)
  }
  o(cx,cy,6,6,C);o(cx,cy,5,5,Y);o(cx,cy,3,3,U);b(cx,cy-1,1,3,A)
 }
 function book(){
  trim(18,19,124,78,S);b(79,21,3,73,I);
  for(let j=0;j<2;j++){
   const x=23+j*58;cut(x,22,55,70,B);cut(x,20,55,69,'#ebba76');cut(x+1,19,52,67,'#ffdb96');
   for(let q=0;q<13;q++)b(x+5,25+q*4,33+(q*7)%13,1,'#d88d57');
   b(x+1,24,1,58,W)
  }
 }
 if(id==='card'){
  sky(3);columns();stage(90,N);
  for(const h of [0,1]){
   for(let j=0;j<3;j++)card(3+131*h,9+30*j,22,28,j%2===0?h:2)
  }
  trim(32,6,96,100,D);
  for(let j=0;j<3;j++)for(let z=0;z<3;z++){
   let x=38+j*29,y=12+z*31;
   cut(x,y,26,29,I);cut(x+1,y+1,24,27,[X,'#553047'][(z+j)%2]);
   if((j*3+z+f)%11===0)star(x+13,y+15,V);
   let a=j+z*3;
   if([0,2,3,7].includes(a))card(x+3,y+1,20,26,[0,0,2,1,0,0,0,2][a]);
  }
  const flip=cos(t),w=rd(34*abs(flip))+1;
  card(80-floor(w/2),31+ripple,w,46,flip<0?3:1);
  if(w>29){sparkles(63,31,32,44);star(64,37,Y)}lights(39,7,85,7);lights(39,103,85,7)
 }else if(id==='deck'){
  sky(0);drape();stage(84);book();
  b(74,20,4,75,R);p([[74,86],[77,86],[77,98],[75,96],[73,98]],R);
  for(let j=0;j<3;j++){
   const x=31+j*34,y=33+(j===1?-9:0)+rd(3*sin(t+j*2));
   o(x+15,84,16,3,C);card(x,y,31,44,[0,3,2][j])
  }
  for(let j=0;j<5;j++){let x=51+j*14;cut(x,87,12,12,I);cut(x+1,88,10,10,j===floor(f/5)?G:N);digit(x+4,91,j+1,W)}
  sparkles(31,21,93,60)
 }else if(id==='compass'){
  sky(1);skyline(92);stage(79);trim(9,19,127,75,C);cut(12,20,121,69,'#e7af68');
  for(let j=0;j<85;j++){let x=16+47*j%110,y=27+53*j%56;b(x,y,2+j%4,1,j%5===0?B:'#d69252')}
  for(let y of [13,85]){cut(4,y,138,11,S);b(8,y+2,130,6,'#c6804e');b(11,y+3,123,2,Y);for(let x of [8,131])b(x,y+2,3,7,C)}
  for(const [x,y] of [[34,34],[54,71],[81,31],[41,65],[100,30]]){
   p([[x-10,y+4],[x,y-7],[x+10,y+4]],C);p([[x-5,y-1],[x,y-7],[x+5,y-1]],W)
  }
  for(let k=0;k<27;k+=2){let x=23+k*3,y=50+rd(sin(k*.32)*9);b(x,y,4,2,k<=f?R:C);if(k<=f&&k>f-3)star(x,y,W,4)}
  card(14,42,19,26,0);card(78,27,19,26,2);
  const cx=115,cy=67;for(const [r,z]of [[33,I],[31,G],[29,C],[27,Y],[25,N],[23,X]])o(cx,cy,r,r,z);
  for(let j=0;j<16;j++){let a=j*PI/8;l(...pt(cx,cy,21,a),...pt(cx,cy,j%4?24:16,a),j%4?A:Y)}
  let a=-.8+sw*.65;
  for(let z of [a,a+PI])p([pt(cx,cy,20,z),pt(cx,cy,5,z-PI/2),pt(cx,cy,5,z+PI/2)],z===a?K:Q);
  o(cx,cy,3,3,G);star(93,50,W,3)
 }else if(id==='flags'||id==='cup'){
  sky(id==='cup'?0:2);skyline(80);stage(82);burst(27,21,0,21,K);burst(126,24,12,20,A);
  for(let j=0;j<2;j++){
   const x=15+j*118;
   for(let k=0;k<4;k++){b(x+k*4-8,67+(k%2)*6,3,13,N);o(x+k*4-7,65+(k%2)*6,2,3,L)}
  }
  if(id==='flags'){
   for(let j of [-1,1]){
    let x=80+j*22;
    l(80-j*15,94,x,18,I,4);l(81-j*15,94,x+1,18,G,2);o(x+1,17,4,4,B);o(x,16,3,3,Y);
    for(let k=0;k<38;k++){
     const y=22+rd(4*sin(t-k*.17)),xx=x+j*k;
     b(xx,y,1,31,S);b(xx,y+1,1,29,j===1?(k%19>10?R:K):k%19>10?X:F);
     b(xx,y+2,1,1,Y);b(xx,y+27,1,1,G);
     if(k>6&&k<23)b(xx,y+14-abs(14-k)/2,1,2+abs(k-14),W)
    }
   }
   gem(81,67,10);pedestal(80,91,76);pedestal(80,98,94)
  }else{
   for(let x of [24,108])card(x,49,27,39,x===24?0:2);pedestal(80,88,88);pedestal(80,96,110);cup(80,22+ripple);sparkles(50,18,62,69)
  }
  for(let j=0;j<21;j++){
   let x=(j*37+rd(sin(t+j)*6)+5)%160,y=(f*5+j*15)%120-5;b(x,y,j%3+1,3,[A,Y,W,K][j%4])
  }
 }else if(id==='lotto'){
  sky(0);drape(41);stage(84);pedestal(80,93,86,8);pedestal(80,101,102);
  for(let x of [36,118]){trim(x,36,10,58,X);gem(x+4,52,5)}
  for(let [r,col] of [[42,I],[40,C],[39,G],[38,W],[37,B],[35,X],[33,D]])o(81,48,r,r,col);
  for(let i=0;i<13;i++){
   let v=t+i*2.39,[x,y]=pt(81,48,10+18*abs(cos(i*3.6)),v),j=(i*7)%10;
   o(x,y,8,8,I);o(x,y,7,7,[K,E,G,V][j%4]);o(x,y,5,5,W);digit(x-1,y-2,j,S)
  }
  for(let i=0;i<8;i++){
   let q=PI*i/4+t,[x,y]=pt(81,48,38,q);l(81,48,x,y,C,2);l(81,48,x,y,G);b(x-1,y-1,3,3,Y)
  }
  gem(81,48,7,K,Y,R);
  for(let j=0;j<4;j++){
   let x=47+j*18;trim(x,80,17,20,U);digit(x+5,85,(j*7+3+(f<j*4?f:0))%10,Y,2)
  }
  sparkles(34,11,88,65)
 }else if(id==='scratch'){
  sky(2);columns();stage(80);trim(38,5,83,100,R);b(43,11,73,15,S);b(43,13,73,10,K);
  for(let x of [55,80,105]){star(x,17,W,5);star(x,17,Y,3)}
  for(let i=0;i<9;i++){
   let x=47+i%3*23,y=29+floor(i/3)*23,cap=f-[7,10,13,4,16,19,1,21,23][i];
   cut(x,y,21,21,S);cut(x+1,y+1,19,19,W);digit(x+6,y+3,[8,3,7,4,9,2,5,1,6][i],R,3);
   if(cap<2&&![4,6,2].includes(i)){
    let h=min(19,2+max(0,cap)*10);cut(x+1,y+h,19,20-h,N);o(x+10,y+11,7,7,E);o(x+10,y+11,5,5,A);star(x+10,y+11,N,4)
   }
  }
  const i=Math.min(8,floor(f/3)),x=55+i%3*23,y=46+floor(i/3)*23;
  disc(x+9+ripple,y,12);if(f%3!==1)star(x+2,y-6,W,3);
  for(let x of [23,137])for(let n=0;n<4;n++)disc(x,90-6*n,10);sparkles(23,9,119,90)
 }else if(id==='ledger'){
  sky(1);stage(83);book();for(let j=0;j<4;j++){
   const x=32+j*23,h=[19,32,23,40][j]+rd(4*sin(t+j));
   b(x,76-h,13,h,I);b(x+1,77-h,11,h-3,[F,R,N,B][j]);b(x+2,79-h,6,h-6,[H,K,A,Y][j]);
   b(x,76-h,13,2,W)
  }
  path([[25,51],[41,41],[56,48],[83,32],[103,33],[121,17]],X,3);path([[26,51],[41,42],[56,49],[83,33],[103,34],[121,18]],E,2);
  p([[111,18],[124,15],[121,26]],N);
  for(let j=0;j<4;j++)for(let k=0;k<j+1;k++)disc(83+16*j,96-k*7,9);
  disc(132,52+ripple,13,abs(cos(t)));sparkles(27,30,110,71)
 }else if(id==='gear'){
  sky(3);columns();stage(81);for(let i=0;i<9;i++){let x=26+i*13;trim(x,12,10,68,D);b(x+3,20,4,46,I);b(x+3,29+rd(sin(t+i)*9),4,15,E)}
  wheel(59,50,28,t/2,G);wheel(105,33,16,-t/2,H);wheel(111,72,18,t/2,Y);pedestal(80,92,116);sparkles(19,3,113,83)
 }else if(id==='about'){
  sky(0);moon(105,29,15);skyline(99);burst(20,20,0,15,K);burst(137,33,9,19,A);
  for(let k=0;k<3;k++){
   let w=56-k*12,y=81-k*17;
   p([[80-w,y],[80,y+23],[80+w,y]],I);p([[80-w+3,y],[80,y+20],[80+w-3,y]],S);
   o(80,y,w,10,C);o(80,y-3,w-1,9,G);o(80,y-3,w-3,7,X);o(80,y-3,w-5,6,N);lights(80-w+6,y+5,w*2-9,6);
   trim(73,y-22,15,18,X)
  }
  gem(80,20+ripple,12);sparkles(30,4,102,89)
 }else throw Error('unknown venue '+id);
}
