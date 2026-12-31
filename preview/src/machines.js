// Freestanding pixel silhouettes of the six amusement machines at menu scale.
function cabinet(id) {
 const key='cab-'+id;if(assetCache[key])return assetCache[key];
 const {box:b,poly:p,oval:o,spark,c}=pixel(52,52);
 const I='#091624',D='#2d1d2a',L='#573142',S='#884638',U='#bb7148',T='#f09343',G='#ffc259',Y='#ffe496',W='#fff9d1',P='#f17273',R='#c63d46',A='#96f8ff',B='#3294bd',N='#21507c',V='#7354bd',H='#70c5fc',E='#a7de44';
 const ln=(x,y,X,Y,col,w=1)=>{let l=Math.max(Math.abs(x-X),Math.abs(y-Y),1);for(let i=0;i<=l;i++)b(x+(X-x)*i/l,y+(Y-y)*i/l,w,w,col)};
 const gem=(x,y,r,base=B,light=A)=>{p([[x,y-r-2],[x+r,y-1],[x+r-1,y+r],[x,y+r+2],[x-r+1,y+r],[x-r,y-1]],I);p([[x,y-r],[x+r-1,y],[x,y+r+1],[x-r+1,y]],base);p([[x,y-r],[x,y+r-1],[x-r+1,y]],light);b(x,y-r+2,1,2,W)};
 const foot=(x,y,w)=>{b(x-1,y+1,w+2,5,I);b(x,y,w,5,D);b(x,y,w,2,U);b(x+2,y,w-4,1,Y);for(let i=x+3;i<x+w-1;i+=4)b(i,y+3,2,1,G)};
 const rim=(x,y,w,h)=>{b(x,y,w,h,D);b(x+1,y+1,w-2,h-2,G);b(x+2,y+2,w-4,h-4,S)};
 const ball=(x,y)=>{
  o(x,y,9,9,I);o(x,y,8,8,'#b84621');o(x,y-1,7,7,'#ff8024');o(x-2,y-3,4,3,'#ffa336');
  b(x,y-8,1,17,D);b(x-8,y,17,1,D);
  for(let j=-6;j<=6;j++){let d=6-Math.round(j*j/12);b(x-d,y+j,1,1,D);b(x+d,y+j,1,1,D)}
  b(x-3,y-5,2,2,Y)
 };
 const mallet=(x,y)=>{
  b(x-4,y+3,9,24,I);b(x-2,y+5,5,21,T);b(x-2,y+5,2,19,G);for(let j=0;j<3;j++)b(x-2,y+14+j*3,5,2,S);
  b(x-12,y-2,25,15,I);rim(x-10,y,21,11);b(x-6,y+1,13,9,N);b(x-5,y+2,11,2,B);
  for(let i of [-10,7]){b(x+i-1,y-1,6,13,D);b(x+i,y,4,11,T);b(x+i,y,4,2,Y);b(x+i,y+2,2,6,G)}
  gem(x,y+5,4);spark(x+8,y+1,W)
 };
 const crown=(x,y)=>{for(let i=-2;i<=2;i++){let k=x+6*i,j=y+Math.abs(i)*2;b(k-3,j,7,4,S);b(k-2,j,6,2,G);b(k-1,j,3,1,Y)}};
 if(id==='pick'){
  // Stepped bronze ore face, radial lamps and the central diamond from the supplied reference.
  for(let d of [-1,1]){
   for(let j=0;j<4;j++){
    let x=25+d*[9,17,21,20][j],y=[6,11,19,28][j];ln(25,23,x,y,S,4);ln(26,23,x+1,y,G,2);ln(26,23,x+1,y+1,W);
   }
   for(let j=0;j<4;j++){let x=25+d*(j*5+3),y=2+Math.floor(j*j*.8);b(x-3,y,7,5,'#4d662c');b(x-2,y,5,3,E);b(x-1,y,3,1,'#f3ffae')}
  }
  const slab=[[26,6],[36,18],[33,21],[36,25],[34,29],[39,35],[34,46],[17,46],[13,35],[18,29],[16,25],[19,21],[16,18]];
  p(slab,D);for(let i=0;i<slab.length;i++){const [x,y]=slab[i],[X,Y]=slab[(i+1)%slab.length];ln(x,y,X,Y,S,3);ln(x,y,X,Y,G,1)}
  p([[26,10],[32,17],[29,20],[31,23],[25,25],[21,19]],'#4c3530');
  for(let d of [-1,1]){ln(26,14,26+d*5,21,T,2);ln(26+d*5,21,26,28,T,2);ln(26,15,26+d*4,21,Y);ln(26+d*4,21,26,27,Y);ln(26,40,26+d*5,34,G,2)}
  b(25,20,3,3,Y);b(25,27,3,12,T);b(26,27,1,12,W);spark(26,31,W);
  for(let d of [-1,1]){gem(26+d*17,38,6,N,H);gem(26+d*12,42,4,B,A);gem(26+d*20,44,3,V,H)}
  foot(7,45,39);gem(12,14,4,V,H);spark(44,34,W)
 }else if(id==='toss'){
  // The basket and the long red lane stay readable beside the orange ball.
  b(10,8,31,29,I);rim(11,6,29,21);b(13,8,25,16,N);rim(18,13,15,10);b(20,15,11,6,N);
  for(let x of [12,37]){b(x,18,3,18,U);b(x,22,1,13,Y)}
  crown(25,3);o(25,5,4,4,D);o(25,5,3,3,G);spark(25,5,W);
  p([[14,28],[37,28],[46,46],[5,46]],I);p([[15,27],[36,27],[44,45],[7,45]],G);p([[17,28],[34,28],[41,45],[10,45]],R);
  ln(25,29,25,43,Y);o(25,36,8,4,G);o(25,36,7,3,R);foot(6,44,39);
  for(let j=0;j<5;j++){ln(16+4*j,19,23+3*j,28,W);ln(20+4*j,19,16+3*j,28,H)}
  o(26,19,12,4,I);o(26,19,11,3,T);o(26,19,9,2,D);b(17,21,17,1,Y);b(19,28,14,1,Y);
  ball(33,36);spark(12,5,W)
 }else if(id==='hammer'){
  p([[23,1],[29,10],[29,24],[34,29],[37,43],[10,43],[13,29],[17,24],[17,10]],I);
  b(18,12,11,25,U);b(20,12,7,23,N);b(22,13,3,19,H);b(23,12,1,18,W);
  for(let j=0;j<4;j++){let w=7+j; b(23-w,13+6*j,2*w+1,3,D);b(24-w,13+6*j,2*w-1,1,G);b(23-w,13+6*j,2,2,Y)}
  gem(23,7,6,'#4774e0',A);
  for(let x of [11,35]){b(x-2,25,5,18,S);b(x-1,24,2,18,T);gem(x,24,4,B,H)}
  rim(9,37,30,9);b(12,39,24,4,N);b(15,39,17,2,A);foot(5,45,38);mallet(38,22);spark(16,7,W)
 }else if(id==='punch'){
  for(const x of [9,39]){b(x-2,14,7,32,I);b(x,16,3,28,S);b(x,18,1,21,G);rim(x-1,35,5,8)}
  b(12,11,28,8,S);b(10,14,32,4,G);crown(25,4);b(21,15,9,6,I);b(24,15,3,5,G);
  for(let d of [-1,1]){const x=26+d*15;ln(x,12,26+d*19,6,T,3);ln(x,12,26+d*19,5,G);o(26+d*9,11,4,3,D);b(26+d*9-2,10,4,2,Y)}
  o(26,27,10,11,I);o(26,27,8,10,'#8e263b');o(25,26,7,8,R);o(22,23,3,3,P);b(19,30,13,2,Y);
  b(25,34,3,8,D);b(26,36,2,6,T);rim(12,40,27,6);foot(5,45,42);
  for(let d of [-1,1]){let x=26+d*13;ln(x,43,x+d*3,49,G,2)}
  spark(38,8,W)
 }else if(id==='claw'){
  blockGlass();
  function blockGlass(){rim(5,11,42,34);b(8,14,36,26,N);b(10,15,32,21,B);b(14,19,24,17,N);ln(9,22,15,16,A,2);ln(38,22,42,18,H)}
  b(24,13,4,9,I);b(25,13,1,10,W);for(let d of [-1,1]){ln(26,20,26+d*8,25,D,3);ln(26+d*8,25,26+d*6,30,D,3);ln(26,21,26+d*8,25,W,2);ln(26+d*8,25,26+d*6,30,H,2)}
  rim(20,16,13,6);b(22,18,9,2,Y);
  for(const [x,y,col] of [[12,35,R],[19,36,G],[26,31,P],[32,36,A],[39,34,V]]){o(x,y,5,5,I);o(x,y,4,4,col);b(x-2,y-2,2,1,W)}
  crown(26,6);o(26,6,5,5,I);o(26,6,4,4,P);b(24,4,3,2,W);
  b(6,40,40,4,R);foot(5,44,42);b(20,43,12,5,D);b(24,44,6,1,G)
 }else{
  for(let x of [17,25,34]){ln(26,34,x,11,D,6);ln(26,34,x,11,U,3)}
  for(const [x,y,r] of [[15,19,10],[36,19,11],[22,13,11],[31,11,9],[26,17,10]]){
   o(x,y,r,r,I);o(x,y-1,r-1,r-1,'#267355');o(x,y-3,r-2,r-3,'#62af4d');o(x-2,y-4,r-5,r-6,E)
  }
  rim(12,30,28,15);b(15,31,7,13,U);b(29,31,4,12,U);
  o(26,30,14,5,D);o(26,30,13,4,G);o(26,30,8,3,S);o(26,30,6,2,Y);
  ln(13,38,34,13,D,5);ln(14,38,34,13,T,3);ln(14,38,34,14,Y);
  p([[22,11],[29,8],[44,21],[39,29],[28,25],[31,21],[22,16]],I);p([[24,12],[29,10],[42,21],[38,27],[31,24],[34,21],[24,15]],B);p([[38,17],[42,21],[38,27],[32,25]],W);
  foot(7,44,38);spark(8,17,W)
 }
 return assetCache[key]=c.toDataURL()
}
