// Tileable rails at two different depths. The player moves with the course
// reading. The rails are a camera effect and never affect the distance.
function ribbonRail(id,near){
 const {c,b,l,p,g}=inkGrid(240,64);
 if(near){
  // A translucent wake preserves the underlying soil, sand or grass colour.
  g.globalAlpha=.28;
  for(let j=0;j<42;j++){
   const x=(j*53+7)%240,y=48+j*5%15;b(x,y,1+j%7,1,j%3?'#151126':'#fff3bc')
  }
  return c
 }
 const [, ,mid,light,,post,top]=coursePalette[id];
 for(const x of [23,97,173,222]){
  b(x,36,2,5,post);b(x,35,2,1,top);
  if(id===2){
   for(const dx of [-6,-3,3,5])l(x,42,x+dx,40-Math.abs(dx)%3,mid,2);
   b(x-3,38,2,2,light);b(x+3,39,1,2,top)
  }else{
   b(x-3,40,8,2,mid);b(x-2,40,3,1,light)
  }
 }
 for(const x of [56,193]){
  b(x,26,1,15,post);b(x,25,1,2,top);
  p([[x+1,27],[x+11,27],[x+8,29],[x+10,31],[x+1,31]],x===56?'#d44f52':'#179286');
  b(x+1,27,9,1,x===56?'#ffad70':'#91f3c6');b(x+2,28,1,2,'#fff6cc')
 }
 return c
}
function ribbonSpark(d,x,y,r,n,k){
 const {b,g,star,G,Y,W,P,A,K,E,B,M}=d;
 if(n<4){b(x,y+3*(4-n),1,2,W);b(x,y+3*(4-n)+3,1,3,G);return}
 const a=(n-4)/20,dist=r*(1-(1-a)**3),color=[Y,A,P,B][k%4];
 if(a<.15)star(x,y,W,4-Math.floor(a*18));
 g.save();g.globalAlpha=a>.65?(1-a)*2.85:1;
 for(let i=0;i<18;i++){
  let q=i*Math.PI/9+.24*k,dx=Math.cos(q),dy=Math.sin(q),t=dist*(i%2?.72:1);
  for(let j=0;j<3;j++){
   let step=t-j*(2-a*1.6);if(step<1)continue;
   b(x+dx*step,y+dy*step+7*a*a,1,j===0?2:1,j===0?W:j===1?color:[K,E,M,G][k%4])
  }
 }
 g.restore()
}
function ribbonAir(frame,night){
 const d=ribbonTools(),{c,g,b,l,p,o,path,star,I,U,G,Y,W,P,B,A,L}=d;
 for(let j=0;j<43;j++){
  let x=(j*71+5)%480,y=(j*j*5+j*7+5)%21,q=(j*17+frame)%24;
  if(q<6)star(x,y,q===3?W:j%2?Y:B,3-Math.abs(q-3));else if(q<12)b(x,y,1,1,j%3?L:W)
 }
 if(night){
  [[48,19,14,0],[130,18,13,13],[339,16,14,6],[436,20,17,17]].forEach(([x,y,r,n],j)=>ribbonSpark(d,x,y,r,(frame+n)%24,j));
  for(let j=0;j<60;j++){let x=j*8;if(x>166&&x<310)continue;let q=(j+Math.floor(frame/2))%6;b(x,60,3,1,q===1?W:q<3?G:'#814450');if(q===1)b(x+1,59,1,3,W)}
 }else{
  for(let j=0;j<7;j++){
   let x=(j*97+22+Math.round(Math.sin((frame+j)*Math.PI/12)*3))%480,y=6+(j*7)%13;
   b(x,y,6+(j%5),1,'#f6b8dc66');
  }
 }
 for(let j=0;j<34;j++){
  const a=frame*Math.PI/12+j*5.4,x=(j*113+11+Math.round(3*Math.sin(a)))%480,y=47-(frame+j*17)%24;
  if(night&&x>165&&x<315)continue;
  if((j*13+frame)%24<12)b(x,y,1,j%4?1:2,j%3?Y:A)
 }
 return c
}
// A waving chequered cloth is anchored to the pole at local x=9.
function ribbonFinish(f){
 const d=ribbonTools(180,64),{c,b,l,star,g,I,G,Y,W,A,F,B,P,K}=d;
 ribbonSpark(d,51,17,17,(f+2)%24,0);ribbonSpark(d,136,19,18,(f+14)%24,1);
 for(let i=0;i<48;i++){
  let n=(i*17+f)%24,x=(i*47+3)%172+3*Math.sin(n*.65+i),y=-4+Math.round(n*2.6);
  b(x,y,n%4===3?1:3,n%4===3?3:1,[G,W,A,K,B,Y][i%6]);
  if((i+f)%31===0)star(x,y,W,2)
 }
 return c
}
function ribbonSpeed(f){
 const {c,b,l,g,star,A,W,Y,G,P}=ribbonTools(92,64);
 for(let j=0;j<15;j++){
  let t=(j*7+f)%12,x=66-Math.floor(t*4.6),y=25+(j*73)%29;
  if(t<2||t>10)continue;
  g.globalAlpha=(11-t)/12;b(x,y,2+Math.floor((j*9%19)*Math.sin(t*.26)),1,j%4?Y:W)
 }
 g.globalAlpha=1;
 for(let j=0;j<13;j++){
  const t=(j*7+f)%12,x=76-4*t-j%6,y=55-((j*13)%5)-.08*t*t;
  if(t<2||t>10)continue;
  b(x,y,t>8?1:3,1,j%2?G:P);if(t===4&&j%2===0)star(x,y,W,2)
 }
 return c
}
