// Each screen has its own 160 x 112 stage. Frame 0 is also the still for reduced motion.
// All layers are drawn on an integer grid. No portion of the overview map is sampled.
const sceneKeys=['axe','pick','punch','hammer','toss','claw','clock','gate','slice','wind','air','leap','rescue','colossus','card','keys','bird','mahjong','scratch','lotto','egg','deck','compass','flags','cup','ledger','gear','about'];
const roomArt={race:'bird',stage:'keys',mahjong:'mahjong',lotto:'lotto',gate:'gate',triad:'card',arcade:'hammer'};
const storyFrames=24;
function frameArt(id,n=0,courseWide=false){
 const f=(Math.floor(n)%storyFrames+storyFrames)%storyFrames;
 const d=inkGrid(courseWide?960:160,112);
 const {b,p,l,path,o,ring,star,cut,c,g}=d;
 const I='#100f28',U='#1e1836',D='#302544',D2='#443154',L='#694569',V='#9266ad',A='#8be8da',E='#2baba8',N='#196674',X='#173753',S='#653644',C='#a05a3c',B='#cf7941',G='#f4b24c',Y='#ffe18a',W='#fff6cc',R='#ab334a',K='#f06154',P='#ff9d72',F='#4f75bf',H='#8cbafd',Q='#eef6fa';
 const {floor,abs,round:rd,cos,sin,PI,sqrt,min,max}=Math,turn=PI/12,t=f*turn,sw=sin(t),ripple=rd(2*sw);
 const pt=(x,y,r,a,h=r)=>[rd(x+cos(a)*r),rd(y+sin(a)*h)];
 function trim(x,y,w,h,color=U,edge=G){
  cut(x-1,y-1,w+2,h+2,I,3);cut(x,y,w,h,C,2);cut(x+1,y+1,w-2,h-2,edge,2);cut(x+2,y+2,w-4,h-4,S,1);cut(x+3,y+3,w-6,h-6,color,1);
  b(x+3,y+1,w-6,1,Y);
  for(const u of [x+2,x+w-4])for(const v of [y+2,y+h-4])b(u,v,2,2,W);
 }
 function lights(x,y,w,space=6,col=Y,v=0){
  for(let j=0;j<w;j+=space){let hot=(floor(j/space)+v+floor(f/2))%4===0;b(x+j-1,y-1,4,4,S);b(x+j,y,2,2,hot?W:col);if(hot){b(x+j-1,y,4,1,Y);b(x+j,y-1,1,4,W)}}
 }
 function sky(theme=0,ground=87){
  const skyT=[['#211e51','#392b67','#574181','#8f5892','#df7281','#ffaf76'],['#191a3f','#272854','#354875','#47719b','#72a3b9','#ffd496'],['#341d43','#562655','#864064','#bc5965','#fa805a','#ffd17c'],['#121629','#192342','#1d3852','#1c5066','#32676d','#80ba8d']][theme];
  let prev=0;
  for(let j=0;j<6;j++){const y=rd(ground*[.17,.35,.47,.67,.84,1][j]);b(0,prev,c.width,y-prev,skyT[j]);prev=y}
  for(let k=0;k<54*c.width/160;k++){
   let x=(k*71+5)%c.width,y=(k*13+k*k*3+5)%max(1,rd(ground*.6));
   if((k+f)%24===0)star(x,y,W,2);else b(x,y,k%9===0?2:1,1,[V,Y,L,H][k%4])
  }
  for(let j=0;j<6*c.width/160;j++){let x=13+j*29+rd(2*sin(t+j*.4)),y=rd(ground*.39)+(17*j)%25;
   b(x,y,j+11,1,skyT[4]);b(x+7,y-2,j+6,1,skyT[4]);b(x-3,y+2,j+4,1,skyT[5])}
 }
 function moon(x,y,r){
  o(x,y,r+3,r+3,'#ffac681e');o(x,y,r,r,G);o(x,y-1,r-1,r-1,Y);o(x-1,y-2,r-3,r-3,W);
  b(x-r-5,y+1,2*r+10,1,P);b(x+3,y+4,r,1,G)
 }
 function skyline(y,left=0,right=160){
  for(let j=0;j<2;j++){for(let x=left;x<right;x+=9+j*3){
   let h=6+abs((x*23+j*57)%22),base=y-6+6*j,ink=j?I:D;
   b(x,base-h,10+3*j,h+1,ink);b(x+1,base-h-2,5,2,ink);if(x%3===0)b(x+4,base-h-8,1,6,ink);
   for(let a=0;a<2;a++)for(let k=3;k<h-1;k+=4){const v=abs(31*x+13*k+7*a);b(x+2+a*4,base-h+k,2,2,v%7===0?B:j?D:D2);if((f+v)%24===0)b(x+2+a*4,base-h+k,1,1,Y)}
  }}
 }
 function stage(y=83,tone=D2){
  b(0,y,160,112-y,U);b(0,y,160,2,C);b(0,y,160,1,Y);
  for(let j=0;j<7;j++){let yy=y+2+j*6;for(let k=-7;k<8;k++){
   const r=13+2*j;let x=80+k*r;
   p([[x,yy],[x+r-1,yy],[x+r+2*k,yy+5],[x+2*k,yy+5]],(j+k)%2===0?tone:D);
   b(x+2,yy,r-3,1,(j+k)%2===0?L:D2)
  }}
 }
 function columns(y=88){
  for(let x of [4,143]){
   b(x-4,0,21,y,I);b(x,0,13,y,D2);b(x+2,0,8,y,U);b(x+4,0,4,y,D);b(x+1,0,1,y,B);b(x+10,0,1,y,B);
   for(const yy of [0,9,y-16,y-9]){b(x-3,yy,19,6,S);b(x-3,yy,19,2,G);b(x-1,yy,15,1,Y);b(x-3,yy+4,19,1,B)}
   gem(x+6,21,4);
  }
 }
 function gem(x,y,r=5,col=E,hi=A,low=N){
  let diamond=(w,h,z)=>p([[x,y-h],[x+w,y],[x,y+h],[x-w,y]],z);
  diamond(r+2,r+5,I);diamond(r+1,r+4,G);diamond(r,r+3,low);
  p([[x,y-r-3],[x-r,y],[x,y+1]],hi);p([[x,y-r-3],[x+r,y],[x,y]],col);
  p([[x-r,y],[x,y],[x,y+r+3]],col);
  b(x-1,y-3,1,4,W);b(x,y-4,1,1,W)
 }
 function drape(top=37){
  for(const flip of [false,true]){
   g.save();if(flip){g.translate(160,0);g.scale(-1,1)}
   p([[0,0],[51,0],[39,top*.39],[16,top],[28,91],[0,88]],I);
   for(let i=0;i<4;i++){
    let a=3+i*12,j=4+i*3;
    p([[a-8,0],[a+8,0],[j,top],[j+9,85],[j+1,89],[j-6,top]],i===0?S:R);
    path([[a+6,0],[j-1,top],[j+6,84]],S,2);path([[a+1,0],[j-3,top],[j+3,84]],K);
   }
   path([[0,top-2],[18,top],[43,14],[51,0]],G,2);path([[1,top-4],[17,top-2],[43,10]],Y);
   b(0,top+3,18,2,G);b(0,top+5,19,1,C);gem(14,top+3,3);g.restore()
  }
 }
 function burst(x,y,phase,r,co=G){
  let k=(phase+f)%24;
  if(k>18)return;
  for(let i=0;i<12;i++){
   let v=i*PI/6,a=r*(1-(1-k/20)**2)*(i%2===0?1:.72),[xx,yy]=pt(x,y+k*k/60,a,v);
   let [x1,y1]=pt(x,y+k*k/60,max(1,a-(18-k)/4),v);
   if(k<14)l(xx,yy,x1,y1,co);
   if(k<14||i%3)b(xx,yy,1,1,k<9?W:co)
  }
 }
 function pedestal(x,y,w,h=5){
  cut(x-w/2-1,y,w+2,h+2,I);cut(x-w/2,y,w,h,C);b(x-w/2+2,y,w-4,1,Y);b(x-w/2+1,y+1,w-2,2,G);b(x-w/2+2,y+3,w-4,1,S);lights(x-w/2+4,y+4,w-6,6,B)
 }
 function sparkles(x,y,w,h,q=0){
  for(let j=0;j<12;j++){
   let a=(f+11*j+q)%24,u=x+(j*41+11)%w,v=y+(j*17+7)%h;
   if(a<4)star(u,v,a===0?W:Y,a<2?3:2);else if(a<10)b(u,v,1,1,a<6?Y:B)
  }
 }
 function bits(x,y,phase,len=8,power=1){
  const k=(f+24-phase)%24;if(k>8)return;
  for(let j=0;j<len;j++){let dx=cos(j*11+13)*k*3.2*power,dy=sin(j*2.1)*k*1.8-.6*k*(8-k);
   b(x+dx,y+dy,2-k/9,j%3===0?3:1,[Y,P,W,G][j%4])}
 }
 function disc(x,y,r,flip=1){
  const w=max(1,rd(r*flip));o(x,y,w+1,r+1,I);o(x,y,w,r,C);o(x,y-1,w,r-1,G);
  if(w>2){o(x,y-1,w-1,r-2,Y);o(x,y,w-2,r-3,B)}
  if(w>4){b(x-2,y-3,5,1,Y);b(x-2,y+2,5,1,G);b(x-1,y-2,3,4,G)}
  b(x-w*.6,y-r+1,w,1,W)
 }
 function digit(x,y,value,col=I,s=1){
  const lines=['111101101101111','010110010010111','111001111100111','111001111001111','101101111001001','111100111001111','111100111101111','111001010010010','111101111101111','111101111001111'];
  [...String(value)].forEach((a,i)=>[...lines[+a]].forEach((v,j)=>{if(v==='1')b(x+(i*4+j%3)*s,y+floor(j/3)*s,s,s,col)}))
 }
 function pin(x,y,r=6,co=R){
  o(x,y,r+1,r+1,I);o(x,y,r,r,co);o(x-1,y-1,r-2,r-2,co===R?K:co===N?E:V);b(x-3,y-3,3,2,W)
 }
 function block(x,y,r=6,scale=1){
  const w=r*2;cut(x-r-1,y-r-1,w+3,w+4,I);cut(x-r,y-r,w+1,w+2,'#146163');cut(x-r,y-r,w+1,w,Y);cut(x-r+1,y-r+1,w-1,w-3,W)
 }
 const kit={...d,I,U,D,D2,L,V,A,E,N,X,S,C,B,G,Y,W,R,K,P,F,H,Q,f,t,sw,ripple,pt,trim,lights,sky,moon,skyline,stage,columns,gem,drape,burst,pedestal,sparkles,bits,disc,digit,pin,block};
 if(['axe','pick','punch','hammer','toss','claw'].includes(id))arcadeScene(id,kit);
 else if(coursePosters.includes(id))courseScene(coursePosters.indexOf(id),kit,courseWide);
 else if(['slice','air','wind','clock','gate','egg','keys','mahjong'].includes(id))regionScene(id,kit);
 else if(id==='leap')leapScene(kit);
 else if(id==='rescue'||id==='colossus')rescueScene(kit,id==='colossus');
 else palaceScene(id,kit);
 return c;
}

function arcadeScene(id,d){
 const {g,b,p,o,l,path,star,ring,cut,I,U,D,D2,L,V,A,E,N,X,S,C,B,G,Y,W,R,K,P,F,H,Q,f,t,sw,ripple,pt,trim,lights,sky,moon,skyline,stage,columns,gem,drape,burst,pedestal,sparkles,bits,disc,digit,pin}=d;
 const {floor,abs,round:rd,cos,sin,PI,max,min}=Math;
 function shadow(cx,y,w=46){o(cx,y,w,5,I);o(cx,y,w-6,3,U)}
 function wood(x,y,w,h){
  b(x-1,y-1,w+2,h+2,I);b(x,y,w,h,S);b(x+1,y,w-2,h,C);b(x+4,y,w-6,h,B);b(x+2,y,2,h,G);
  for(let j=5;j<w;j+=5)b(x+j,y+3+(j*7)%6,1,max(1,h-10),C)
 }
 function tool(x,y,a,kind){
  // Rotate about a fixed grip instead of translating the whole pick/striker.
  const P=(u,v)=>{
   if(kind==='axe')v=-v;
   return [x+u*cos(a)+v*sin(a),y+u*sin(a)-v*cos(a)]
  };
  const shp=(pts,col)=>p(pts.map(q=>P(...q)),col);
  const beam=(u,v,w,h,col)=>shp([[u,v],[u+w,v],[u+w,v+h],[u,v+h]],col);
  beam(-11,-3,55,6,I);beam(-10,-2,52,4,C);beam(-10,0,53,2,G);beam(-9,1,44,1,Y);
  for(let j=-8;j<8;j+=4){beam(j,-2,2,4,S);beam(j,1,2,1,B)}
  if(kind==='hammer'){
   beam(33,-15,19,30,I);beam(34,-14,17,28,S);beam(35,-13,15,26,C);beam(36,-12,13,24,R);
   for(let q of [-14,8]){beam(34,q,17,6,I);beam(35,q+1,15,4,B);beam(36,q+1,12,3,G);beam(38,q+2,7,1,W)}
   beam(37,-8,3,16,K);beam(47,-8,2,16,S);
   shp([[39,0],[43,6],[47,0],[43,-6]],Y);shp([[41,0],[43,3],[45,0],[43,-3]],E)
  }else if(kind==='axe'){
   shp([[36,8],[44,7],[47,0],[55,-7],[53,-15],[45,-21],[34,-23],[32,-14],[36,-8]],I);
   shp([[37,7],[43,6],[46,-1],[53,-8],[51,-14],[44,-19],[35,-21],[33,-14],[37,-8]],F);
   shp([[34,-15],[41,-14],[48,-11],[53,-8],[51,-14],[44,-19],[35,-21]],H);
   shp([[34,-19],[42,-18],[48,-16],[51,-13],[45,-19],[35,-21]],Q);
   beam(36,-5,9,10,S);beam(37,-4,7,8,G);beam(38,-3,5,6,C);beam(38,2,5,1,Y);
  }else{
   shp([[31,-19],[40,-15],[45,-8],[47,0],[45,10],[40,15],[32,20],[36,10],[38,-2],[35,-10]],I);
   shp([[33,-17],[41,-11],[45,-5],[45,6],[39,14],[34,18],[39,6],[39,-4],[37,-11]],F);
   shp([[33,-17],[41,-12],[45,-4],[45,7],[41,12],[43,3],[42,-5]],A);beam(37,-5,10,10,S);beam(38,-4,8,8,G);beam(41,-3,2,6,W)
  }
 }
 const swing=(f<8?f*.02:f<13?.16-1.16*((f-8)/5)**2:f<16?-1+.14*sin((f-13)*Math.PI/3):-1+Math.sin((f-16)*PI/16));
 function motion(x,y,r,a,dir=1){
  if(f<10||f>14)return;
  for(let i=0;i<3;i++){
   let v=dir*(i*.16+.05);
   for(let j=0;j<8;j++)l(...pt(x,y,r+i*3,a+v+dir*j*.11),...pt(x,y,r+i*3,a+v+dir*(j+1)*.11),i===0?W:i===1?Y:B)
  }
 }
 if(id==='hammer'){
  sky(1);moon(26,24,13);skyline(83);stage();shadow(83,100,61);
  for(const x of [7,139]){trim(x,37,14,50,X);gem(x+7,36,6);for(let yy=52;yy<82;yy+=7)b(x+4,yy,6,2,F)}
  const pulse=f>=13?Math.min(1,(f-13)/3)*Math.min(1,(24-f)/6):0;
  // Cobalt crystal in a stepped brass tower, with a rack of lamps climbing on impact.
  for(const side of [-1,1]){
   let u=53+side*17;trim(u-6,43,13,41,N);b(u-3,48,6,26,X);b(u-2,50,2,21,F);gem(u,42,5,F,H,'#47458d')
  }
  trim(39,26,29,62,X);b(43,30,21,49,I);
  for(let m=0;m<11;m++){const y=74-4*m,hot=m<Math.ceil(pulse*11);b(44,y,19,3,hot?[E,A,Y,W][floor(m/3)]:D2);b(45,y,17,1,hot?W:F);b(50,y,1,3,hot?A:N);b(56,y,1,3,hot?A:N)}
  trim(34,23,39,8,D);lights(39,26,30,5,A);
  gem(53,15+rd(-pulse*2),10,pulse>.9?Y:F,pulse>.9?W:A,pulse>.9?P:'#5a4ca1');
  if(pulse>.75){burst(53,15,10,20,A);sparkles(30,2,42,28)}
  pedestal(54,77,56,9);pedestal(54,84,65,8);pedestal(86,94,116,7);b(86,89,49,5,D);b(86,89,49,1,H);
  const y=82+rd(f===13?6:f===14?3:0);
  cut(86,y,34,11,I);cut(87,y+1,32,8,R);cut(89,y+1,28,4,K);b(91,y+1,24,1,W);
  let a=3.59+swing*1.04;
  motion(139,48,52,a,1);tool(139,48,a,'hammer');bits(104,83,13,17,1.5);
  sparkles(32,8,99,76);
 }else if(id==='axe'){
  sky(3);moon(114,22,15);
  for(let j=0;j<14;j++){
   let x=j*14-8,y=18+(j*31)%36;
   b(x,y,3,70,U);
   for(let z=0;z<4;z++)p([[x-9-z,y+17+z*10],[x+1,y+z*8],[x+12+z,y+17+z*10]],j%2?X:'#172639')
  }
  b(0,76,160,36,'#18393e');b(0,88,160,24,'#102c30');
  for(let j=0;j<46;j++){let x=(j*51)%160,y=79+(j*11)%29;b(x,y,j%4+4,1,j%2?'#377763':N)}
  shadow(66,99,48);
  for(let x of [0,145]){wood(x,0,13,90);for(let j=0;j<6;j++)o(x+sin(j)*16,6+j*4,17,7,j%2?'#437a3d':'#276749')}
  p([[20,96],[39,76],[43,25],[35,13],[56,22],[65,10],[70,33],[63,61],[66,80],[85,98]],I);
  p([[25,94],[41,76],[45,26],[62,19],[65,34],[60,64],[66,83],[79,96]],C);
  p([[35,94],[47,72],[47,36],[57,32],[55,78],[62,94]],B);
  path([[36,90],[49,69],[50,45]],G,2);path([[28,94],[42,82],[46,65]],S,2);path([[70,86],[53,78],[56,59],[60,37]],S,2);
  for(let j=0;j<12;j++){
   const x=5+j*10+((j+f)%8<4?1:0),y=7+rd(sin(j*1.7)*6)+rd(j%3)*3;
   o(x,y+6,15,14,I);o(x,y+4,15,12,'#205041');o(x,y,13,11,'#46874d');o(x,y-3,11,8,'#94ba48');b(x-6,y+4,5,2,'#bedd57')
  }
  for(const x of [2,113,133,13]){
   const y=92+(x*7)%14;for(const j of [-1,0,1]){p([[x,y+4],[x+8*j,y-8+j],[x+5+j*3,y-5],[x+4,y+2]],j?'#488c47':'#65993f');l(x,y+2,x+7*j,y-8,'#9cc65c')}
  }
  p([[66,56],[48,65],[66,72]],I);path([[52,65],[64,57]],Y);
  const a=4.19+swing*.89;motion(106,54,45,a);tool(106,54,a,'axe');bits(59,64,13,17);
  for(let i=0;i<6;i++){let k=(f+5*i)%24,x=39+i*19+sin(k*.36)*4;b(x,14+k*3,3,2,'#82b14f');b(x+2,14+k*3,2,1,Y)}
  sparkles(26,28,110,64)
 }else if(id==='pick'){
  // Amber chevron seam and fan of back-lit ore. Crystal faces are separate stepped planes.
  b(0,0,160,112,I);
  for(let j=0;j<6;j++)for(let k=0;k<8;k++){
   let x=k*22-7*(j%2),y=j*19;
   cut(x,y,21,18,(j+k)%2?D:U,4);l(x+4,y,x+17,y,D2);
  }
  for(let x of [5,144])wood(x,0,10,102);
  path([[10,43],[36,9],[124,9],[149,43]],I,7);path([[10,42],[36,7],[124,7],[149,42]],C,5);wood(0,0,160,7);
  for(let j=0;j<12;j++){
   let a=PI*j/6;path([pt(65,52,20,a),pt(65,52,47,a)],S,6);path([pt(66,53,21,a),pt(66,53,46,a)],B,4);path([pt(67,54,21,a),pt(67,54,45,a)],Y,2)
  }
  for(let k=0;k<3;k++){
   let w=28-k*4;p([[65,4+k*5],[65+w,34],[65+w-6,47],[65+w,66],[74,98],[56,98],[65-w,66],[65-w+6,47],[65-w,34]], [I,B,'#462e36'][k])
  }
  path([[65,26],[54,42],[65,57],[76,42],[65,26],[54,42]],G,2);l(65,55,65,79,G,2);path([[55,68],[65,84],[75,68]],G,2);
  gem(66,43,5,B,W,S);star(66,61,W,3);stage(93);
  for(let i=0;i<10;i++){
   let x=[5,13,23,36,24,108,120,139,132,151][i],y=92+(i*3)%11,h=12+i*13%26;
   p([[x-8,y-3],[x-10,y-h+7],[x-6,y-h],[x,y-h+3],[x+5,y-1]],F);
   p([[x-8,y-3],[x-10,y-h+7],[x-6,y-h],[x,y-2]],H);p([[x-10,y-h+7],[x-6,y-h],[x,y-h+3],[x-5,y-h+9]],A);b(x-7,y-h+3,2,3,W)
  }
  pedestal(66,94,61,7);
  const a=3.74+swing*.88;motion(104,41,45,a);tool(104,41,a,'pick');bits(68,57,13,19);sparkles(7,48,144,43)
 }else if(id==='punch'){
  sky(2);skyline(82);stage();shadow(80,96);
  for(let i=0;i<3;i++){b(0,52+i*12,160,3,i%2?F:R);b(0,52+i*12,160,1,i%2?H:P)}
  for(let x of [35,115]){wood(x,12,11,83);trim(x-3,67,17,28,R);lights(x+1,71,11,5)}
  trim(27,6,106,16,R);lights(31,11,98,6);gem(80,12,9,K,Y,R);
  const k=f-10,angle=k<0?0:-.86*Math.sin(k*.78)*Math.exp(-.19*k);
  let [u,v]=pt(79,23,32,PI/2-angle);l(78,20,u-1,v,I,4);l(79,20,u,v,G,2);
  o(u,v+1,20,23,I);o(u,v+1,18,21,'#711c36');o(u-1,v-1,17,19,R);o(u-3,v-4,14,15,K);o(u-7,v-9,7,7,P);
  path([[u-9,v-9],[u-8,v-12],[u-4,v-13]],W,2);b(u-9,v-21,17,3,D);b(u-7,v+16,13,2,S);
  const j=108+rd(21*(1-max(0,1-abs(k/4))**2)),y=49+rd(7*(k>0?min(1,k/4):.4));
  for(let a=0;a<3;a++){let x=j+1-a*6;cut(x,y-4+a*2,31,18,I,5);cut(x+2,y-2+a*2,27,14,[N,F,H][a],4)}
  cut(j-12,y-13,29,28,I,6);cut(j-10,y-11,25,24,F,6);cut(j-9,y-10,23,17,H,4);b(j-5,y-8,9,2,Q);
  trim(j+12,y-12,14,28,R);bits(94,53,10,19);shadow(80,95,49);pedestal(80,92,97,6)
 }else if(id==='toss'){
  sky(0);skyline(82);stage(79,C);b(0,81,160,3,S);b(0,83,160,1,G);
  for(let j=0;j<8;j++){let x=j*25-8,y=60+rd(sin(j*5)*3);o(x,y,7,7,U);o(x,y+12,10,10,U);b(x+2,y-2,2,1,G)}
  for(let x of [3,10,132]){b(x,68,7,11,S);b(x,69,2,10,G)}
  l(8,105,158,105,Y,2);l(114,82,85,103,Y);l(135,81,158,103,Y);
  trim(107,10,44,41,R);cut(111,14,36,33,Q,1);ring(117,22,24,22,K);ring(118,23,22,20,K);
  trim(128,51,12,41,X);pedestal(134,91,36,6);b(112,40,20,4,I);
  const arc=min(f/15,1),x=f<15?rd(14+91*arc):105+rd(Math.max(0,f-20)*2),y=f<15?rd(79-44*arc-135*arc*(1-arc)):rd(35+(f-15)*8-max(0,(f-21)*15));
  o(x,98,9+rd(y/18),2,S);
  for(let j=0;j<5;j++)l(89+j*7,42,100+j*4,62+max(0,7-abs(f-17)*4),H);
  o(x,y,10,10,I);o(x,y,9,9,C);o(x-1,y-1,8,8,'#fa7726');o(x-2,y-3,6,5,'#ffa33d');
  for(let j=0;j<2;j++){const v=f*.43+PI/2*j;l(...pt(x,y,9,v),...pt(x,y,9,v+PI),S)}
  path([pt(x,y,9,f*.43+.6),pt(x,y,5,f*.43+PI/2),pt(x,y,9,f*.43+2.45)],S);b(x-5,y-6,3,2,Y);
  for(let j=0;j<5;j++){l(91+j*6,44,99+j*4,62+max(0,7-abs(f-17)*4),W);l(91+j*6,44,98+j*4,55,Q)}
  b(87,40,35,5,I);b(88,41,33,3,K);b(88,41,33,1,P);
  if(f>15)bits(105,44,16,16);
  trim(8,10,38,21,I);digit(16,15,f>=19?'03':'00',Y,2)
 }else if(id==='claw'){
  sky(1);skyline(84);stage();shadow(80,101,51);
  trim(24,6,112,97,D);trim(30,17,100,71,X,F);b(34,21,92,62,'#242352');b(37,22,86,59,'#243e70');
  for(let i=0;i<16;i++){let x=40+i*41%79,y=24+i*17%43;b(x,y,2,1,F);if((f+i)%15===0)star(x,y,Q)}
  b(35,23,90,3,I);b(35,24,90,1,H);
  for(let k=0;k<2;k++)for(let j=0;j<7;j++){let x=37+j*14+(k?2:0),y=76+k*7+(j*7)%3;
   if(j===3&&!k)continue;pin(x,y,7,[N,R,D2][(k+j)%3])}
  let dx=f>13&&f<21?rd(30*Math.sin((f-13)*PI/8)):0,x=79+dx;
  let y=rd(29+Math.max(0,1-Math.abs(f-8)/6)*24);
  let wide=f<8||f>17?8:2;
  b(x-2,22,5,y-18,I);b(x-1,23,2,y-19,H);trim(x-8,y,17,10,F);
  const ballY=f<8?73:f<18?y+19:Math.min(74,49+(f-18)*9);
  pin(f<18?x:108,ballY,8,R);b((f<18?x:108)-4,ballY+1,8,1,Y);
  for(let k of [-1,1]){
   const a=[[x+k*5,y+8],[x+k*(8+wide),y+16],[x+k*(4+wide),y+24]];
   path(a,I,4);path(a,H,3);path(a,Q);
  }
  for(let j=0;j<2;j++)l(38+j*5,38,53+j*5,23,H,2);
  cut(23,6,114,10,R,2);lights(28,10,105,6);pedestal(80,99,122);b(30,88,99,9,B);
  b(61,89,36,7,I);b(43,86,3,8,I);o(44,86,4,3,R);b(42,84,3,1,W);b(110,91,8,3,R);b(110,90,8,1,Y);sparkles(33,27,90,50)
 }
}
