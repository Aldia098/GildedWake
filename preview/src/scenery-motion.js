// Small independent movements anchor each stage to its setting. All lights
// are rasterised onto a transparent plane below the actors. No sampled image,
// fractional camera transform or affine warp is used for the scenery.
function sceneLightKey(n){
 if(n===7||n===8)return 'sky';
 if(n===3||n===19||n===25)return 'night';
 return 'light'+n
}
function lightPlate(land,f){
 const d=ribbonTools(),{c,b,o,l,p,star,path,Y,A,W,B}=d;
 const {round:R,sin,cos,abs,PI,max}=Math,turn=2*PI,t=f*turn/24;
 const phase=k=>((f-k)%24+24)%24;
 const id=land===26?11:land===27?20:land;
 const alpha=(col,u)=>col+Math.min(255,max(0,R(u*255))).toString(16).padStart(2,'0');
 function lamp(u,v,k){
  const q=.48+.32*sin(t+k)+.20*cos(t*3-k);
  o(u,v,8,7,alpha('#ff981b',.02+.10*q));o(u,v,4,4,alpha('#ffdc48',.04+.14*q));
  b(u-1,v-2,2,4,alpha('#fff4c1',.20+.78*q))
 }
 function gleam(x,y,k,hue=W,len=3){
  const z=phase(k);
  if(z>7)return;
  const radius=R(len*(1-abs(z-3)/4));
  if(radius>1)star(x,y,alpha(hue,.72),radius);
  b(x,y,1,1,hue)
 }
 function twinkle(x,y,start,ink=W){
  const q=.5+.5*cos(t-start);
  b(x,y,2,1,alpha(ink,.21+.76*q));
  if(q>.88)b(x-1,y,4,1,alpha(ink,.35))
 }
 function fringe(y,color=Y){
  for(let x=3;x<480;x+=8){
   const q=phase((x-3)/8);
   if(q<7)b(x,y,2,2,alpha(color,.96-q*.11))
  }
 }
 function waves(x,y,width,num,spread,hue,direction=1){
  for(let j=0;j<num;j++){
   const a=phase(j*2.61)/24;
   if(a<=.06||a>=.93)continue;
   const u=x+(j*71)%width+R(direction*(a-.5)*11),v=y+(j*13+1)%spread;
   const w=R((j%6+3)*sin(PI*a));
   b(u-w/2,v,w,1,alpha(j%5===1?W:hue,.78*sin(a*PI)))
  }
 }
 function fan(x,y,r,key=0){
  for(let j=0;j<8;j++){
   const a=turn*j/8+PI/8,q=.5+.5*sin(t+a+key);
   const u=x+R(r*cos(a)),v=y+R(r*sin(a));
   o(u,v,2,2,alpha(j%3?A:Y,.035+.30*q));
   if(q>.93)b(u,v,1,1,W)
  }
  gleam(x,y,R(key*3),W,2)
 }
 function beam(x,v,tilt=6,seed=0,colour='#fff199'){
  const spread=R(tilt+8*sin(t+seed));
  p([[x-3,v],[x+spread-8,0],[x+spread+7,0],[x+3,v]],alpha(colour,.062));
  l(x,v,x+spread,0,alpha(colour,.12),2);
  twinkle(x-1,v,seed)
 }
 switch(id){
 case 2:{
  // Sparse lights recede into the clearing. Keep the dial and swing readable.
  for(let j=0;j<18;j++){
   const u=j<7?48+13*j:298+15*(j-7),v=27+(j*13)%23,a=t+j*1.8;
   const x=u+R(3*cos(a)),y=v+R(2*sin(2*a)),q=.5+.5*cos(a+j);
   if(q<.35)continue;
   o(x,y,3,3,alpha('#c5ff54',.10*q));b(x,y,1,1,alpha('#f5ff88',q))
  }
  for(const x of [148,198,283,337,382])twinkle(x,3+x%5,x);
  break
 }
 case 4:{
  for(const u of [42,173,307,438])lamp(u,18,u*.1);
  for(const s of [-1,1])for(let i=0;i<9;i++){
   const x=240+s*(107+i*13);
   gleam(x,15+(7*i)%33,(i*7+s*5),i%3?A:Y,i%2?2:3)
  }
  for(let i=0;i<12;i++){
   const v=phase(i*3.7)/24;
   if(v>.86)continue;
   const x=22+(i*193)%432+R(2*sin(v*turn)),y=12+R(38*v*v);
   b(x,y,1,2,alpha('#f5b178',.55-.48*v))
  }
  break
 }
 case 5:case 13:{
  const ring=id===5;
  if(ring){
   for(const x of [25,120,346,447])beam(x,6,5,x*.3,'#ffa563');
   for(let side of [-1,1])for(let j=0;j<3;j++)twinkle(240+side*(188-13*j),18+j*8,side+j);
  }else{
   for(const x of [167,240,313])beam(x,6,4,x*.21,'#ffd570');
   for(const x of [25,88,391,454])for(let j=0;j<5;j++)twinkle(x,6+j*6,2+j*.7-x*.13,j%2?Y:A);
  }
  // A few points of light across the stands, never an illuminated wall.
  for(let j=0;j<20;j++){
   const x=(ring?18:103)+(j*101)%(ring?445:273);
   gleam(x,ring?28+(7*j)%8:33+j%3,j*5.43,j%3?Y:B,2)
  }
  fringe(60);
  break
 }
 case 6:{
  for(const x of [17,463])lamp(x,28,x);
  for(const x of [63,417]){
   gleam(x-15,9,x%12);gleam(x+15,52,11+x%12);
  }
  for(const s of [-1,1]){
   const x=240+123*s;
   const q=.5+.5*cos(t+s*1.3);
   for(let j=0;j<4;j++){
    const a=j*PI/2;
    l(x+5*cos(a),32+5*sin(a),x+11*cos(a),32+11*sin(a),alpha('#64efc0',.04+.23*q))
   }
   twinkle(x-1,31,s,'#8ff9ce')
   // Reflections in the lacquer between the discard pool and the walls.
   // These are inside the narrow crop, just outside the two score racks.
   for(let j=0;j<5;j++){
    const u=240+s*(69+R(3*sin(j*PI/4)));
    const v=10+j*6;
    b(u-1,v,3,1,'#09816a');b(u,v-1,1,3,'#108b73');
    twinkle(u,v,s*j*.84,'#67bd99')
   }
  }
  break
 }
 case 9:{
  // The two distant falls move more slowly than the water on the near rock.
  for(const [x,y,w] of [[56,13,19],[90,31,10],[338,25,14],[382,15,9]]){
   for(let j=0;j<w;j+=2){
    const span=54-y,fall=phase(j*2.3+x)*(w<15?1:2)/24;
    const z=R(span*(fall%1)),length=Math.min(7,span-z);
    if(length>0)b(x+j,y+2+z,1,length,j%3?'#a1f7fd':'#dcfff1')
   }
   for(let j=0;j<12;j++){
    const q=phase(j*2)/24;
    b(x+(j*5)%w+R((j%2?-1:1)*q*4),57-R(3*sin(q*PI)),2,1,j%2?A:W)
   }
  }
  waves(2,58,475,51,6,A);
  for(let j=0;j<8;j++)gleam(32+j*59,7+(j*13)%12,j*4.75,W,2);
  break
 }
 case 10:case 15:case 16:{
  for(const x of [92,240,388])fan(x,10,7,x*.05);
  for(const x of [63,180,301,416])beam(x,26,x<240?-13:13,x*.07,id===16?'#b2f7ff':'#ffd777');
  for(let x=5;x<480;x+=12){
   const y=R(25+5*((x-240)/240)**2);
   if(id!==10||x>99&&x<337)twinkle(x,y,(x/12)%7);
  }
  if(id===10){
   for(let x=116;x<=353;x+=6){
    const v=48+R(13*sin((x-113)*PI/243));
    twinkle(x,v,-x*.07,Y)
   }
   for(let x of [88,360])gleam(x,15,x%23,A,4);
  }else{
   // Follow only the arc of the mosaic. Keep the amber warning floor clear.
   const rim=id===15?145:154;
   for(let j=0;j<12;j++){
    const a=(j+(f/24))*PI/12,x=240+rim*cos(a),y=46+15*sin(a);
    b(x-2,y,4,1,j%3?W:A);b(x,y-1,1,3,Y)
   }
  }
  break
 }
 case 11:case 20:{
  // Cabinet lights stay outside the neon sign and the hat, even when narrow.
  const slim=land===26||land===27;
  const radius=slim?19:24;
  for(const s of [-1,1]){
   const u=240+s*(slim?62:152);
   for(let k=-6;k<=6;k++){
    const a=k*PI/12,v=R(19-radius*cos(a)),x=u+R(radius*sin(a));
    if(v>=3&&abs(x-u)<=16)continue;
    if(phase(k*2+s*4)<=5)b(x-1,v,2,2,k%2?Y:W)
   }
   if(!slim){
    fan(240+s*208,26,13,s);
    gleam(240+s*85,19,9+s*4,A,3)
   }
  }
  fringe(61,id===20?A:Y);
  break
 }
 case 12:{
  for(let s of [-1,1]){
   fan(240+s*140,29,7,s*.3);fan(240+s*191,29,9,s*1.5);
   for(let x of [113,194,217])gleam(240+s*x,31+(x%3)*4,x%23+s*4,A);
  }
  for(let j=0;j<24;j++)gleam((j*197+31)%480,(j*41+9)%18+1,j*.9,B,2);
  fringe(60,A);
  break
 }
 case 14:{
  for(const x of [48,425])fan(x,27,12,x*.1);
  for(let x=7;x<480;x+=21)for(let y=13;y<38;y+=9){
   const u=x+(y%2?6:0),z=phase(x/6+y/4);
   if(z<5){b(u-1,y,3,1,'#76b3c5');b(u,y-1,1,3,'#95dedd')}
  }
  break
 }
 case 17:{
  waves(10,38,462,61,20,'#8cfcff');
  for(let j=0;j<5;j++){
   const u=92+R(48*j+sin(t+j)*5),v=7+R(2*cos(t*2+j*5));
   if(j===2)continue;
   const k=R(2*cos(t*2+j));
   path([[u-3,v-k],[u,v],[u+3,v-k]],'#315675')
  }
  break
 }
 case 18:{
  for(let s of [-1,1]){
   const x=240+s*185;
   fan(x,20,11,s);
   gleam(x-3,32,8+s*4,A);
   o(x,39,12,6,alpha('#31fff4',.07+.05*sin(t+2*s)))
  }
  for(let i=0;i<40;i++)twinkle(5+12*i,8+R(2*sin(i*.71)),i*.75,Y);
  fringe(60);
  break
 }
 case 21:{
  // Candle reflections walk along the gold stamped book fittings.
  for(let x of [64,416])lamp(x,14,x*.1);
  for(let j=0;j<7;j++){
   gleam(8+7*j,10+j%3*18,j*3,Y,2);
   gleam(425+7*j,10+(j+1)%3*18,j*3+9,Y,2)
  }
  fringe(60);
  break
 }
 case 22:{
  waves(62,17,343,37,35,'#7eccca',-1);
  for(const x of [77,396]){
   const y=x===77?34:45;
   gleam(x,y,15*(x>380),Y,3);
   for(let j=0;j<4;j++)twinkle(x+R(cos(j*PI/2)*9),y+R(sin(j*PI/2)*9),j,A)
  }
  break
 }
 case 23:{
  for(let i=0;i<29;i++){
   const s=i%2?-1:1,x=i*61%118;
   if(x>65&&i%3===0)continue;
   gleam(s<0?x:480-x,9+12*R(x/52)+i%5,i*4.83,i%2?W:Y,2)
  }
  fringe(60);
  break
 }
 case 24:{
  for(let x of [138,240,342])fan(x,13,14,x*.02);
  for(let s of [-1,1]){
   beam(240+s*13,49,s*79,1+s*.85);
   gleam(240+s*173,31,14+s*7,Y,4)
  }
  fringe(61);
  break
 }
 default:throw Error('Unknown light plane '+id)
 }
 return c
}
