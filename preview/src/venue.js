// Palette and architectural details common to the arcade, performance squares
// and private salons. All distances here are logical pixels, not CSS pixels.
function sceneRoll(seed){
 let state=seed|0;
 return n=>{state=(Math.imul(1664525,state)+1013904223)>>>0;return (state>>>8)%n}
}
function brassBand(d,y,x=0,w=480,tint='#652632'){
 const {b,I,C,G,Y,W}=d;
 b(x,y,w,7,I);b(x,y,w,1,Y);b(x,y+1,w,1,C);b(x,y+2,w,3,tint);b(x,y+5,w,1,'#933a26');
 for(let i=3;i<w-2;i+=8){
  b(x+i,y+2,2,2,i%32===3?G:'#cc6a39');
  b(x+i,y+2,1,1,i%32===3?W:G)
 }
}
function brassPier(d,x,y,h,n=5,hue='#67253b'){
 const {b,cut,I,C,G,Y,S,W}=d;
 b(x-n,y,2*n+1,h,I);b(x-n+1,y,2*n-1,h,hue);
 for(const k of [-1,1])b(x+k*(n-2),y,1,h,k<0?G:'#9e4a2d');
 b(x-n+3,y,1,h,'#aa5738');
 for(let i=0;i<2;i++){
  const v=y+i*(h-6);
  cut(x-n-2,v,n*2+5,6,I,1);b(x-n-1,v+1,n*2+3,4,C);b(x-n,v+1,n*2+1,1,Y);
  b(x-n+1,v+3,n*2-1,1,G);b(x-n+2,v+1,2,3,W);b(x+n-2,v+2,2,2,S)
 }
}
function roseWindow(d,x,y,r,green=false){
 const {b,o,p,l,star,Y,W,S,I}=d;
 const dyes=green?['#1f766e','#59d9a9','#0c524e','#0fa39b','#92f2e0']:['#5b4395','#8d72e3','#284067','#3564af','#70d9ef'];
 const point=(a,z)=>[x+Math.cos(a)*z,y+Math.sin(a)*z];
 for(const [z,c]of [[r+2,I],[r+1,'#a35727'],[r,'#ffce67'],[r-1,S],[r-2,dyes[2]]])o(x,y,z,z,c);
 for(let j=0;j<12;j++){
  const t=Math.PI*j/6;p([point(t,r*.26),point(t-.24,r*.6),point(t,r-2),point(t+.24,r*.6)],dyes[j%2]);
  l(...point(t-.245,2),...point(t-.245,r-1),I);
  b(...point(t,r*.65),1,2,j%2?dyes[4]:Y)
 }
 const s=Math.max(2,Math.round(.26*r));
 o(x,y,s+1,s+1,I);o(x,y,s,s,Y);star(x,y,W,s);
}
function velvet(d,x,span,dir=1,tint='red',hang=44){
 // Cloth is gathered at a brass tie, then flares into a scalloped hem.
 const {b,l,p,path,gem,G,Y,I,W}=d;
 const col=tint==='red'?['#390e28','#69102c','#9a1632','#d52c38','#ee5341']:['#190f3b','#32115a','#4e1e81','#772798','#a747be'];
 const pts=(a)=>a.map(([u,v])=>[x+dir*Math.round(u*span),Math.round(v*hang)]);
 p(pts([[0,0],[1,0],[.86,.21],[.62,.44],[.33,.57],[.61,1],[0,1]]),col[0]);
 for(let j=0;j<12;j++){
  const s=1-j/12,w=(j%3?1:3)/32;
  p(pts([[s,0],[s*.86,.23],[s*.69,.4],[.35*s,.6],[.6*s,1],[.61*(s-w),1],[.31*(s-w),.6],[(s-w)*.72,.36],[s-w,0]]),col[[2,4,3,1,0,3][j%6]]);
 }
 const line=pts([[1,0],[.93,.12],[.78,.31],[.62,.45],[.33,.59],[.43,.78],[.63,1]]);
 path(line,I,2);path(line,G);
 for(const [u,v] of line.slice(1,4)){b(u,v,1,3,Y);b(u,v+4,1,1,G)}
 const [u,v]=pts([[.23,.6]])[0];
 l(x,v,u+dir*6,v-2,I,4);l(x,v,u+dir*6,v-2,G,2);b(u,v+3,2,8,G);b(u-1,v+9,4,3,Y);gem(u,v,3);b(u,v-1,1,1,W)
}
function marqueeCactus(d,x,foot,hat=true){
 // A luminous ribbed tube and two bent arms, on a single fluted plinth.
 const {b,p,path,l,o,cut,I,G,Y,C,W,S}=d;
 const stem=foot-8,top=foot-37;
 const arms=[[[x,stem],[x,top]],[[x,stem-10],[x-8,stem-10],[x-12,stem-14],[x-12,stem-21]],
  [[x,stem-14],[x+8,stem-14],[x+11,stem-17],[x+11,stem-25]]];
 for(const [size,ink]of [[13,'#08f89c0e'],[9,'#05252b'],[7,'#038043'],[5,'#13d976'],[3,'#07633d']]){
  for(const a of arms){
   const r=size>>1,u=a.at(-1);
   path(a.map(([i,j])=>[i-r,j-r]),ink,size);o(...u,r,r,ink)
  }
 }
 for(const a of arms.slice(1)){
  path(a.map(([i,j])=>[i-2,j-2]),'#9affbd');
  const [u,v]=a.at(-1);b(u-1,v-2,2,2,'#d7ffbf')
 }
 cut(x-4,top-3,9,stem-top+5,'#034e39');
 b(x-4,top-1,1,stem-top+1,'#0ead57');b(x-3,top-1,2,stem-top+1,'#8affb0');
 b(x,top-2,1,stem-top+2,'#14b94c');b(x+2,top,2,stem-top,'#06d791');b(x-2,top-3,5,2,'#9effbf');
 if(hat){
  const y=top-5;
  p([[x-10,y-1],[x-4,y-1],[x-1,y-8],[x+3,y-7],[x+6,y+1],[x+11,y+1],[x+9,y+6],[x-8,y+3]],I);
  p([[x-9,y-1],[x-4,y-1],[x-1,y-7],[x+3,y-6],[x+6,y+1],[x+10,y+1],[x+8,y+5],[x-7,y+3]],'#ac4a16');
  path([[x-4,y],[x-1,y-6],[x+2,y-5],[x+4,y]],'#ffaf1c',2);
  l(x-5,y-1,x+6,y+1,'#ff5231',2);l(x-9,y,x+9,y+2,Y,2);b(x-8,y-1,2,2,G);b(x+9,y,2,2,G);
  for(let i=-5;i<7;i+=4)b(x+i,y+2+(i>0),2,1,'#ff940c');b(x-1,y-5,2,2,W)
 }
 cut(x-8,stem,17,9,I);b(x-7,stem+1,15,2,G);b(x-5,stem+3,11,4,C);b(x-3,stem+3,2,4,Y);
 b(x+3,stem+3,2,4,S);b(x-7,stem+6,15,2,G);b(x-7,stem+1,7,1,W);b(x-3,stem+6,6,1,Y)
}
function festivalWheel(d,cx,cy,r,teal=false){
 const {o,b,l,I,S,G,Y,K,A,B,C,W}=d;
 const at=(i,r)=>[cx+r*Math.cos(Math.PI*i/8),cy+r*Math.sin(Math.PI*i/8)];
 for(const s of [-1,1]){l(cx-1,cy,cx+s*13,cy+r+3,I,4);l(cx,cy,cx+s*13,cy+r+3,G,2)}
 for(let j=0;j<16;j++){
  const u=at(j,r),v=at(j+1,r);
  l(cx,cy,...u,j%2?S:C);l(...u,...v,I,3);l(...u,...v,teal?A:G);
  l(...at(j,r-4),...at(j+1,r-4),teal?'#227796':S);
  b(u[0]-2,u[1]-2,5,5,I);b(u[0]-1,u[1]-1,3,3,[K,Y,B,A][j%4]);b(u[0]-1,u[1]-1,2,1,W)
 }
 o(cx,cy,5,5,I);o(cx,cy,4,4,G);o(cx,cy,3,3,C);d.star(cx,cy,Y,3)
}
function casinoSpire(d,x,y,w,ink='#32cfba',height=50){
 const {o,b,l,cut,gem,I,U,G,Y,C,S}=d;
 const half=w>>1;
 b(x-half,y,w,height-y+1,I);b(x-half+1,y,w-2,height-y,'#211836');
 for(let i=-half+3;i<=half-3;i+=4){
  for(let j=y+4;j<height;j+=5)b(x+i,j,2,3,Math.abs(i+j)%5===0?'#533254':j%3?ink:Y)
 }
 o(x,y,half+1,Math.round(w*.29),I);
 o(x,y,half-1,Math.round(w*.29)-2,ink);
 for(let i=-2;i<=2;i++)l(x,y-w*.28,x+i*half*.38,y-1,U);
 for(const [v,r] of [[y,half+4],[y+6,half+1],[height-4,half+2]]){
  cut(x-r,v,2*r+1,4,I,1);b(x-r+1,v,2*r-1,1,Y);b(x-r+3,v+1,2*r-5,1,C)
 }
 const top=Math.round(y-w*.29);
 b(x-1,top-6,3,7,S);b(x,top-6,1,7,G);gem(x,top-5,3,ink)
}
function audience(d,left,right,base,seed=47,depth=2){
 const {b,cut,I}=d,roll=sceneRoll(seed);
 for(let row=0;row<depth;row++)for(let i=left;i<right;i+=4+roll(5)){
  const y=base-row*3-roll(3),shirt=['#583a60','#2f344d','#77293f','#b27a55','#396066','#593378'][roll(6)];
  cut(i-2,y-4,6,6,I,1);b(i-1,y-4,3,4,shirt);b(i-1,y-7,3,3,'#6f4051');
  b(i,y-7,2,2,['#f8ac68','#ae829d','#ffe4a4','#d67c71'][roll(4)]);
  if(!roll(5))b(i+3,y-7,1,3,'#ffbd66')
 }
}
