// The narrow window has its own 480 x 64 theatre. World, moving foreground,
// actor and ambient light are separate layers, shared with the native renderer.
const ribbonActs=['axe','pick','punch','hammer','toss','claw','gate','slice','wind','air','card','keys','mahjong','scratch','lotto','egg','compass','flags','cup','home','train','deck'];
const ribbonLand={axe:2,pick:4,punch:5,hammer:5,toss:5,claw:5,gate:3,slice:6,wind:7,air:7,leap:7,rescue:9,colossus:10,card:11,keys:5,mahjong:6,scratch:11,lotto:11,egg:8,train:8,deck:11,compass:3,flags:11,cup:11,home:3};
const ribbonStars=[11,79,169,267,309,393,452];
function ribbonTools(w=480,h=64){
 const d=inkGrid(w,h),{b,l,o,p,cut,path,star,g}=d;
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
 function hill(x,y,w,base,col,hi,shadow){
  const shape=[[x-9,base],[x+1,base-7],[x+3,y+8],[x+6,y+7],[x+6,y+2],[x+9,y+2],[x+9,y],[x+w,y],[x+w+1,y+5],[x+w+5,y+6],[x+w+6,base-9],[x+w+17,base]];
  p(shape,col);p([[x+w-5,y+2],[x+w,y+3],[x+w,y+9],[x+w+4,y+8],[x+w+6,base-6],[x+w+11,base],[x+w-1,base],[x+w-6,y+12]],shadow);
  b(x+7,y+1,w-5,1,hi);b(x+6,y+2,2,6,hi);b(x+2,y+8,5,2,hi);b(x+11,y+5,1,5,hi);
  for(let j=0;j<3;j++){b(x+w-4-j*3,y+6+j*5,1,4,shadow);b(x+4+j,y+16+j*3,5+3*j,1,hi)}
 }
 function pine(x,y,h,col,hi){
  b(x-1,y-h,3,h,col);
  for(let i=0;i<4;i++){const z=y-h+i*h*.16,rad=(i+2)*h*.048;
   p([[x-rad,z+h*.36],[x,z],[x+rad,z+h*.36],[x,z+h*.30]],col);
   if(hi)l(x-rad,z+h*.36,x,z,hi)
  }
 }
 function goldCity(end,tone,hi){
  for(let i=0,x=-5;x<490;i++,x+=12){
   const h=6+(i*17+i*i)%16,y=end-h;
   b(x,y,13,h,tone);b(x+2,y-2,8,3,tone);b(x+5,y-5,1,4,tone);
   if(i%3===0){p([[x,y-1],[x+5,y-8],[x+11,y-1]],tone);b(x+5,y-9,1,1,Y)}
   for(let j=2;j<h-1;j+=4)for(let m=0;m<3;m++)b(x+2+3*m,y+j,1,2,(i+j+m*13)%5?hi:G)
  }
 }
 return {...d,I,U,D,L,M,G,Y,W,S,C,K,P,A,E,N,F,B,gem,lamp,cord,sun,hill,pine,goldCity};
}
function ribbonWorld(id){
 // Courses bypass this theatre. Index 2 is the twilight grove for the woodcutting game.
 if(id<2)throw Error("Unknown theatre "+id);
 const {c,g,b,l,p,o,cut,star,ring,path,I,U,D,L,M,G,Y,W,S,C,K,P,A,E,N,F,B,gem,lamp,cord,sun,hill,pine,goldCity}=ribbonTools();
 const palettes=[null,null,
 ['#142342','#223967','#32667c','#3c9491','#78b888','#bad88d','#ffe4a5'],
 ['#110f33','#201947','#31215e','#56327c','#9a4790','#e97586','#ffb780'],
 ['#100f28','#171530','#181f42','#243357','#324e79','#4279a1','#83c5d2'],
 ['#150e30','#2a144d','#4b225f','#8c3369','#cc5067','#e17969','#ffb470'],
 ['#251736','#452052','#6c2760','#a83d64','#da6364','#ef9966','#ffc882'],
 ['#242359','#42529c','#537db5','#7aa4d4','#a4cce5','#f2c0c0','#ffdda3'],
 ['#20234c','#404387','#91569a','#de797e','#ffb15d','#ffd281','#fff098'],
 ['#261644','#4b295b','#854078','#b54f78','#d76964','#ed925f','#ffc479'],
 ['#151735','#24245a','#36396f','#36518b','#356c8f','#4095a8','#7bd6c2'],
 ['#120e26','#231439','#2f1946','#4a2b5a','#69405c','#ae5665','#e18269']
 ];
 const v=palettes[id];
 [0,5,11,17,22,28,35].forEach((y,j)=>{b(0,y,480,64-y,v[j]);if(j)for(let x=0;x<480;x+=4)b(x+(j%2?1:0),y-1,1,1,v[j])});
 for(let j=0;j<98;j++){const x=(j*89+47)%480,y=(j*j*5+j*13+3)%18;b(x,y,1,1,j%5?'#cf95d5':W)}
 const moonX=[0,0,280,334,0,60,123,140,345,319,348,0][id];
 if(moonX)sun(moonX,id===10?17:28,id===10?12:16,id===10);
 for(let j=0;j<16;j++){
  const x=(j*113+3)%480,y=7+(j*47)%22,k=Math.min(6,Math.floor(y/6)+2);
  b(x,y,15+j%12,1,v[k]);b(x+8,y-2,7+j%8,1,v[k-1]);b(x+17,y+2,18,1,v[k]);
 }
 if(id===9){
  for(let j=-1;j<13;j++){
   const x=j*41,y=19+(j*17+20)%12;
   p([[x-15,43],[x+12,y+5],[x+23,y+3],[x+27,y],[x+35,y+5],[x+62,43]],'#cc5263');
   p([[x-15,43],[x+12,y+5],[x+27,y],[x+21,y+6],[x+18,y+6],[x+10,42]],'#ef7260')
  }
  for(const [x,y,w] of [[-12,10,42],[50,23,18],[100,9,29],[149,24,24],[188,14,38],[263,23,14],[345,26,17],[374,9,37],[421,17,16],[451,7,34]])hill(x,y,w,45,'#873254','#df6256','#632950');
  for(let j=0;j<21;j++){let x=j*25,y=35-(j*41)%7;o(x,y+9,25,10,'#4b214c');b(x-4,y-1,6,1,'#a34456')}
  // A sandstone viaduct, with the glow between the pillars left visible.
  for(const [x,len]of [[16,92],[218,50],[350,116]]){
   b(x,30,len,2,'#45224b');
   for(let i=0;i<len;i+=13){b(x+i,31,2,11,'#48234b');l(x+i,34,x+i+4,31,'#48234b');l(x+i,34,x+i-4,31,'#48234b');b(x+i,29,1,1,Y)}
  }
  for(const x of [0,48,93,142,351,379,427,460])hill(x-8,15+(x*17)%27,30,65,'#542543','#b04e48','#301e3e');b(0,58,480,6,U)
 }else if(id===7){
  for(let i=0;i<10;i++){
   const x=i*53-6,y=20+(i*7)%12;
   for(let j=0;j<3;j++)o(x+12*j,y-j%2*3,11+3*j,4,v[4]);
   b(x-14,y+1,60,2,'#ffdfad');b(x-9,y+4,32,1,'#ffd191')
  }
   for(let j=0;j<11;j++){const x=j*53-27,y=46+((j*11)%9);o(x,y+14,45,14,'#7f81ba');o(x+6,y+12,39,12,'#a59fd5');o(x-5,y+11,24,11,'#ffd3c5')}
   for(const [x,y] of [[30,21],[92,39],[144,29],[337,29],[387,36],[444,22]]){
    p([[x-14,y],[x+15,y],[x+4,y+11],[x+1,y+19],[x-7,y+12]],D);
    p([[x-11,y+1],[x+2,y+2],[x-6,y+10]],L);b(x-13,y-2,28,3,N);b(x-9,y-3,20,2,A);pine(x+4,y-3,10,U);pine(x+7,y-3,6,U);b(x-6,y+4,2,11,B);b(x-8,y+15,6,1,W)
   }
 }else if(id===2||id===8){
  for(let j=0;j<16;j++){
   let x=j*36-15;o(x,49+(j*11)%9,52,27,j%2?'#386d73':'#417f75');o(x,57+j%7,32,22,'#274c65')
  }
  for(let j=0;j<72;j++){let x=(j*67)%480;if(Math.abs(x-moonX)>24)pine(x,48,12+(j*29)%26,j%3?'#18344c':'#23555a','#4c8975')}
  for(let j=0;j<42;j++){let x=(j*37)%480;o(x,47,18,7,'#142d41');o(x+3,47,13,5,'#256164')}
  if(id===8){
   b(0,40,480,24,'#315349');b(0,48,480,16,'#456c46');
   for(let j=0;j<67;j++)b(j*71%480,49+(j*13)%14,5+j%6,1,j%3?'#2f5648':'#989b4e');
   for(let x=0;x<480;x+=20){b(x,33,3,17,S);b(x,33,2,15,B);b(x,33,3,2,Y);b(x,37,20,3,C);b(x,37,20,1,G);b(x,43,20,2,S)}
   for(let x of [87,373]){b(x,26,33,22,S);b(x+7,33,12,15,I);p([[x-5,26],[x+16,10],[x+36,26]],U);path([[x-5,26],[x+16,10],[x+36,26]],G,2);b(x+23,32,6,6,Y);b(x+25,32,1,6,S)}
  }
 }else if(id===4){
  b(0,0,480,64,'#1c1835');
  for(let j=0;j<37;j++){let x=j*13,y=(j*23)%16;p([[x-12,0],[x+24,0],[x+14,10+y],[x-2,22+y],[x-8,y+4]],j%2?'#413358':'#38294d')}
  for(const x of [12,50,90,128,163,309,355,391,435,477]){
   b(x,4,5,55,S);b(x,7,2,41,C);b(x-12,3,30,4,C);l(x,20,x+14,6,S,3);lamp(x+8,16);
   for(let j=0;j<4;j++){let a=x-14+8*j,y=26+(x*j+5)%21;p([[a-7,55],[a-3,y+6],[a+2,y],[a+6,y+8],[a+5,55]],N);p([[a-5,53],[a-3,y+6],[a+2,y],[a,47]],A);l(a-3,y+6,a+2,y,W)}
  }
 }else{
  goldCity(46,'#3f2759','#975778');goldCity(54,'#201937','#504070');
  for(let j=0;j<7;j++){const x=j*75+18,y=42-(j*7)%14;
   if(id===6){
    b(x-9,y-8,18,30,S);b(x-6,y-8,12,23,U);
    for(let k=0;k<3;k++){let a=y-k*7,r=16-3*k;
     p([[x-r,a],[x-6,a-3],[x,a-9],[x+7,a-3],[x+r,a],[x+r-1,a+3],[x-r+1,a+3]],'#142238');
     path([[x-r-1,a-1],[x-r+3,a+1],[x+r-3,a+1],[x+r+1,a-1]],G);b(x-5,a+2,10,2,K);b(x-4,a+2,8,1,Y)}
    b(x,y-25,1,4,Y)
   }else if(id!==11){
    const c=id===10?N:S;
    b(x-9,y+4,18,55,c);o(x,y+6,12,4,C);o(x,y+3,11,3,G);o(x,y+2,10,3,c);o(x,y,7,6,c);b(x-8,y+3,17,1,Y);b(x,y-10,1,8,G);b(x-1,y-10,3,2,Y);
    for(let k=0;k<4;k++)b(x-7+k*4,y+9,2,8,k%2?G:Y)
   }
  }
  if(id===10){for(let x of [54,150,353,420]){cut(x-9,9+x%16,22,61,I,5);b(x-5,15+x%16,14,48,'#126067');b(x+1,16+x%16,3,42,E);b(x-4,14+x%16,11,2,A);b(x-9,36,22,2,G)}}
  if(id===11){b(0,33,480,31,'#231a3d');b(0,39,480,25,'#1c474f');for(let j=0;j<24;j++)b(j*20,43+j%5*4,16,1,'#2d5d5f')}
  if(id!==3&&id!==10)for(let x of [0,346])cord(x,-4,x+136,-1,12,true);
  if(id===3||id===5||id===11)for(let x of [27,81,138,342,399,456]){
   b(x-4,20,9,33,I);b(x-2,19,5,33,D);b(x+1,22,1,30,C);b(x-3,22,1,30,G);b(x-5,16,11,4,S);b(x-5,16,11,1,G);gem(x,12,5)
  }
 }
 if(id===2){
  b(0,48,480,16,U);b(0,48,480,2,'#4c8077');b(0,50,480,7,'#303552');
  b(0,50,480,1,'#99ba76');b(0,57,480,1,'#505077');b(0,58,480,6,I);
 }else if(![7,8,9,10].includes(id)){
  if(id!==11){b(0,49,480,15,U);b(0,51,480,4,D);for(let x=1;x<480;x+=17)l(x,51,x-4,56,I)}
  b(0,56,480,8,I);b(0,56,480,2,C);b(0,56,480,1,Y);
  for(let x=0;x<480;x+=8)b(x,60,3,2,S);
 }
 return c
}
