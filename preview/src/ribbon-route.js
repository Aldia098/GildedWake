// Platforms and traveller are painted separately. Route progress selects a
// position, never the reverse. The client can hold a position between updates.
function ribbonIsland(mode,f){
 const {c,g,b,p,o,gem,star,I,Y,W,S,C,P,G}=ribbonTools(40,42);
 const s=Math.sin(f*Math.PI/12);
 // The lip is a fixed 21 px below the image origin. Real route coordinates
 // continue to select the traveller's feet and the flag / prize state.
 const island=atelier.part(['crystalStep','forestStep','pillarStep'][mode]);
 g.drawImage(island,2,21,36,21);
 const shine=5+(f%8)*4;
 b(shine,21,3,1,W);b(shine+1,20,1,1,Y);
 if(mode===0){
  if(f<8){let n=f%8,off=Math.round(s*2);gem(20,9+off,4,Y);star(23,6+off,W,n<4?2:1)}
  if(f>=16){g.drawImage(atelier.part('treasure'),15,2,22,20);star(29,5,W,Math.round(2+s))}
 }else if(f>=16){
  // Leave the left edge for the traveller.
  g.translate(5,0);
  o(21,14,9,6,I);o(21,13,8,6,G);o(17,13,6,6,Y);o(15,9,6,6,S);o(15,8,5,5,Y);b(12,7,2,3,I);b(11,6,2,1,W);
  p([[11,9],[5,11],[11,12]],P);p([[16,4],[22,0],[20,5]],G);p([[25,13],[33,8],[29,16]],G);
  o(25,12+s,4,3,Y);b(16,19,4,2,C);b(22,19,4,2,C);star(28,5,W,2+Math.round(s))
 }else if(f<8){
  g.drawImage(atelier.part('bomb'),13,2,14,20);
  if(f<5)star(24,3,f%2?W:G,2+f%2);else{star(21,12,G,10);star(21,12,W,7)}
 }
 return c
}
function ribbonTraveller(f){
 const {c,g,b,p,l,cut,path,star,I,Y,W,S,C,K,A,E,N,F,B,G}=ribbonTools(32,32);
 const t=f*Math.PI/12,s=Math.sin(t),air=f<12,h=air?0:Math.round(s*1.6);
 g.save();g.translate(0,h);
 path([[14,16],[8,15+s*2],[3,18+s*3],[0,16+s*4]],S,3);
 path([[14,16],[8,15+s*2],[3,18+s*3],[0,16+s*4]],K,2);
 g.restore();
 for(const i of [-1,1]){
  let x=17+i*(air?6:3),y=air?25+i:28;
  path([[16+i*2,20],[x,23],[x-1,y],[x+2,y]],I,4);
  l(x,24,x,y,C,2);b(x,y,4,2,G)
 }
 g.translate(0,h);
 cut(11,13,13,11,I);b(13,14,9,8,N);b(17,15,4,6,E);b(12,15,10,2,K);l(20,17,24,air?14:21,Y,3);
 cut(9,4,17,12,I,4);cut(11,5,14,10,'#c27043',3);b(19,9,7,5,Y);b(23,9,2,4,I);
 cut(9,3,16,9,I,3);cut(10,4,14,6,F,2);b(12,5,9,2,B);b(8,9,19,2,A);b(11,10,5,4,N);b(17,2,3,5,A);
 p([[16,3],[8,0],[12,5]],K);
 if(air)star(6,23+Math.round(s*2),W,2);
 return c
}
function ribbonDeckHeight(i,mode){
 return mode===0?[51,43,36,46,40,34,45,39,33][i]:[55,52,49,46,44,41,38,35,32][i]
}
// The miniature has eight visual spans even for routes with many more landings.
// Use the actual route readout in the header.
function ribbonTraverse(draw,w,mode,ratio,f,watch,calm){
 const v=Math.min(8,Math.max(0,ratio*8)),k=Math.min(7,Math.floor(v)),q=v-k,
  y=i=>ribbonDeckHeight(i,mode),scale=Math.min(1,(w-36)/297),x=i=>Math.round(21+i*(w-42)/8);
 const width=Math.round(40*scale),rim=Math.round(21*scale),walker=Math.round(32*Math.max(.70,scale));
 for(let i=0;i<=8;i++){
  const pose=i===8?16+f%8:mode?(watch&&i===Math.min(7,Math.floor(v)+1)?f%8:8+f%8):i<=v?8+(f+i)%8:(f+i)%8;
  draw('island'+mode,pose,x(i)-Math.round(20*scale),y(i)-rim,width,rim*2)
 }
 const xx=x(0)+v*(w-42)/8-Math.max(0,v-7)*14*scale,yy=y(k)+(y(k+1)-y(k))*q;
 const arc=Math.max(0,Math.min(13,yy-31));
 draw('walker',q>.02&&q<.97&&!watch?f%12:12+f%12,Math.round(xx-walker/2),Math.round(yy-walker+2-(calm?0:Math.sin(Math.PI*q)*arc)),walker,walker)
}
