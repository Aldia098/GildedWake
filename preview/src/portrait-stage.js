// A portrait is a 160 × 112 composition in its own right. Only the moving
// props use the compact theatre's coordinates. They are drawn straight into
// this canvas, preserving both the texel grid and room above/below the action.
function portraitStage(id,f){
 const d=ribbonTools(160,112);
 const {b,p,o,l,g,star,cut,sun,I,S,G,Y,W,C,B,A,K}=d;
 const {round:R,sin,cos,PI,min,max}=Math,turn=2*PI,t=f*turn/24;
 const age=(delay,period=24)=>((f-delay)%period+period)%period;
 const smooth=(a,z)=>{const k=max(0,min(1,(f-a)/(z-a)));return k*k*(3-2*k)};
 function glow(x,y,r,col='#ffb943'){
  for(let i=4;i>0;i--)o(x,y,r*i/4,r*i/4,col+['','32','1c','12','0b'][i]);
 }
 function glint(x,y,offset=0,ink=Y,height=3){
  const a=age(offset);if(a>6)return;
  const h=R(height*(1-Math.abs(3-a)/3));
  if(h>0)star(x,y,ink,h);
  b(x,y,1,1,W)
 }
 function medal(x,y,r,ink=Y){
  const points=z=>Array.from({length:10},(_,i)=>{
   const a=PI*i/5,k=z*(i%2?.48:1);
   return [x+sin(a)*k,y-cos(a)*k]
  });
  p(points(r+1),I);p(points(r),ink);b(x-1,y-1,2,1,W)
 }
 function sparks(x,y,delay,r,col,stream=false){
  const k=age(delay);
  if(k<4){b(x,y+3*(4-k),1,4,G);b(x,y+3*(4-k),1,1,W);return}
  if(k>19)return;
  const z=(k-4)/16,s=r*z*(2-z);
  if(k<8){glow(x,y,9,'#ffb773');star(x,y,W,8-k)}
  for(let j=0;j<16;j++){
   const a=j*turn/16,q=s*(j%2?.72:1),dx=cos(a),dy=sin(a);
   const u=x+dx*q,v=y+dy*q+z*z*(stream?14:5);
   if(k<13)l(u,v,u-dx*(13-k)*.33,v-dy*(13-k)*.33,col);
   if(k<17||j%2===0)b(u,v,1,1,k<12?W:col)
  }
 }
 const skies=[
  ['#150e32','#28174d','#432267','#763068','#a53c65','#d95962','#ff965e','#ffc774'],
  ['#111834','#24265c','#393c80','#525195','#7862a0','#c676a2','#fda980','#ffe298'],
  ['#253768','#3466a2','#448aca','#63b4ea','#85d1f5','#ace7f6','#edfaec','#ffffcf'],
  ['#170e30','#241440','#382159','#432e76','#523d7b','#72528e','#b86a92','#fdad77']
 ];
 function sky(end=64,tone=0,mx=46,my=27,r=13){
  const dyes=skies[tone],rng=sceneRoll(138+tone);
  b(0,0,160,112,dyes[7]);
  for(let i=0;i<8;i++){
   const y=R(i*end/8);b(0,y,160,end-y,dyes[i]);
   if(i>0)for(let x=i%2;x<160;x+=3)b(x,y-1,1,1,dyes[i]);
   for(let j=0;j<3;j++){
    const u=rng(184)-12,v=y+rng(5),w=5+rng(26);
    b(u,v,w,1,dyes[min(7,i+1)])
   }
  }
  if(tone!==2)for(let j=0;j<54;j++){
   const x=rng(160),y=rng(R(end*.63)),c=[Y,'#a889c5','#91619b',B,'#ce82ac'][rng(5)];
   b(x,y,1,1,c);
   if(j%6===0)glint(x,y,j*7,c,2)
  }
  if(r>0)sun(mx,my,r);
  for(let i=0;i<7;i++){
   const x=rng(185)-24+R(4*sin(t+i)),y=R(end*.26)+rng(R(end*.63)),h=R(y*8/end);
   const a=dyes[min(7,h+1)],ink=dyes[min(7,h+2)],w=11+rng(20);
   b(x,y,w,1,a);b(x+5,y-1,w*.55,1,a);b(x+10,y-2,5,1,a);b(x+5,y+1,w,1,ink);
   b(x-5,y+3,8,1,ink)
  }
 }
 function city(base=64,seed=52,hot=false){
  const rng=sceneRoll(seed);
  for(let j=0;j<3;j++){
   const ink=['#633461','#38264d','#17152f'][j],light=hot?['#e37963','#ffad58','#63e5d8']:['#ae5b70','#ed926e','#7d89bd'];
   for(let x=-6;x<161;){
    const w=5+j*2+rng(7),h=5+(2-j)*7+rng(14),y=base-h,cap=rng(4);
    b(x,y,w,h+1,ink);
    if(cap===1){b(x+2,y-3,w-4,3,ink);b(x+4,y-8,1,6,ink);b(x+4,y-8,1,1,G)}
    if(cap===2)p([[x-1,y],[x+R(w/2),y-5],[x+w,y]],ink);
    if(cap===3){o(x+R(w/2),y,R(w/2),3,ink);b(x+2,y+1,w-3,1,light[j])}
    for(let v=y+3;v<base;v+=4)for(let u=x+2;u<x+w-1;u+=3){
     const k=rng(9);
     b(u,v,1,k%2+1,k<2?light[j]:['#854263','#54345a','#34244d'][j]);
     if(k===1&&age(u+v)<2)b(u,v,1,1,Y)
    }
    x+=w-1+rng(3)
   }
  }
 }
 function carpet(y,hue='#58204a',edge='#8f3e52'){
  b(0,y,160,112-y,hue);
  for(let j=0;j<12;j++){
   const u=y+2+j*5;
   b(0,u,160,1,edge);
   for(let i=-8;i<=8;i++){
    const x=80+i*(13+2*j);
    l(x,u+1,x+i*2,u+4,edge)
   }
  }
  b(0,y,160,1,G);b(0,y+1,160,1,S)
 }
 function marquee(y,ink='#61203c',w=160,x=0){
  brassBand(d,y,x,w,ink);
  for(let j=0;j<w-5;j+=8){
   const u=x+j+3;
   if(age(j/2,12)<3){b(u-1,y+2,4,2,G);b(u,y+2,2,2,W)}
  }
 }
 function lantern(x,y,hook=0,teal=false){
  const h=y-hook-6;
  b(x-1,hook,2,h,I);b(x-1,hook,1,h,C);
  glow(x,y,14,teal?'#33eafa':'#ffb455');
  cut(x-5,y-6,11,13,I,3);cut(x-4,y-5,9,11,teal?'#067698':'#a53030',2);
  b(x-3,y-4,7,9,teal?'#32cdce':'#f07632');b(x-2,y-4,5,9,teal?A:Y);
  b(x-1,y-3,2,6,W);b(x-5,y,11,1,teal?'#1c7d9f':'#e84824');
  for(const v of [y-7,y+5]){b(x-3,v,7,3,S);b(x-2,v,5,1,G);b(x-2,v,2,1,Y)}
  const swing=R(sin(t+x));l(x,y+8,x+swing,y+12,G);b(x+swing-1,y+11,3,3,teal?A:K);glint(x+2,y-3,x)
 }
 function prop(name,x,y,w,h){
  const source=atelier.part(name),s=min(w/source.width,(h??w)/source.height);
  const a=R(s*source.width),z=R(s*source.height);
  g.drawImage(source,R(x-a/2),R(y-z/2),a,z)
 }
 function play(top,dx=0){
  panoramaFrame(id,f,true,atelier,'all',{tools:d,dx,top})
 }
 return Object.assign(d,{id,f,t,age,smooth,glow,glint,medal,sparks,sky,city,carpet,marquee,lantern,prop,play})
}
