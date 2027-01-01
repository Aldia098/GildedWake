// Moving foregrounds for the night train, solo attractions and card rooms.
// Durations use a shared two-turn pose clock. All positions wrap on the same loop.
function festivalAct(d){
 const {id,prop,b,l,o,p,cut,star,trim,gem,glint,motes,point,f,t,turn,compact,phase,mod,wave,I,G,Y,W,S,C,K,A,F,B}=d;
 const {cos,sin,abs,PI,max,round:R}=Math;
 const ruby='#b82544',navy='#163477',jade='#198a87';
 function wheels(cx,y,dir){
  for(let i=-1;i<=1;i+=2) {
   const x=cx+i*9;
   o(x,y,3,3,I);o(x,y,2,2,C);o(x,y,1,1,Y);
   l(x,y,x+2*cos(dir),y+2*sin(dir),W)
  }
 }
 if(id==='gate'){
  const rail=52;
  const x=240+R((compact?19:57)*sin(t)),y=18+R(sin(t*2)*2);
  prop('balloon',x,y,31,31);
  for(const dir of [-1,1]){
   const u=240+dir*(compact?56:111)+R(7*sin(t*dir)),v=22+R(4*sin(t+dir*2));
   prop('balloon',u,v,compact?17:24);
   if(!compact)glint(u-5,v-3,dir>0?5:15,Y);
  }
  glint(x-8,y-9,2,W,3);
  // One three-car train passes per cycle. The gaps reveal the distant rides.
  for(let i=-1;i<3;i++){
   const u=i*184+f*184/24;
   for(let q=0;q<3;q++){
    const left=u+q*39,top=rail-14-(q===1?3:0),body=[jade,navy,ruby][q];
    cut(left,top,38,rail-top,I,3);cut(left+2,top+2,34,rail-top-3,body,2);
    b(left+4,top,30,2,C);b(left+5,top,28,1,Y);b(left+2,rail-4,34,2,G);
    for(let j=0;j<4;j++){b(left+5+j*7,top+4,5,5,j===q?A:Y);b(left+5+j*7,top+4,3,1,W)}
    wheels(left+19,rail-1,t*3)
   }
  }
  return
 }
 if(id==='cup'||id==='flags'){
  motes(G,35,true);
  const cup=id==='cup';
  function banner(x,sign,w,h,shade,light){
   b(x-2,5,5,53,I);b(x-1,5,3,52,C);b(x-1,5,1,52,Y);gem(x,7,3,G);
   for(let j=0;j<w;j++){
    const q=j/w,dy=R(q*5*sin(q*turn*1.1-t*2+sign*.8)),u=x+j*sign;
    const height=h-R(Math.max(0,8-Math.abs(q-.82)*38)*q);
    const fold=sin(q*7-t*2+sign*.8),mid=11+dy+h/2;
    b(u,10+dy,1,height+1,I);b(u,11+dy,1,height-1,G);b(u,12+dy,1,height-4,fold>0?light:shade);
    if(j===4||j===w-4)b(u,11+dy,1,height-2,Y);
    if(q>.25&&q<.69){
     const a=abs(q-.47),z=R(1+(.22-a)*12+4*Math.pow(1-a/.22,4));
     b(u,mid-z-1,1,z*2+2,I);b(u,mid-z,1,z*2,Y);
     if(a<.075)b(u,mid-1,1,2,sign<0?A:K);
    }
   }
   glint(x,6,sign<0?15:2)
  }
  const gap=compact?30:56;
  banner(240-gap,-1,compact?38:68,cup?24:30,'#17347a',F);
  banner(240+gap,1,compact?38:68,cup?24:30,ruby,K);
  if(cup){
   trim(211,49,59,10,S);prop('trophy',240,29-R(wave(0)*2),62,46);glint(232,11,9,W,4);
   for(let i=0;i<26;i++){
    const q=phase(i*4.7),x=(i*47+21)%460+10+6*sin(q*turn),y=61*q;
    if(q>.07&&q<.95)b(x,y,2,3,[G,K,A,Y][i%4])
   }
  }else{
   prop('crown',240,24+5*sin(t),compact?42:59,34);
   for(const s of [-1,1])for(let j=0;j<9;j++){
    let x=240+s*(7+j*2),y=50-R(j*j*.2);
    l(x,y,x+s*3,y-4,G,2);b(x,y,2,1,W)
   }
   glint(240,14,12,Y,3)
  }
  return
 }
 if(id==='compass'){
  const r=compact?50:117;
  for(let j=-35;j<=35;j++){
   const u=240+j*4,v=31+R(9*sin(j*.23));
   b(u,v,2,2,I);b(u,v,2,1,j<f*3-36?Y:W)
  }
  prop('compass',240,31,58,58);
  for(let j of [0,1]){
   const a=-.8+.62*sin(t)+.25*cos(2*t)+PI*j;
   p([point(240,34,a-PI/2,5),point(240,34,a,18),point(240,34,a+PI/2,5)],I);
   p([point(240,34,a-PI/2,4),point(240,34,a,16),point(240,34,a+PI/2,4)],j?W:K)
  }
  o(240,34,3,3,Y);o(240,34,1,1,C);
  for(const sign of [-1,1]){
   const x=240+sign*r+R(5*cos(t)),y=31+R(sin(t*2)*2);
   p([[x-16,y],[x+15,y],[x+8,y+8],[x-9,y+8]],S);b(x-14,y,28,2,G);
   b(x,y-17,2,18,S);p([[x-2,y-18],[x-2,y-2],[x-12,y-2]],W);p([[x+3,y-15],[x+3,y-2],[x+13,y-2]],sign>0?K:B);
   for(let i=0;i<4;i++)b(x-17+i*9+2*sin(t*3+i),y+9+i%2*2,7,1,W)
  }
  for(let i=0;i<8;i++)glint(i*47+71,10+i*13%43,i*2,A);
  return
 }
 if(id!=='deck'&&id!=='card')throw Error('Unknown stage '+id);
 const n=compact?5:9,stride=compact?31:34;
 motes(A,31);
 for(let j=0;j<n;j++){
  const delay=24*j/n,x=240+(j-(n-1)/2)*stride,q=mod(f-delay),v=R(7*max(0,sin(q*PI/5))*(q<5)),y=34-v;
  const a=q<6?cos(q*PI/3):1,w=R((compact?12:14)*abs(a)),back=a<0;
  o(x,56,w+2,2,I);
  if(w<4){b(x-1,y-18,3,37,Y);continue}
  trim(x-w,y-19,w*2+1,37,back?'#341645':[navy,ruby,jade,'#4c298b'][j%4],2);
  if(w<7)continue;
  gem(x,y-2,5,back?K:j%2?Y:A);star(x,y-2,W,3);
  for(const a of [-1,1]){b(x+a*(w-5),y-14,2,2,W);b(x+a*(w-5),y+10,2,2,Y)}
  glint(x-4,y-5,delay+4,Y)
 }
}

// The camera follows the locomotive. The waterfront, parapet and sleepers
// make exact, different-length revolutions. No scenery jumps at the seam.
function expressScenery(d){
 const {b,path,cut,gem,mod,f,Y,I,N,K,A}=d;
 const {round:R,sin,PI}=Math,rail=51;
 // A low layer of lit arcades crosses in front of the distant hotels.
 for(let i=-1;i<4;i++){
  const x=i*200-R(f*200/24);
  for(let j=0;j<8;j++){
   const w=x+j*25,y=[36,40,41,37,32,39,35,39][j];
   cut(w,y,26,54-y,I,3);b(w+3,y,20,1,j%2?K:N);
   b(w+2,y+2,22,1,'#793447');
   for(let n=0;n<4;n++){
    const a=w+4+n*5;
    b(a,y+4,3,6,'#5e395b');b(a,y+4,2,4,j%3>0?'#df8553':'#71b9be');
    b(a,y+6,2,1,'#402947')
   }
   b(w,46,25,1,'#e6774b');b(w,47,25,2,'#51294e')
  }
  path([[x-1,24],[x+20,29],[x+55,32],[x+95,31],[x+118,24]],'#6c3550');
  for(let j=0;j<15;j++)b(x+j*8,25+R(7*sin(j*PI/14)),2,2,[Y,K,A][j%3]);
  b(x+118,24,2,14,'#71323c');gem(x+119,24,3,Y);
 }
 b(0,rail,480,13,I);b(0,rail+2,480,2,'#d75a32');b(0,rail+2,480,1,Y);
 for(let j=-1;j<35;j++){
  const u=j*16-R(mod(f*6,16));b(u,rail+4,10,2,'#81443a');b(u+1,rail+4,5,1,'#b77845')
 }
}
function expressAct(d){
 const {b,o,p,l,path,cut,glint,compact,prop,f,t,phase,turn,mod,Y,W,C,S,G,I,A}=d;
 const {round:R,sin,cos}=Math;
 const rail=51,lead=240+(compact?44:86)+R(9*sin(t)),height=36+R(.65*sin(4*t));
 if(!compact)prop('zeppelin',110+13*sin(t),14+3*cos(t),31,19);
 for(let i=0;i<13;i++)glint((i*47+18)%480,4+i*7%19,i*1.5,Y);
 function drivingWheel(x,y,r){
  o(x,y,r+1,r+1,I);o(x,y,r,r,'#884235');o(x,y,r-1,r-1,'#d97532');o(x,y,r-2,r-2,I);
  const spin=t*4;
  l(x,y,x+cos(spin)*(r-1),y+sin(spin)*(r-1),Y);
  b(x,y,1,1,W)
 }
 // The stock cars carry the same gold and turquoise as the palace.
 const cars=compact?2:5;
 for(let j=cars-1;j>=0;j--){
  const u=lead-43-j*35,z=rail-20+R(.62*sin(t*4+j*.91)),body=['#006574','#a72844','#4a2d70'][j%3];
  b(u-20,rail-6,40,3,I);b(u-19,rail-5,39,1,C);
  drivingWheel(u-10,49,3);drivingWheel(u+10,49,3);
  cut(u-17,z-2,34,19,I,3);cut(u-15,z,30,15,body,2);
  cut(u-17,z-4,34,6,I,2);b(u-15,z-3,30,3,'#802d45');b(u-13,z-4,26,1,Y);b(u-16,z,32,1,G);
  b(u-15,z+12,30,2,G);b(u-13,z+12,26,1,Y);
  for(let i=-1;i<=1;i++){
   const x=u+8*i;
   cut(x-4,z+2,8,9,I,1);b(x-3,z+3,6,7,i===j%3-1?A:'#ffab47');b(x-3,z+3,6,4,i===j%3-1?'#e4fff6':Y);
   b(x-3,z+3,2,2,W);b(x+1,z+7,1,3,'#844455')
  }
  glint(u-9,z-3,j*4,W,2)
 }
 // A headlamp, piston linkage and puffs moving away from the smokestack
 // are attached to the engine and not to the scrolling skyline.
 const chimney=lead+9;
 for(let j=7;j>=0;j--){
  const z=phase(3*j),u=chimney-z*(compact?70:114),y=height-12-16*z+sin(z*turn)*2;
  const r=R(2+4*z);
  d.g.save();d.g.globalAlpha=1-z*z;
  o(u,y,r+1,r,'#865476');o(u-1,y-1,r,r-1,z<.45?'#ffddae':'#dfaabe');
  b(u-r,y-2,r,1,W);d.g.restore()
 }
 p([[lead+16,height+2],[lead+70,height-7],[lead+70,height+10]],'#ffc5533b');
 prop('engine',lead,height,48,33);
 for(let i=0;i<3;i++)drivingWheel(lead-14+12*i,48,4);
 const dx=R(2*cos(t*4)),dy=R(2*sin(t*4));
 b(lead-14+dx,48+dy,25,2,S);b(lead-14+dx,48+dy,25,1,G);
 for(let j=0;j<3;j++)b(lead-14+j*12+dx,48+dy,2,1,W);
 d.star(lead+17,height+3,W,3+R(sin(2*t)));
 // Bridge girders are the nearest plane. One tie passes every two poses.
 for(let j=-1;j<8;j++){
  const x=j*96-R(mod(f*12,96));
  b(x,58,96,1,'#9e482d');b(x,59,96,1,'#552338');
  for(let i=0;i<4;i++){
   const u=x+i*24;
   path([[u,59],[u+10,66],[u+22,59]],'#603353',2);
   b(u+6,58,10,1,G);b(u+7,58,3,1,W)
  }
  b(x-2,53,5,11,I);b(x-1,54,3,10,'#8b3944');b(x-3,53,7,2,G);b(x-2,53,5,1,Y)
 }
}
