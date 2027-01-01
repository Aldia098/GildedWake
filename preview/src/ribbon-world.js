// The narrow window has its own 480 x 64 theatre. World, moving foreground,
// actor and ambient light are separate layers, shared with the native renderer.
const ribbonActs=['axe','pick','punch','hammer','toss','claw','gate','slice','wind','air','card','keys','mahjong','scratch','lotto','egg','compass','flags','cup','home','train','deck'];
// Land numbers are the stable keys shared with the native texture catalogue.
const ribbonLand={axe:2,gate:3,pick:4,punch:5,mahjong:6,leap:7,egg:8,train:8,rescue:9,colossus:10,lotto:11,hammer:12,toss:13,claw:14,slice:15,wind:16,air:17,card:18,keys:19,scratch:20,deck:21,compass:22,flags:23,cup:24,home:25};
function stageLand(id,w=480){
 if(w<336&&id==='lotto')return 26;
 if(w<336&&id==='scratch')return 27;
 return ribbonLand[id]
}
function ribbonTools(w=480,h=64){
 const d=inkGrid(w,h),{b,l,o,p,cut}=d;
 const I='#110e29',U='#261b40',D='#463057',L='#87639a',M='#c188b0',G='#ffb348',Y='#ffe58f',W='#fff9ce',S='#6d3741',C='#b65535',K='#f55256',P='#ff9571',A='#8bf5e4',E='#26b9bc',N='#19728d',F='#5485d7',B='#a7dffe';
 function gem(x,y,r=3,col=A){
  p([[x-r,y],[x,y-r-2],[x+r,y],[x,y+r+2]],I);
  p([[x-r+1,y],[x,y-r],[x+r-1,y],[x,y+r]],col);
  l(x-r+1,y,x,y-r+1,W);b(x-1,y,2,1,W)
 }
 function lamp(x,y,n=K){
  b(x-2,y-5,5,12,S);cut(x-4,y-4,9,9,I);cut(x-3,y-3,7,7,n);b(x-1,y-3,3,7,G);b(x-1,y-2,2,4,Y);b(x,y+6,1,5,G);b(x-1,y+10,3,2,n)
 }
 function cord(x,y,u,v,drop,lanterns=false){
  const a=t=>Math.round(y+(v-y)*t+4*t*(1-t)*drop),n=u-x;
  for(let i=0;i<n;i++){b(x+i,a(i/n),1,2,S);b(x+i,a(i/n),1,1,G)}
  for(let i=6;i<n-3;i+=lanterns?23:9){
   let h=a(i/n)+1;
   if(lanterns){lamp(x+i,h+4);continue}
   p([[x+i-3,h],[x+i+2,h],[x+i,h+6]],[K,Y,A,P,'#bc94ef'][Math.floor(i/9)%5]);b(x+i-2,h,3,1,W)
  }
 }
 function sun(x,y,r,crescent=false){
  for(let i=5;i>0;i--)o(x,y,r+2*i,r+2*i,crescent?'#8de4ff09':'#ffaf6110');
  o(x,y,r,r,crescent?'#8ecef7':'#ffc273');o(x,y-1,r-1,r-1,crescent?'#d9f7fe':'#fff2a3');
  o(x,y-4,r-5,r-5,W);
  if(crescent)o(x+4,y-4,r-2,r-2,'#36396f');
  else for(let i=0;i<6;i++){const yy=y+2+i*3,dx=Math.round(Math.sqrt(Math.max(0,r*r-(yy-y)**2)));if(dx)b(x-dx-1,yy,dx*2+3,i>2?2:1,i<2?'#ffb772':'#ff8b61')}
 }
 function pine(x,y,h,col,hi){
  b(x-1,y-h,3,h,col);
  for(let i=0;i<4;i++){const z=y-h+i*h*.16,rad=(i+2)*h*.048;
   p([[x-rad,z+h*.36],[x,z],[x+rad,z+h*.36],[x,z+h*.30]],col);
   if(hi)l(x-rad,z+h*.36,x,z,hi)
  }
 }
 return {...d,I,U,D,L,M,G,Y,W,S,C,K,P,A,E,N,F,B,gem,lamp,cord,sun,pine};
}
// The paddock is intentionally identical to the original guide.
function paddock(){
 const {c,b,p,o,path,I,U,G,Y,W,S,C,B,sun,pine}=ribbonTools();
 const v=['#20234c','#404387','#91569a','#de797e','#ffb15d','#ffd281','#fff098'],moonX=345;
 [0,5,11,17,22,28,35].forEach((y,j)=>{b(0,y,480,64-y,v[j]);if(j)for(let x=0;x<480;x+=4)b(x+(j%2?1:0),y-1,1,1,v[j])});
 for(let j=0;j<98;j++){const x=(j*89+47)%480,y=(j*j*5+j*13+3)%18;b(x,y,1,1,j%5?'#cf95d5':W)}
 sun(moonX,28,16);
 for(let j=0;j<16;j++){
  const x=(j*113+3)%480,y=7+(j*47)%22,k=Math.min(6,Math.floor(y/6)+2);
  b(x,y,15+j%12,1,v[k]);b(x+8,y-2,7+j%8,1,v[k-1]);b(x+17,y+2,18,1,v[k]);
 }
  for(let j=0;j<16;j++){
   let x=j*36-15;o(x,49+(j*11)%9,52,27,j%2?'#386d73':'#417f75');o(x,57+j%7,32,22,'#274c65')
  }
  for(let j=0;j<72;j++){let x=(j*67)%480;if(Math.abs(x-moonX)>24)pine(x,48,12+(j*29)%26,j%3?'#18344c':'#23555a','#4c8975')}
  for(let j=0;j<42;j++){let x=(j*37)%480;o(x,47,18,7,'#142d41');o(x+3,47,13,5,'#256164')}
   b(0,40,480,24,'#315349');b(0,48,480,16,'#456c46');
   for(let j=0;j<67;j++)b(j*71%480,49+(j*13)%14,5+j%6,1,j%3?'#2f5648':'#989b4e');
   for(let x=0;x<480;x+=20){b(x,33,3,17,S);b(x,33,2,15,B);b(x,33,3,2,Y);b(x,37,20,3,C);b(x,37,20,1,G);b(x,43,20,2,S)}
   for(let x of [87,373]){b(x,26,33,22,S);b(x+7,33,12,15,I);p([[x-5,26],[x+16,10],[x+36,26]],U);path([[x-5,26],[x+16,10],[x+36,26]],G,2);b(x+23,32,6,6,Y);b(x+25,32,1,6,S)}
 return c
}

// Keep the sunset steps, the thin bands of cloud and the warm window colours
// from the original guide. Vary the footprint, roofs, setbacks and window
// pattern at both distances. The layout is stable for the entire animation.
function duskCity(d,id,palette,moon,water=false){
 const {b,o,p,l,sun,Y,W}=d;
 let seed=id*457+39;
 const roll=n=>{seed=(Math.imul(1664525,seed)+1013904223)>>>0;return (seed>>>9)%n};
 const steps=[0,5,11,17,22,28,35];
 steps.forEach((y,j)=>{
  b(0,y,480,64-y,palette[j]);
  if(j)for(let x=1;x<480;x+=4)b(x+j%2*2,y-1,1,1,palette[j])
 });
 for(let j=0;j<63;j++)b(roll(480),roll(18),1,1,j%5?'#cf95d5':W);
 sun(moon,water?22:26,water?12:16);
 for(let j=0;j<16;j++){
  const x=roll(480),y=6+roll(22),k=Math.min(6,Math.floor(y/6)+2);
  b(x,y,12+roll(19),1,palette[k]);b(x+8,y-2,7+roll(8),1,palette[k-1]);b(x+17,y+2,18,1,palette[k])
 }
 for(let plane=0;plane<2;plane++){
  const ink=plane?'#201937':'#482951',shade=plane?'#171631':'#382049';
  const wall=plane?'#504070':'#975778',bottom=water?42:53;
  for(let x=-7;x<480;){
   const w=6+roll(plane?17:13),cx=x+(w>>1);
   const hill=3*Math.sin(x*.037+id);
   const gap=Math.abs(cx-moon)<21?7:0;
   const top=Math.round((water?24:27)+hill+gap+plane*7+roll(11));
   b(x,top,w,bottom-top,ink);b(x+w-4,top,4,bottom-top,shade);
   const roof=roll(6);
   if(roof===0){
    b(x+2,top-3,w-4,4,ink);b(cx-1,top-6,2,4,ink);
    l(cx,top-5,cx,top-11,ink);b(cx,top-11,1,1,Y)
   }else if(roof===1||roof===2){
    p([[x-1,top+1],[cx,top-(w>>1)],[x+w,top+1]],ink);
    if(roof===1)l(cx,top-(w>>1),x+w-1,top,shade,2)
   }else if(roof===3){
    o(cx,top,w*.48,w*.29,ink);b(x-1,top,w+2,1,shade);
    b(cx,top-(w>>2)-4,1,5,ink);b(cx,top-(w>>2)-4,1,1,Y)
   }else if(roof===4)b(x+w-5,top-5,3,6,ink);
   const step=3+roll(3);
   for(let j=top+3;j<bottom;j+=4)for(let i=x+2;i<x+w-2;i+=step)
    if(roll(5))b(i,j,step===5?2:1,2,roll(11)?wall:Y);
   x+=w-1+roll(4)
  }
 }
 if(water){
  b(0,39,480,17,'#18324b');
  for(let j=0;j<72;j++){
   const x=roll(480),y=39+roll(16);
   b(x,y,2+roll(10),1,Math.abs(x-moon)<15?(j%3?'#ed9160':Y):j%6?'#286275':'#745279')
  }
 }
}
// The main performance sits between x=152 and 328 in the narrowest view.
// Place background landmarks outside this area or behind the action.
function ribbonWorld(land){
 if(land===8)return paddock();
 const d=ribbonTools(),compact=land===26||land===27;
 const id=compact?(land===26?11:20):land;
 d.b(0,0,480,64,d.I);
 const painters={2:woodland,3:festivalSky,4:mineShaft,5:trainingRing,6:domanParlor,7:cloudRuins,
  9:mountainSpring,10:pillarHall,11:ticketSalon,12:towerGame,13:hoopsCourt,14:ballMachine,
  15:festivalStage,16:festivalStage,17:islandBay,18:cardSalon,19:festivalSky,20:ticketSalon,
  21:cardSalon,22:marinerChart,23:openArena,24:trophyHall,25:festivalSky};
 // Scene painters receive only grid primitives; no sheet or photo is a backdrop.
 painters[id](d,id,compact);
 return d.c
}
