// Timber stage. The clearing is fixed to the action. The bough and cabin
// sit on its ground line, but move with the window edges, behind the actors.
function drawClearing(draw,w,f){
 const small=w<316;
 // Frame complete groups of pendants. Only empty branch is allowed to
 // cross the left edge, even at widths between the gallery presets.
 if(w>=430)draw('bower',f,0,0);
 else if(w>=284)draw('bower-short',f,0,0);
 else if(w>=248)draw('bower',f,(w>>1)-210,-2);
 else draw('bower',f,Math.min(-103,(w>>1)-206),-6);
 draw(small?'hut':'lodge',f,w-(small?56:112),0)
}

// A few repeated plants in the same palette tie the oak, path and hut together.
function grovePlants({b,o,l,p}){
 function fern(x,y,h,lit=false){
  const dark=lit?'#176141':'#0a3c37',leaves=lit?'#5ba339':'#157452',tips=lit?'#b1cd39':'#57ac50';
  for(const [s,k] of [[-1,.66],[.3,1],[1,.53]]){
   const u=x+Math.round(s*h*.8),v=y-Math.round(k*h);
   p([[x,y],[u-s*2,v+1],[u+2*s,v-1],[u+s,v+3]],dark);
   l(x,y-1,u,v,leaves);l(u,v,u-2*s,v+1,tips);
   if(h>6){l(u,v+3,u-s*3,v+3,leaves);b(u,v+2,2,1,tips)}
  }
 }
 function cap(x,y,r){
  const v=y-r-2;
  b(x-1,v,3,r+3,'#7f4340');b(x-1,v,2,r+2,'#f8ae73');b(x-1,y-2,1,2,'#ffe6a0');
  o(x,v,r+1,Math.ceil(r*.67),'#4a1d36');o(x,v-1,r,Math.ceil(r*.65),'#ba2b39');
  b(x-r,v,2*r+1,1,'#f16437');b(x-r+1,v-2,Math.max(r,2),2,'#ff5133');
  b(x-r+1,v-2,2,1,'#fff5ac');
  if(r>=4){b(x+1,v-3,2,2,'#ffde98');b(x+3,v-1,1,1,'#fff4c2')}
 }
 function leaves(x,y,k,palette){
  // Outline broken into overlapping sprays, with one step of reflected light.
  const [shade,leaf,edge,tip]=palette;
  for(const [u,v,r] of [[-5,1,4],[4,1,5],[0,-1,6]]){
   const a=x+Math.round(u*k),t=y+Math.round(v*k),w=Math.max(1,Math.round(r*k));
   o(a,t,w,Math.ceil(w*.58),shade);o(a-1,t-1,w-1,Math.ceil(w*.49),leaf);
   b(a-w,t,2,2,shade);b(a+1,t-2,Math.max(1,w-2),2,shade);
   b(a-w+1,t-2,w-1,1,edge);b(a-1,t-3,w-2,1,edge);
   b(a+2,t+1,2,1,leaf);b(a-w+2,t-2,2,1,tip)
  }
 }
 function spruce(x,y,h,ink,tip){
  const top=y-h;
  b(x,top,1,h,ink);
  for(let i=0;i<4;i++){
   const r=Math.max(1,Math.round(h*(.066+.033*i)));
   const v=top+Math.round(h*.177*i),bottom=v+Math.round(h*.36);
   p([[x,v],[x+r,bottom],[x,bottom-1],[x-r,bottom]],ink);
   if(tip){l(x-r,bottom-1,x-1,v+2,tip);b(x-r-1,bottom,2,1,ink)}
  }
 }
 return {fern,cap,leaves,spruce}
}

function woodland(d){
 const {b,o,l,sun,W}=d,roll=sceneRoll(914),{fern,cap,leaves,spruce}=grovePlants(d);
 const {abs,round:R,sin,cos}=Math;
 const sky=['#171242','#2e1858','#5b1e63','#92245d','#db445b','#ff884e','#ffc472'];
 for(let j=0;j<sky.length;j++)b(0,j*5,480,64-5*j,sky[j]);
 for(let i=0;i<72;i++){
  const x=roll(480),y=roll(26);
  if(i%3===0)b(x,y,1,1,i%2?W:'#d284bd');
  else b(x,y,3+roll(22),1,sky[1+Math.floor(y/5)])
 }
 const moon=306;
 sun(moon,13,10);
 b(277,18,22,1,'#ff936d');b(312,20,18,1,'#f98271');
 // Place whole fir silhouettes in three receding bands, with a saddle
 // below the moon. Dark shapes behind the meter keep its rim legible.
 for(let j=0;j<3;j++){
  const hue=['#452b60','#233759','#0c263e'][j];
  const ridge=x=>R(23+j*9+3*sin(x*.051+2*j)+3*cos(x*.023)+Math.max(0,12-abs(x-moon)*.53));
  for(let x=0;x<480;x++){
   const top=ridge(x);
   b(x,top,1,55-top,hue)
  }
  for(let x=-4;x<488;){
   const h=9+roll(12+5*j),y=ridge(x)+4;
   spruce(x,y,Math.min(h,Math.max(6,R(y-30+abs(x-moon)*.57))),hue,j===2&&x>285?'#123844':null);
   x+=4+j*2+roll(5)
  }
 }
 for(let i=0;i<45;i++){
  const x=i*11,y=41+roll(8);
  o(x,y,13,5,'#145048');o(x+2,y+2,15,6,'#073739');
  if(x>145&&x<291)continue;
  leaves(x,y-2,.82,['#073739','#114938','#1a643f','#33783e'])
 }
 b(0,46,480,15,'#194532');b(0,50,480,8,'#325838');
 for(let j=0;j<137;j++){
  const x=roll(480),y=46+roll(7);
  b(x,y,2+roll(9),1,j%3?'#123f36':'#558935')
 }
 // The forest track crosses the strip. A darker cut edge under the turf
 // keeps the sprites planted without repeating a row of rectangular blocks.
 b(0,54,480,10,'#331d27');b(0,54,480,5,'#85442b');
 for(let x=0;x<480;){
  const w=4+roll(15),y=57+roll(3);
  b(x,y,w,3,'#5e3028');b(x+2,y,3+roll(4),1,'#9a5234');
  b(x+3,y+2,roll(6),2,'#462631');b(x+w-1,y,1,3,'#452231');x+=w
 }
 for(let x=-1;x<480;){
  const w=6+roll(16),y=53+roll(2),h=roll(3);
  b(x,y,w,3+h,'#514126');b(x,y,w,h+2,'#659432');b(x,y,w,1,'#b3cd48');
  b(x+2,y,w*.41,1,'#efd781');b(x+1,y+h+2,2,2,'#47472a');
  if(x>135&&x<289){b(x,54,w,2,'#c7813b');b(x,54,w,1,'#fed261')}
  x+=w
 }
 for(let x=0;x<480;){
  const y=52+roll(5);
  if(x<147||x>290)fern(x,y,3+roll(5),roll(2));
  x+=4+roll(11)
 }
 for(const [x,y,r] of [[61,52,4],[70,54,2],[139,53,3],[300,54,2],[318,51,4],[325,53,2],[367,54,3],[451,51,3]])cap(x,y,r);
 for(let j=0;j<24;j++){
  const x=j%2?roll(141):291+roll(189),v=46+roll(6);
  l(x,v,x+1,v+4,'#88b241');b(x-1,v-1,3,2,j%3?'#be4e99':'#ffd767');b(x,v-2,1,1,'#ffcccc')
 }
}

// The trunk flares into separate roots. Follow the curves of the fork
// around the hollow with long bark ridges and little seams of warm light.
function oakBower(f,short=false){
 const d=ribbonTools(short?92:144,64),{c,g,b,o,p,l,path,G,Y,W}=d,{leaves,fern,cap}=grovePlants(d);
 const line='#211328',umber='#422033',bark='#6b302b',wood='#9b4629',amber='#d27232';
 const moss=['#092f32','#10603d','#459130','#a5bc3e'],canopy=['#062534','#074337','#0e6945','#19924a'];
 const {sin,cos,round:R,PI}=Math,t=f*PI/12;
 // A fork over the path, rising in two different directions.
 p([[5,0],[21,0],[29,10],[39,10],[53,4],[59,0],[72,0],[58,13],[73,12],[90,8],[100,0],[113,0],[101,9],[114,8],[132,0],[141,0],[116,12],[87,16],[68,21],[44,19],[32,22],[24,32],[8,32]],line);
 p([[9,0],[20,0],[28,12],[39,12],[53,6],[59,0],[69,0],[54,14],[71,14],[92,9],[106,0],[110,0],[99,10],[113,10],[128,3],[117,10],[85,15],[67,19],[45,17],[32,20],[21,30]],umber);
 p([[14,0],[20,0],[28,13],[38,14],[48,10],[63,1],[54,11],[47,14],[62,16],[80,13],[61,18],[43,16],[33,18],[23,26]],bark);
 path([[19,17],[31,16],[42,14],[53,8],[57,7]],wood,2);
 path([[24,25],[31,20],[40,18],[64,20],[85,15]],wood);
 path([[36,19],[42,19],[51,20]],amber);
 path([[52,15],[66,16],[93,10],[103,4]],bark,2);
 path([[63,17],[72,16],[84,13]],wood);
 path([[93,13],[109,11],[123,6]],wood);
 // Root silhouette and light-facing bark.
 p([[0,1],[14,0],[25,12],[35,17],[29,27],[27,35],[30,43],[38,49],[48,50],[52,55],[33,55],[39,59],[24,59],[14,55],[0,58]],line);
 p([[0,0],[15,0],[22,12],[31,17],[26,29],[25,35],[28,44],[37,50],[46,51],[49,54],[28,53],[36,58],[24,57],[14,53],[0,56]],umber);
 p([[0,0],[13,0],[20,12],[28,17],[23,28],[23,38],[28,46],[41,53],[33,53],[20,47],[16,41],[16,35],[10,28],[6,47],[0,53]],bark);
 p([[2,5],[7,11],[6,21],[9,32],[5,43],[0,46],[4,35],[2,25]],umber);
 p([[9,42],[8,36],[12,30],[19,33],[19,41],[26,52],[34,57],[24,55],[16,49],[12,42],[6,53],[0,54]],bark);
 p([[24,15],[30,18],[25,26],[24,37],[28,44],[22,39],[20,27]],wood);
 path([[11,7],[13,15],[18,19],[19,25],[21,33],[24,41],[33,49],[40,51],[45,51]],wood,2);
 path([[17,39],[20,47],[25,52],[32,56]],wood,2);
 path([[7,43],[6,48],[0,52]],wood,2);
 path([[26,22],[24,27],[24,36],[27,43]],amber);
 path([[30,47],[36,51],[44,52]],amber);
 path([[18,44],[21,49],[25,53]],amber);
 path([[10,13],[9,20],[11,27],[9,40],[11,45],[8,52]],umber,2);
 path([[1,21],[3,28],[3,35],[0,41]],line);
 path([[15,16],[19,21],[20,24]],line);
 path([[12,42],[15,47],[16,51]],line);
 path([[20,14],[22,18],[28,16]],wood);
 // Grain bends around the knothole. The smaller ridges follow the roots.
 path([[18,11],[22,14],[24,17],[22,23]],bark);
 path([[24,17],[32,14],[39,14]],amber);
 path([[23,23],[27,19],[34,17],[41,17]],umber);
 path([[4,13],[6,17],[5,25],[4,27]],wood);
 path([[1,38],[4,35],[5,29],[6,27]],wood);
 path([[9,48],[12,44],[12,41]],amber);
 path([[21,37],[22,42],[29,49],[35,53]],bark);
 path([[26,46],[30,49],[34,50]],amber);
 for(const [x,y] of [[7,14],[13,17],[22,29],[23,34],[25,43],[16,46],[25,51],[8,45]])b(x,y,1,2,amber);
 // The first sound draws the owl up to the rim. It ducks at the next cut.
 o(13,30,8,11,umber);o(13,29,7,10,wood);o(13,30,6,9,line);
 o(13,29,5,7,'#130f21');b(9,37,7,1,bark);b(11,39,5,1,amber);
 const lift=[0,1,2,2,2,2,2,2,2,1,0,-1,0][f-6]||0;
 const y=29-lift;
 p([[7,y-5],[11,y-3],[15,y-3],[19,y-5],[18,y],[18,35],[13,37],[8,35],[8,y]],umber);
 o(13,34,3,2,wood);b(10,y+2,7,35-y,amber);
 for(const s of [-1,1]){
  path([[13+s*5,y-5],[13+s*4,y-3],[13+s,y-2]],amber);
  path([[13+s*5,y+2],[13+s*4,y+3],[13+s*4,34],[13+s*3,35]],wood);
  b(13+s*4,y+3,1,1,amber);
  b(13+s*2,33,1,1,'#ffcf75');b(13+s,34,1,1,'#ffcf75')
 }
 b(13,35,1,1,'#ffcf75');
 for(const u of [10,16]){
  o(u,y,2,3,'#ef9b45');o(u,y,2,2,'#ffe49f');
  if(f===17)b(u-1,y,3,1,line);
  else {
   const z=u+(lift===2?0:-1);
   b(z,y-1,2,3,line);b(z,y-1,1,1,W)
  }
  b(u===10?10:15,36,2,1,G)
 }
 b(12,y+1,3,2,umber);b(13,y+3,1,1,umber);
 b(12,y+1,3,1,G);b(13,y+2,1,1,Y);
 // Branches bear clusters of leaves and a trailing vine.
 for(const [u,v,r] of [[5,7,1.3],[18,4,1.6],[31,5,1.4],[49,1,1.3],[68,5,1.25],[86,0,1.25],[102,3,.96],[115,1,1.3],[132,1,1.1]])leaves(u,v,r,canopy);
 for(const [u,v,r] of [[0,10,1.1],[15,8,.9],[33,9,.93],[44,10,.72],[57,3,1.1],[79,9,.93],[95,6,.82],[114,5,.72],[132,1,.8]])leaves(u,v,r,moss);
 for(const [u,v,n] of [[5,10,9],[36,18,8],[43,18,4],[74,15,6],[105,10,5],[136,3,9]]){
  const x=u+R(sin(t+u)*.65);
  l(u,v,x,v+n,'#16553a');
  for(let j=1;j<=n;j+=3){
   const a=j%2?1:-1,y=v+j;
   b(x+(a>0?0:-2),y,3,2,'#287b36');b(x+a,y,1,1,'#87b838')
  }
 }
 leaves(3,51,.95,canopy);fern(7,56,7,true);fern(41,55,7);
 cap(31,53,3);cap(36,54,2);fern(23,58,4,true);
 if(short){
  // A rising shoot at the tip instead of cutting a long bough in half.
  for(let y=0;y<22;y++)g.clearRect(89-y,y,24,1);
  path([[67,14],[74,11],[81,1]],line,3);
  path([[66,14],[74,11],[80,3]],wood);
  leaves(76,5,1,canopy);leaves(82,3,.82,moss);leaves(68,10,.78,canopy);
  fern(64,55,6,true)
 }
 // Pendants are suspended from the lower edge of the bough.
 function lantern(x,y,hook,large){
  const phase=t+x,glow=.5+.3*sin(phase)+.2*sin(3*phase+1);
  const r=large?5:3,h=large?6:4;
  b(x,hook,1,y-h-hook,'#351e32');b(x-1,hook-1,3,2,wood);b(x,hook,1,1,G);
  for(const [w,a] of [[r+10,9],[r+6,15],[r+3,24]])
   o(x,y,w,w,'#ffa329'+(a+R(12*glow)).toString(16).padStart(2,'0'));
  p([[x,y-h-3],[x+r+1,y-h+1],[x+r,y+h-1],[x,y+h+2],[x-r,y+h-1],[x-r-1,y-h+1]],line);
  o(x,y,r,h,'#9b3521');o(x,y,r-1,h-1,'#f36423');
  b(x-1,y-h+1,3,2*h-1,glow>.52?W:Y);b(x-r+1,y-2,1,4,G);b(x+r-1,y-2,1,4,G);
  b(x-r-1,y-h,2*r+3,2,umber);b(x-r,y-h,2*r,1,G);b(x-1,y-h-2,3,2,G);
  b(x-r+1,y+h-1,r*2-1,2,bark);b(x-r+1,y+h-1,2*r-1,1,G);
  b(x,y+h+1,1,3,'#ff8630');b(x-1,y+h+3,3,2,'#aa282b');b(x-1,y+h+3,1,2,'#ff562a')
 }
 const lamps=short?[[46,24,16,true]]:[[51,34,18,true],[92,21,12,false],[123,16,6,false]];
 for(const [x,y,hook,large] of lamps){
  lantern(x,y,hook,large);
  const a=t+x,u=x+R(11*cos(a)),v=y+R(5*sin(a*2));
  b(u,v,1,1,Y);if((f+x)%3)b(u-1,v-1,1,1,W)
 }
 return c
}

// Two native pixel layouts. The slim cabin is lower, with a single
// storey tucked under the moon and fewer panes at the same pixel pitch.
function woodcutterCabin(f,small){
 const d=ribbonTools(small?56:112,64),{c,b,p,o,cut,G,W,Y}=d;
 const {fern,cap,leaves,spruce}=grovePlants(d);
 const {sin,cos,PI,round:R}=Math,t=f*PI/12;
 const soot='#25182b',dark='#462132',wall='#80372b',light='#b6562c',rim='#f29438';
 const fir=['#09232e','#104335','#227043','#5b9744'];
 const peak=small?29:44,top=small?28:14,r=small?11:19,span=small?12:28;
 const eave=top+r-1,left=peak-r+4,right=peak+r-4,end=right+span;
 const chimney=peak+span+(small?4:5),capY=top-(small?4:6);
 const glow=.5+.3*cos(t+.4)+.2*sin(3*t);
 for(const [x,h] of (small?[[53,28],[48,26]]:[[103,46],[96,33],[81,38],[15,21],[5,18]]))
  spruce(x,49,h,'#0b2834','#205146');
 // The lower rail recedes behind the porch. Separate posts frame the trail.
 if(!small){
  for(let j=0;j<2;j++){
   const x=1+16*j;
   b(x,42,18,3,soot);b(x,42,18,1,'#9a5532');b(x,45,18,1,wall);
   b(x+3,39,4,12,soot);b(x+4,40,2,10,'#79382d');b(x+3,39,4,1,'#d59143')
  }
  leaves(12,49,.93,fir);fern(17,52,7)
 }
 // A shallow flight of steps meets the footpath and tufts of grass.
 o(peak+span/2,51,r+span/2+1,3,'#182730');
 p([[peak-4,49],[peak+4,49],[peak+13,55],[peak+7,57],[peak-9,58],[peak-10,55]],'#805433');
 b(peak-8,54,16,1,'#ce8c45');b(peak,56,8,1,'#dda452');b(peak-6,57,5,1,'#ac7537');
 for(const s of [-1,1])fern(peak+s*11,56,4,true);
 // The same wind carries three wisps of different ages away from the roof.
 // Fade the fragments at both ends so a new one never pops into the loop.
 for(const delay of [0,7,16]){
  const q=((f+delay)%24)/24;
  const u=chimney-R((small?9:16)*q+q*3*sin(t-q*5)),v=capY-1-R((capY-4)*q);
  const col='#eed2e1'+R((1-q)*Math.min(1,q*6)*172).toString(16).padStart(2,'0');
  o(u,v,1+R(q*2),1+R(q),col);b(u+1,v-1,2,1,col)
 }
 const half=small?2:3;
 b(chimney-half,capY,2*half+1,12,soot);b(chimney-half+1,capY,2*half-1,11,'#923d37');
 for(let y=capY+2;y<capY+11;y+=3){
  b(chimney-half+1,y,2*half-1,1,dark);b(chimney-half+1,y+1,half,1,light)
 }
 b(chimney-half-1,capY,half*2+3,3,soot);b(chimney-half,capY,half*2+1,1,rim);b(chimney-half,capY+1,half*2+1,1,light);
 // A solid gable and a darker side wall with exposed beams and sill.
 b(left-2,eave-4,end-left+4,55-eave,soot);
 b(left,eave-3,right-left,53-eave,wall);b(right,eave-2,span,51-eave,dark);
 for(let y=eave+1;y<50;y+=3){
  b(left,y,right-left,1,light);b(right,y,span,1,wall);
  b(left-1,y,3,2,dark);b(right-2,y,3,2,dark);b(end-2,y,2,2,wall)
 }
 p([[left,eave+2],[peak,top+1],[right,eave+2]],wall);
 for(let i=0;i<(small?3:6);i++){
  const y=top+4+i*3,w=y-top-2;
  b(peak-w,y,w*2,1,i%2?light:'#954125')
 }
 for(const x of [left,right-1,end-1]){
  b(x-1,eave,3,51-eave,soot);b(x,eave,1,49-eave,light)
 }
 b(left,eave,right-left,3,dark);b(left,eave+1,right-left,1,light);
 // Staggered teal shingles. Keep the ridge and both outer slopes straight.
 const roof=['#113344','#155056','#1a7466','#2f9581','#5bb495'];
 for(let j=0;j<r;j++){
  const y=top+j,x=peak+j;
  b(x,y,span+1,1,roof[1]);
  for(let i=0;i<span;i++){
   const u=i-j%4+2*(Math.floor(j/4)%2);
   const k=(u+8)%6,row=j%4;
   const n=row===3||k===0?0:row===0?3:k===1?2:1;
   b(x+i,y,1,1,roof[n+((u%13===3||u%7===2)&&n>0?1:0)])
  }
  b(x+span,y,2,1,soot);b(x+span-1,y,1,1,'#356554')
 }
 b(peak,top-1,span+1,2,soot);b(peak,top-1,span+1,1,'#6cc49b');
 b(peak+r-1,eave,span+4,4,soot);b(peak+r-1,eave,span+3,1,'#52a685');b(peak+r,eave+2,span+1,1,light);
 for(const s of [-1,1]){
  for(let i=0;i<=r+2;i++){
   const x=peak+s*i,y=top+Math.min(i,r-1);
   b(x,y-2,1,6,soot);b(x,y-1,1,3,s<0?'#b4522b':'#8e4226');b(x,y-1,1,1,s<0?'#ffd06e':rim)
  }
  b(peak+s*(r+1)-1,eave-1,3,3,light);b(peak+s*(r+1)-1,eave-2,3,1,Y)
 }
 function pane(x,y,w,h){
  const tint=glow>.65?'#fff0a1':'#ffe283';
  b(x-w-1,y-h-1,2*w+3,2*h+4,soot);b(x-w,y-h,2*w+1,2*h+1,'#ff9337');
  b(x-w,y-h+1,w*2,2*h-1,tint);
  b(x-w,y-h,1,2*h+1,'#e16c2a');b(x,y-h,1,2*h+1,dark);
  b(x-w,y,w*2+1,1,dark);b(x-w-1,y+h+2,w*2+3,1,rim);
  o(x,y,w+4,h+4,glow>.48?'#ff9c311b':'#ff821210')
 }
 const doorY=small?42:36,w=small?3:5;
 cut(peak-w-1,doorY-2,w*2+3,53-doorY,soot,2);cut(peak-w,doorY-1,w*2+1,51-doorY,'#99402a',2);
 for(let j=1;j<w*2;j+=3)b(peak-w+j,doorY+1,1,49-doorY,dark);
 b(peak+w-2,47,2,1,Y);b(peak-2,doorY+1,5,small?2:4,G);b(peak-1,doorY+1,2,small?1:3,Y);
 b(peak-w-2,50,w*2+5,2,soot);b(peak-w-1,50,w*2+3,1,rim);
 b(peak-w-2,52,w*2+5,1,'#b57140');
 if(small){
  pane(peak,36,2,2);pane(right+6,45,3,2)
 }else{
  for(const x of [peak-11,peak+11,right+9,right+20])pane(x,42,3,4);
  o(peak,26,6,6,soot);o(peak,26,5,5,rim);o(peak,26,4,4,wall);o(peak,26,3,3,glow>.5?Y:'#ffbe54');
  b(peak-4,26,9,1,dark);b(peak,22,1,9,dark);b(peak-2,24,2,1,W);
  b(peak-7,32,15,2,soot);b(peak-6,32,13,1,rim);
  // A cut-log stack beside the shed, with lighter heartwood on each end.
  const logs=[[88,48],[96,48],[104,48],[92,41],[100,41],[96,34]];
  for(const [x,y] of logs){
   b(x-7,y-4,8,9,soot);b(x-6,y-3,7,6,wall);b(x-6,y-3,7,1,light)
  }
  for(const [x,y] of logs){
   o(x,y,4,4,soot);o(x,y,3,3,'#be6a33');o(x,y,2,2,'#78362b');b(x-1,y-2,3,1,'#ed9e41');b(x,y,1,1,G)
  }
  leaves(105,53,.7,fir);fern(85,54,6,true);cap(76,54,3);
  fern(29,55,5,true);cap(20,53,3);cap(25,54,2)
 }
 fern(end,55,5);fern(left-2,53,5);
 return c
}
