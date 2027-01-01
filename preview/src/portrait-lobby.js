// Civic rooms seen from the concourse: departure clock, cashier, brass
// workshop and the night line. These have no game state or result data.
function lobbyPortrait(d){
 const {id,b,l,o,p,cut,sky,city,glow,sparks,marquee,gem,glint,t,f,g,I,G,Y,W,C,S,K,A}=d;
 if(id==='gear')return workshopPortrait(d);
 if(id==='ledger')return journalPortrait(d);
 const {PI,sin,cos,round:R}=Math;
 const clock=id==='clock';
 sky(72,clock?1:3,clock?32:127,22,13);city(85,clock?381:63,true);
 if(clock){
  for(let dir of [-1,1])casinoSpire(d,80+dir*60,51,20,dir<0?A:K,80);
  d.carpet(79,'#321e3b','#65334a');
  for(let x of [49,111])brassPier(d,x,27,66,5);
  cut(44,70,73,25,I,3);b(46,74,69,16,'#144b56');
  for(let i=0;i<9;i++){const x=50+i*7;b(x,78,4,14,'#143048');b(x+1,78,2,13,'#25888c')}
  for(const dir of [-1,1]){
   const x=80+dir*34;
   for(let j=0;j<4;j++){
    const u=x+dir*(26-4*j),v=20+j*10;
    p([[x,28+j*6],[u,v],[u-dir*4,v+11],[x-dir*15,52+j*5]],I);
    p([[x,31+j*6],[u-dir*2,v+3],[u-dir*5,v+9],[x-dir*15,51+j*5]],G);
    l(x,31+6*j,u-dir*3,v+4,Y,2)
   }
  }
  for(let [r,c] of [[34,I],[33,C],[32,Y],[31,S],[30,G],[29,I],[28,'#13233e'],[20,'#163d56'],[19,'#132d40']])o(80,44,r,r,c);
  const point=(a,r)=>[80+sin(a)*r,44-cos(a)*r];
  for(let i=0;i<60;i++){
   const a=PI*i/30;
   l(...point(a,27),...point(a,i%5===0?23:26),i%5===0?Y:'#467084',i%15===0?2:1)
  }
  for(const [a,len,ink]of [[t/12-1.14,15,Y],[t,22,W]]){
   l(80,44,...point(a,len),I,3);l(80,44,...point(a,len),ink,2);
   gem(...point(a,len-2),2,ink)
  }
  o(80,44,4,4,G);o(80,44,2,2,K);
  gem(80,10,7,A);glint(80,6,9);glint(58,23,12);
  marquee(88,'#512642',92,34);marquee(96,'#593337',118,21);
  d.lantern(14,24,0,true);d.lantern(146,25,0);
 }else{
  festivalWheel(d,36,57,23,true);casinoSpire(d,140,49,25,A,87);
  sparks(44,20,14,17,A);sparks(108,17,4,13,K);sparks(15,28,7,12,G);
  const y=30+R(2*sin(t));
  glow(80,y,27);g.drawImage(wakeArt(),56,y-24);glint(91,y-10,10,Y);
  // The same moving express passes beneath the floating seal.
  b(0,85,160,27,'#212041');
  for(let i=0;i<19;i++)b((i*23+R(3*cos(t+i)))%161,88+i*19%22,i%7+3,1,i%4?'#3d5a83':G);
  panoramaFrame('home',f,true,atelier,'front',{tools:d,dx:0,top:40});
  marquee(104)
 }
}
function workshopPortrait(d){
 const {b,l,o,p,cut,gem,glint,marquee,t,I,C,Y,W,A}=d;
 const {PI,cos,sin,round:R}=Math;
 b(0,0,160,112,'#12152f');
 for(let j=0;j<7;j++){
  const x=j*27-6;
  b(x,0,23,112,'#212647');b(x+1,0,2,112,'#403655');
  for(let v of [5,15,94,104])b(x+5,v,2,2,'#856478')
 }
 for(const [x,y,blue] of [[29,27,true],[73,49,false],[123,20,true],[122,81,false],[15,75,false]]){
  const r=blue?20:26;
  o(x,y,r,r,I);o(x,y,r-2,r-2,'#4c3154');o(x,y,r-4,r-4,'#20152f');
  for(let j=0;j<8;j++){
   const a=j*PI/4+t*(blue?1:-1);
   l(x,y,x+(r-4)*cos(a),y+(r-4)*sin(a),'#413255',3)
  }
 }
 for(let x of [5,155]){brassPier(d,x,0,97,4);for(let i=0;i<3;i++)gem(x,17+i*26,4,A)}
 function wheel(x,y,r,teeth,turn,teal=false){
  const mid=teal?'#158b98':'#c56626',lit=teal?A:Y,shade=teal?'#173b60':'#773525';
  const point=(a,k)=>[x+cos(a)*k,y+sin(a)*k];
  for(let i=0;i<teeth;i++){
   const half=PI/teeth,a=turn+2*i*half;
   const cog=(z,w)=>[point(a-half*.59*w,r-5),point(a-half*.48*w,r+z),point(a+half*.48*w,r+z),point(a+half*.59*w,r-5)];
   p(cog(2,1.35),I);p(cog(1,1),mid);l(...point(a-half*.45,r),...point(a+half*.45,r),lit)
  }
  for(let [z,c] of [[r-4,I],[r-5,lit],[r-6,mid],[r-9,shade],[r-10,I],[r-11,'#21223a']])o(x,y,z,z,c);
  for(let i=0;i<6;i++){
   const a=turn+PI*i/3;
   l(x-2,y-2,...point(a,r-11),I,5);l(x-1,y-1,...point(a,r-11),mid,3);l(x,y,...point(a,r-11),lit);
   b(...point(a,r-7),2,2,W)
  }
  o(x,y,8,8,I);o(x,y,7,7,mid);o(x,y,5,5,lit);o(x,y,4,4,shade);
  gem(x,y,3,teal?Y:A);glint(x,y-2,x)
 }
 // Ratios of meshing gears are inverse to tooth count. All three return
 // to the same orientation at the seam.
 wheel(65,49,35,18,t*2);wheel(116,31,23,12,-3*t+.24,true);wheel(116,73,23,12,-3*t+.24,true);
 cut(13,15,12,67,I);cut(14,16,10,65,'#9d4b32');b(16,18,6,61,'#261c36');
 for(let j=0;j<12;j++)b(17,74-j*5,4,3,j<7+5*sin(t)?j<7?A:Y:'#55365a');
 for(let x of [12,42,72,102,132]){
  cut(x,88,20,10,I);cut(x+1,89,18,8,'#60313c');const u=x+R(6+4*sin(t+x));
  b(u,90,7,6,A);b(u+1,90,5,1,W)
 }
 marquee(101);b(0,109,160,1,C)
}
function journalPortrait(d){
 const {b,l,p,path,o,cut,glint,marquee,t,I,G,C,Y,W,K,A,N}=d;
 const {round:R,sin}=Math;
 d.sky(59,1,114,22,13);d.city(69,409);
 for(let x of [8,151])brassPier(d,x,0,78,6);
 d.lantern(29,15);d.lantern(131,15,0,true);
 b(0,68,160,44,'#38202a');for(let i=0;i<7;i++)b(0,68+i*7,160,6,i%2?'#6d3031':'#633135');
 cut(12,26,136,71,I,7);cut(13,27,134,67,G,6);cut(14,28,132,65,'#a73730',5);
 for(const s of [-1,1]){
  const x=s<0?18:81;
  cut(x,24,61,65,'#713537',4);cut(x,23,61,63,'#df8137',3);cut(x+1,22,59,61,'#ffbc62',3);
  cut(x+2,20,57,60,'#ffecaf',3);b(x+4,20,53,2,W);
  for(let j=0;j<9;j++)b(x+6,29+6*j,48,1,'#ebb267');
  b(x+6,25,24,1,'#b75832');b(x+6,27,17,1,'#d3863e')
 }
 b(77,24,6,58,'#ad542e');b(78,24,3,58,'#622238');
 for(let j=0;j<5;j++){
  const x=25+j*10,h=12+5*j+R(3*sin(t+j));
  b(x,71-h,8,h,'#622938');b(x+1,72-h,6,h-2,[N,K,C,'#748145',N][j]);b(x+1,72-h,6,2,j%2?Y:A)
 }
 const q=R(7*sin(t)),trail=[[89,54],[99,44],[108,50],[121,32],[131,36],[133,29]];
 path(trail,'#293146',3);path(trail,'#1e9e94',2);
 for(const [x,y]of trail)b(x,y,2,2,'#004963');
 for(let x of [93,104,115]){b(x,61,8,10,C);b(x+1,62,6,8,W);b(x+2,64,4,4,N)}
 // Long feather nib travels over the second page.
 l(116+q,76,132+q,46,I,3);
 p([[117+q,71],[122+q,50],[139+q,38],[135+q,56]],'#194868');
 p([[117+q,71],[126+q,50],[138+q,40],[131+q,56]],'#24c2b4');
 l(117+q,72,135+q,45,W);glint(117+q,73,11);
 for(const [x,n] of [[25,2],[45,1],[114,2],[134,4]]){
  for(let j=0;j<n;j++){
   const y=99-5*j;
   o(x,y,11,5,I);o(x,y,10,4,C);o(x,y-2,10,4,G);o(x,y-3,8,3,Y);o(x,y-3,6,2,'#d77b2a');
   b(x-6,y+1,2,2,Y);b(x+2,y+1,1,2,Y);glint(x-6,y-3,j*4+x)
  }
 }
 marquee(106)
}
