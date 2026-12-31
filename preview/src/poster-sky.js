// A distant park below the caption, drawn independently of the 160 × 112 scene.
// The same 24 transparent frames are used for the native panel.
// The top half is visible only for tall paper, without changing the scene scale.
const skyHeight=320;
function promenadeSky(frame=0){
 const {c,g,b,l,p,o,star,path}=inkGrid(160,skyHeight);
 const dark='#140f29',wall='#231b40',shade='#3b3159',edge='#735075',
  copper='#a36662',gold='#dc9a64',lit='#ffdf8b',aqua='#80d5bf';
 const f=frame%24;
 // A diagonal trail of stardust connects two small constellations.
 for(let i=0;i<146;i++){
  const x=(i*31+17)%160,y=(i*29+Math.floor(i/3)*13+9)%160;
  const pulse=(i*7+f)%24;
  b(x,y,1,1,pulse<2?'#d99c88':i%4?'#554671':'#7c6591');
 }
 for(let i=0;i<260;i++){
  const x=(i*41+11)%160,y=117-.45*x+((i*83+Math.floor(i/11)*9)%41-21);
  b(x,y,1,1,i%3?'#463666':'#594270')
 }
 function constellation(nodes,phase,light){
  path(nodes,'#615078');
  nodes.forEach(([x,y],i)=>{
   const age=(f+i*5+phase)%24;
   star(x,y,age<5?light:'#967091',age<3?3:2);
   b(x,y,1,1,age<5?lit:light);
  })
 }
 constellation([[22,77],[46,65],[51,44],[70,61],[91,53],[74,74],[46,65]],3,'#e1aa74');
 constellation([[77,119],[102,108],[118,119],[132,99],[145,106]],12,'#88c1d7');
 for(const [sx,sy,k] of [[109,16,18],[65,112,6]]){
  const t=(f+k)%24;
  if(t>9)continue;
  const x=sx-3*t,y=sy+2*t;
  g.globalAlpha=.83*Math.sin(Math.PI*t/10);
  l(x,y,x+15,y-10,'#775a85');l(x,y,x+8,y-5,'#cf8b86');
  star(x,y,lit,t>2&&t<7?2:1);
  g.globalAlpha=1
 }
 g.translate(0,skyHeight-160);
 // The upper sky is only revealed when the player expands tall settings.
 for(let i=0;i<56;i++){
  const x=(i*47+3)%160,y=(i*29+i*i*3+9)%72;
  b(x,y,1,1,(i+f)%24===0?lit:[edge,shade,'#786998'][i%3])
 }
 for(const [x,y]of [[22,20],[65,59],[136,30],[90,13],[48,35]])star(x,y,copper,2);
 function balloon(x,y,r,cloth){
  o(x,y,r,r+1,wall);o(x,y,r-1,r,cloth);
  o(x,y,Math.ceil(r*.46),r,copper);
  l(x-r,y+1,x-2,y+r+5,edge);l(x+r,y+1,x+2,y+r+5,edge);
  l(x-3,y+r,x-2,y+r+5,gold);l(x+3,y+r,x+2,y+r+5,gold);
  b(x-3,y+r+5,7,3,wall);b(x-2,y+r+5,5,1,gold);
  b(x-2,y-r-1,5,1,gold);b(x,y-r,1,r*2,shade);
  p([[x,y-4],[x-3,y],[x,y+4],[x+3,y]],gold);b(x-1,y-1,3,3,aqua)
 }
 balloon(30,38+Math.round(2*Math.sin(f*Math.PI/12)),6,edge);
 balloon(108,60+Math.round(2*Math.sin((f+7)*Math.PI/12)),10,'#823c59');
 for(const [x,y,k] of [[67,28,0],[142,65,13]]){
  const t=(f+k)%24;
  if(t>=15)continue;
  g.globalAlpha=Math.min(.8,1-t/15);
  for(let j=0;j<10;j++){
   const a=j*Math.PI/5,r=2+14*(1-(1-t/15)**2);
   const u=x+r*Math.sin(a),v=y+r*Math.cos(a)+t*t/22;
   b(u,v,1,1,j%2?lit:aqua);
   b(u-2*Math.sin(a),v-2*Math.cos(a),1,1,edge)
  }
  g.globalAlpha=1
 }
 g.translate(0,72);
 // A narrow band of dusk, then the neighbouring towers on the horizon.
 for(const [y,col] of [[37,'#8555850c'],[44,'#99508914'],[50,'#c274911c'],[55,'#e0937626'],[59,'#ffbf6a33']])b(0,y,160,88-y,col);
 for(let i=0;i<45;i++){
  let x=(i*79+17*i*i)%160,y=(i*19+9*i*i+13)%55;
  b(x,y,1,1,[edge,shade,'#8677ad',copper][i%4])
 }
 for(const [x,y,start] of [[13,27,0],[43,43,19],[74,20,14],[103,37,7],[143,32,10],[118,9,3]]){
  const age=(f+start)%24;
  if(age<=6)star(x,y,age===3?lit:edge,age===3?2:1);
  b(x,y,1,1,age<7?lit:gold);
 }
 for(let i=0;i<21;i++){
  const x=i*8-3,y=55+(7*i+i*i)%13;
  b(x,y,9,23,shade);b(x+2,y-2,5,3,shade);b(x+4,y-5,1,4,shade);
  for(let j=0;j<4;j++)b(x+2+j%2*3,y+2+4*Math.floor(j/2),1,2,(i*5+j)%6?edge:gold)
 }
 // The passenger wheel turns by one gondola over a cycle. Cabin floors stay level.
 const wheel=(r,i)=>[Math.round(125+r*Math.cos(i)),Math.round(57+r*Math.sin(i))];
 for(let i=0;i<12;i++){
  const a=(i+f/24)*Math.PI/6,[x,y]=wheel(19,a);
  l(125,57,x,y,shade);l(x,y,...wheel(19,a+Math.PI/6),edge);
  l(...wheel(15,a),...wheel(15,a+Math.PI/6),edge);
  b(x-2,y,5,4,wall);b(x-1,y+1,3,1,i%3?gold:aqua);b(x-1,y+2,3,1,copper)
 }
 path([[115,76],[125,56],[135,76]],wall,3);o(125,57,4,4,wall);star(125,57,gold,3);b(125,57,1,1,lit);
 function turret(x,y,w,high){
  b(x-w,y,w*2+1,88-y,wall);
  b(x-w-1,y,w*2+3,2,dark);
  p([[x-w-1,y-1],[x,y-high],[x+w+1,y-1]],wall);
  l(x-w,y-1,x,y-high,edge);l(x,y-high,x+w,y-1,copper);
  b(x,y-high-5,1,6,gold);b(x-1,y-high-5,3,1,lit);
  b(x-w,y,w*2+1,1,gold);b(x-w+1,y+3,1,13,shade);b(x+w-1,y+3,1,13,shade);
  for(let i=x-w+3;i<x+w-1;i+=3)b(i,y+4,1,6,i%3?copper:gold)
 }
 turret(5,70,6,10);turret(24,60,8,14);turret(39,70,6,11);turret(58,63,6,11);
 turret(97,63,6,11);turret(151,65,8,14);
 // The central, tiered saucer and its lit crown.
 b(73,53,13,26,wall);
 for(let k=0;k<3;k++){
  const y=56+k*7,r=8+k*6;
  p([[79-r,y],[79+r,y],[79+r-5,y+6],[84-r,y+6]],dark);
  b(79-r,y,2*r+1,1,gold);b(81-r,y+2,2*r-3,1,edge);
  for(let x=83-r;x<79+r-2;x+=3)b(x,y+3,1,2,(x+k*3+Math.floor(f/3))%8===0?lit:copper)
 }
 p([[79,35],[85,46],[79,55],[73,46]],copper);p([[79,38],[83,46],[79,53],[75,46]],aqua);
 l(79,38,76,46,lit);l(76,46,79,52,gold);
 path([[69,45],[72,51],[79,55],[86,51],[89,45]],gold);
 b(0,77,160,11,dark);
 for(let i=0;i<160;i+=5)b(i,74,3,6,dark);
 for(let phase=0;phase<3;phase++){
  const x0=[0,46,112][phase],n=[46,66,48][phase];
  for(let i=0;i<n;i++){
   const y=Math.round(67+9*Math.sin(i*Math.PI/n));
   b(x0+i,y,1,2,dark);b(x0+i,y,1,1,copper);
   if(i%5===1)b(x0+i,y+1,2,2,(i+phase+Math.floor(f/3))%8===0?lit:gold)
  }
 }
 // A tiny airship above the promenade. Only the deeper settings panels reveal this part.
 const x=42+Math.round(4*Math.sin(f*Math.PI/12)),y=25+Math.round(1.4*Math.cos(f*Math.PI/12));
 b(x-18,y+3,6,1,edge);b(x-25,y+1,10,1,shade);
 p([[x-12,y-5],[x-8,y-3],[x-4,y],[x-12,y+4]],copper);
 o(x,y,10,5,wall);o(x,y,9,4,edge);o(x,y-1,8,3,copper);b(x-6,y-3,12,1,gold);
 b(x-9,y,19,1,wall);b(x-3,y+5,7,2,copper);b(x-2,y+5,4,1,gold);
 for(let k=-5;k<=5;k+=5){l(x+k,y-3,x+Math.round(k*1.32),y+2,shade);b(x+k,y-1,1,1,lit)}
 b(0,81,160,1,edge);
 for(let i=0;i<160;i+=4)b(i,83,2,2,i%12?wall:edge);
 return c
}
const skyFrames=[];
const posterSky=()=>'<div class="print-sky" aria-hidden="true"><canvas width="160" height="'+skyHeight+'"></canvas></div>';
function paintPosterSky(clock,fixed){
 const canvas=$('.print-sky canvas');
 if(!canvas)return;
 const pose=fixed?0:Math.floor(clock/184)%24;
 if(canvas.dataset.frame===String(pose))return;
 if(!canvas.offsetHeight)return;
 const ctx=canvas.getContext('2d');ctx.clearRect(0,0,160,skyHeight);
 ctx.drawImage(skyFrames[pose]??=promenadeSky(pose),0,0);
 canvas.dataset.frame=String(pose)
}
