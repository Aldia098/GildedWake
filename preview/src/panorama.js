// All animated geometry is evaluated in the same 480 × 64 space as the plates.
// The narrow layout fits all essential action in the middle 164 px. Only passing
// particles and scenery can leave the viewport. Tooltips and progress live above it.
// The 8-bit prop sheets already have a limited palette and a coarser grid.
// Keep their authored colours and single-pixel edges through composition.
function panoramaFrame(id,f,compact,book,layer='all',panel=null){
 const d=panel?{...panel.tools,portrait:true}:ribbonTools(compact?336:480,64);
 const {c,g,b,o,l,cut,star,I,U,S,Y,W,G,C}=d;
 const {sin,cos,round:R,abs,max,min,PI}=Math,turn=PI*2,t=turn*f/24;
 g.save();
 if(panel)g.translate(-160+panel.dx,panel.top);
 else if(compact)g.translate(-72,0);
 const bits=sceneBits(id),lo=bits===8;
 const mod=(v,m=24)=>(v%m+m)%m;
 const phase=(delay=0)=>mod(f-delay)/24;
 const wave=(delay=0)=>.5-.5*cos(turn*phase(delay));
 const point=(x,y,a,r,h=r)=>[x+r*cos(a),y+h*sin(a)];
 const tween=(v,a,b)=>min(1,max(0,(v-a)/(b-a)));
 const ease=x=>x*x*(3-2*x);
 function glint(x,y,delay=0,hue=Y,r=3){
  const q=mod(f-delay),k=R(r*(1-abs(q-3)/3));
  if(k<0)return;
  if(k>0)star(x,y,hue,k);
  b(x,y,lo?2:1,lo?2:1,W)
 }
 function motes(col=Y,count=28,fall=false){
  for(let i=0;i<(lo?count/2:count);i++){
   const n=phase(i*7.7),x=(69*i+19)%480+sin(turn*n)*(fall?10:4)+(fall?n*12:0);
   const y=(i*i*17+7)%36+(fall?n:1-n)*25;
   if(n<.1||n>.88)continue;
   if(i%5===0&&n<.52)star(x,y,W,2);
   else b(x,y,fall||lo?2:1,lo||fall?2:1,n<.5?col:W)
  }
 }
 function burst(x,y,q,col=Y,n=13,width=23,h=17){
  if(q<0||q>1)return;
  for(let j=0;j<n;j++){
   const a=turn*j/n+.28,d=(.54+(j*11%17)/28)*q;
   const u=x+cos(a)*width*d,v=y+sin(a)*h*d+4*q*q;
   if(v<2||v>60)continue;
   const ink=j%3?col:W;
   if(q<.65)l(u,v,u-cos(a)*(1-q)*4,v-sin(a)*(1-q)*3,ink,lo?2:1);
   if(q<.75||j%2===0)b(u,v,lo||q<.4?2:1,lo||q<.3?2:1,ink);
  }
  if(q<.28)star(x,y,W,Math.max(1,R(7-21*q)));
 }
 function coin(x,y,r,angle=t){
  x=R(x);y=R(y);const w=max(1,R(r*abs(cos(angle))));
  o(x,y+1,w+1,r+1,I);o(x,y+1,w,r,C);o(x,y,w,r,G);
  if(w>2){o(x,y,w-1,r-1,Y);o(x,y,w-2,r-2,'#c86c2e');o(x,y+1,w-2,max(1,r-3),'#ef9633')}
  if(w>3){b(x-1,y-2,2,5,Y);b(x-2,y-2,4,1,W);b(x-2,y+2,4,1,Y)}
  b(x-R(w*.5),y-r+1,max(1,w-1),1,W);
 }
 function number(x,y,n,col=Y,size=1){
  const digits=[31599,11415,29671,29647,23497,31183,31215,29257,31727,31695];
  const mask=digits[n%10];
  for(let i=0;i<15;i++)if(mask&(1<<(14-i)))b(x+(i%3)*size,y+Math.floor(i/3)*size,size,size,col)
 }
 function trim(x,y,w,h,fill=U,r=3){
  cut(x-1,y-1,w+2,h+3,I,r);cut(x,y,w,h+1,C,r);cut(x,y,w,h-1,Y,r);cut(x+1,y+1,w-2,h-2,G,r-1);
  cut(x+2,y+2,w-4,h-4,S,r-1);cut(x+3,y+3,w-6,h-6,fill,1);
 }
 function bubble(x,y,r,hue,shine=W){
  o(x,y+1,r+1,r+1,I);o(x,y,r,r,S);o(x-1,y-1,r-1,r-1,hue);
  o(x-r*.38,y-r*.46,Math.max(1,r*.32),Math.max(1,r*.21),shine);
 }
 function prop(name,x,y,w,h=w){
  const art=book.part(name),s=min(w/art.width,h/art.height);
  const snap=lo?n=>R(n/2)*2:R;
  const sw=snap(art.width*s),sh=snap(art.height*s);
  g.drawImage(art,snap(x-sw/2),snap(y-sh/2),sw,sh)
 }
 Object.assign(d,{id,f,compact,book,bits,lo,t,turn,point,mod,phase,wave,tween,ease,glint,motes,burst,coin,number,trim,bubble,prop});
 if(id==='mahjong')jadeTable(d);
 else if(id==='keys')typingDuel(d);
 else if(id==='lotto'||id==='scratch')lotteryHouse(d);
 else if(['axe','pick','hammer','punch','claw','toss'].includes(id))arcadeAct(d);
 else if(['air','wind','slice'].includes(id))eventAct(d);
 else if(id==='home'){
  if(layer!=='front')expressScenery(d);
  if(layer!=='back')expressAct(d)
 }
 else festivalAct(d);
 g.restore();
 return c
}

function lotteryHouse(d){
 const {b,l,p,o,star,cut,trim,gem,bubble,coin,number,glint,burst,I,S,U,K,P,C,G,Y,W,A,N,E,B,compact,f,id,lo,mod,point,t,turn,ease,tween}=d;
 const {abs,round:R,sin,PI}=Math;
 const scratch=id==='scratch';
 const red='#ac253d',mint='#50edd4';

 // Leave both windows and the neon cactus clear. Only the scratch tool is a coin.
 for(let j=0;j<32;j++){
  const x=(j*73+13)%480;
  if(abs(abs(x-240)-(compact?62:152))<=18)continue;
  glint(x,5+j*29%48,j*3.7,j%3?Y:A,j%4?2:3)
 }
 if(!scratch){
  // Each ball travels in its own orbit while the polished cage rotates behind it.
  // The side lights intentionally have no numeric readout: the preview is not a draw result.
  for(const sign of [-1,1]){
   if(compact)continue;
   const x=240+sign*87;
   trim(x-36,31,73,20,'#351435');
   for(let j=0;j<4;j++){
    const u=x-27+18*j,q=mod(f-2*j-(sign>0?11:0));
    o(u,40,7,7,I);o(u,40,6,6,q<5?Y:S);o(u,40,4,4,q<5?W:[K,A,G,B,P][j]);o(u-1,39,2,1,W);
    if(q<4)star(u,40,W,4);
   }
   for(let j=0;j<2;j++){const s=j?1:-1;b(x+s*24-4,52,9,3,C);b(x+s*24-6,55,13,1,G)}
  }
  o(240,58,43,3,I);trim(205,50,71,9,'#512947');
  for(const [r,col]of [[27,I],[26,C],[25,Y],[24,'#dd7931'],[23,S],[22,U]])o(240,29,r,r,col);
  for(let j=0;j<12;j++){
   const a=turn*j/12+t;
   l(240,29,...point(240,29,a,22),j%2?'#ac542e':'#855240');
   const [x,y]=point(240,29,a,25);
   b(x-1,y-1,2,2,j%3?G:W)
  }
  for(let j=0;j<8;j++){
   const a=turn*j/8+t;
   const [x,y]=point(240,29,a,16);
   bubble(x,y,5,[K,A,'#9884ee',G,P,'#6de6fc',K,mint][j]);
   if(!lo)number(R(x)-2,R(y)-3,j+1,I);
  }
  o(240,29,9,9,S);o(240,29,8,8,G);o(240,29,7,7,red);gem(240,29,5,Y);
  p([[236,1],[244,1],[240,8]],I);p([[237,2],[243,2],[240,6]],Y);
  for(let i=0;i<12;i++)b(211+i*5,55,2,1,mod(i*2-f)<5?W:G);
  glint(224,10,8,W);glint(255,46,19,Y);
 }else{
  // First and last frames both hold a complete ticket. A coin scrapes off
  // three separate spots from left to right and reveals the matching row.
  for(const dir of [-1,1]){
   if(!compact){
    let x=dir<0?119:276;
    trim(x,25,85,29,red);
    for(let j=0;j<3;j++){
     const px=x+16+26*j,q=mod(f-5*j);
     o(px,39,10,10,S);o(px,39,9,9,G);o(px,39,8,8,q<12?Y:'#fff1c0');
     gem(px,39,5,q<12?K:N);if(q<6)star(px-2,36,W,3)
    }
   }
  }
  trim(211,4,59,55,'#81283d');
  for(let j=0;j<9;j++){
   const x=216+(j%3)*16,y=8+Math.floor(j/3)*16,active=j>=3&&j<6;
   const q=mod(f-(j%3)*5),open=active?tween(f,(j%3)*5+2,(j%3)*5+5)*(1-tween(f,21,23)):1;
   cut(x,y,16,16,'#743a4c',2);cut(x,y,15,15,'#fff2c8',2);
   if(active){
    o(x+7,y+7,6,6,red);star(x+7,y+7,Y,4);
   }else if(j%3===0||j===7)gem(x+7,y+7,5,N);
   else{bubble(x+7,y+6,5,j%2?G:E);if(!lo)number(x+5,y+3,(j+2)%9,I)}
   const block=R(15*(1-open));
   if(block>0){const start=x+15-block;b(start,y,block,15,N);b(start,y+1,block,12,'#56d3c4');b(start,y+2,block,2,A)}
   if(active&&open<1&&q<7)burst(x+9,y+7,mod(q-2)/5,Y,7,12,10)
  }
  const u=R(214+51*ease(tween(f,1,16))-51*ease(tween(f,19,24)));
  const v=R(32+((f<16)?3*sin(t*5):(-17*sin((f-16)*PI/8))));
  coin(u,v,8,.78*sin(t*3));
  if(f>15&&f<21)for(const dir of [-1,1])burst(240+dir*26,31,(f-15)/6,A,13,compact?14:21,16)
 }
}

function jadeTable(d){
 const {b,cut,o,ring,gem,glint,tween,ease,f,compact,I,A,W,Y}=d;
 const {round:R}=Math;
 const blue='#234392',red='#cf233b',jade='#007965';
 const width=compact?10:14,h=compact?16:20,handLeft=240-width*7-3;
 const hand=[1,2,3,5,5,6,7,8,11,12,13,0,0,4];
 function handTile(x,y,i){
  const v=hand[i],u=x+Math.floor(width/2),k=y+Math.floor((h-4)/2);
  cut(x,y,width,h+1,'#052b32',1);b(x+1,y+2,width-2,h-3,'#21c2aa');b(x+1,y+h-3,width-2,1,'#007073');
  b(x+1,y+1,width-2,h-5,'#eaa869');b(x+1,y,width-2,h-6,'#fff8da');
  b(x+2,y,width-4,1,'#ffffff');b(x+2,y+h-6,width-4,1,'#f8ca8c');
  if(v===0){
   ring(u-3,k-2,6,5,red);b(u-1,k-4,2,9,red)
  }else if(v>=11){
   for(let j=0;j<v-10;j++){
    const px=u+R((j-(v-11)/2)*3);
    b(px-1,k-4,2,8,j===1?blue:jade);b(px-1,k-1,2,1,W)
   }
  }else if(v===1){
   for(const [r,c] of [[compact?3:5,jade],[compact?2:4,W],[compact?1:3,blue],[1,red]])o(u-1,k,r,r,c)
  }else{
   let a=v===2?[[0,-1],[0,1]]:v===3?[[-1,-1],[0,0],[1,1]]:[[-1,-1],[-1,1],[1,-1],[1,1]];
   if(v===5||v===7)a.push([0,0]);if(v>=6)a.push([-1,0],[1,0]);if(v===8)a.push([0,1],[0,-1]);
   for(const [j,[dx,dy]] of a.entries()){
    const x=u+dx*(compact?2:3)-1,y=k+dy*(compact?3:4)-1;
    b(x,y,compact?2:3,compact?2:3,v===4?blue:j%3===2?red:jade);
    if(!compact)b(x+1,y+1,1,1,W)
   }
  }
 }
 // Three concealed hands and a four-sided discard area.
 const span=d.portrait?72:compact?81:112;
 for(let j=0;j<13;j++){
  const x=240+(j-6)*(compact?7:9);
  cut(x-4,0,compact?7:9,8,I,1);b(x-3,0,compact?6:7,7,'#eec592');b(x-3,0,compact?6:7,5,'#fff6d6');b(x-3,6,compact?6:7,1,A)
 }
 for(let s of [-1,1]){
  for(let j=0;j<13;j++){
   const x=240+s*span-(d.portrait?5:4),y=d.portrait?1+j*3+(j>=6?4:0):2+j*4+(j>=6?6:0);
   b(x,y,10,d.portrait?3:4,'#244139');b(x+1,y+1,8,d.portrait?2:3,'#efc588');b(x+1,y+1,7,d.portrait?1:2,'#fff4cf')
  }
  const x=240+s*(compact?54:74);
  cut(x-10,13,21,19,'#103d3d');ring(x-9,14,19,17,'#a2844e');
  for(let j=0;j<3;j++){
   const k=x-5+j*5;
   b(k-1,17,3,11,j%2?'#fbaf37':'#f7eee4');b(k,20,1,2,red);b(k,24,1,2,blue)
  }
 }
 cut(224,16,32,19,I,4);cut(225,17,30,17,'#ca8654',4);cut(226,18,28,15,'#153a39',4);
 gem(240,25,4,A);b(230,24,3,2,Y);b(247,24,3,2,Y);b(238,19,5,1,Y);b(238,31,5,1,Y);
 function discard(x,y,v,turn=false){
  let w=turn?7:5,h=turn?5:7;
  b(x,y,w,h,'#5d5b47');b(x,y,w-1,h-1,'#fff3cb');b(x+1,y+1,2,2,[jade,blue,red][v%3]);
  b(x+w-3,y+h-3,1,1,[red,jade,blue][v%3])
 }
 for(let i=0;i<6;i++){
  discard(253-6*i,9,i);discard(258+(i%2)*8,12+6*(i>>1),i+1,true);
  discard(215-(i%2)*8,30-6*(i>>1),i+2,true);
  if(i<4)discard(222+6*i,compact?36:35,i)
 }
 for(let j=0;j<13;j++){
  const rise=j===5?3*ease(tween(f,3,7))*(1-ease(tween(f,8,11))):0;
  handTile(handLeft+j*width,62-h-R(rise),j)
 }
 // A glint passes along the enamel, just above the printed faces.
 const sweep=handLeft+R(width*13*d.phase(1));
 for(let j=0;j<6;j++){
  const u=sweep-j;
  if(u<=handLeft||(u-handLeft)%width<1)continue;
  b(u,62-h+1,1,1,j===0?Y:'#fffdf5')
 }
 const x=handLeft+13*width+(compact?3:5),q=ease(tween(f,11,15));
 if(f<14||f>=20){
  const fade=1-ease(tween(f,20,24));
  const y=f>=20?62-h+R(fade*22):62-h-R(5*ease(tween(f,5,9))+6*q);
  if(d.portrait&&f>=20)handTile(x+R(22*fade),62-h,13);
  else handTile(x-R((x-247)*q),y,13);
  glint(x+3,y+3,6,Y)
 }
 if(f>=14&&f<22){
  discard(246,compact?36:35,2);glint(248,34,13,Y)
 }
}
