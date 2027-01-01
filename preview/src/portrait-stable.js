// The open stall frames a second, much smaller landscape. The nest and
// parent occupy the lightest band of straw, with a dark foreground sill.
function stablePortrait(d){
 const {b,p,o,l,cut,path,star,glint,sky,pine,lantern,glow,t,f,smooth,I,G,Y,W,C,K,P,S,A}=d;
 const {round:R,sin,cos,PI}=Math,roll=sceneRoll(4813);
 sky(49,1,38,26,12);
 // A four-sail mill beyond the orchard.
 for(let j=0;j<3;j++){
  const base=35+9*j,ink=['#775476','#514572','#273c58'][j];
  for(let i=-2;i<10;i++){
   const x=i*13,y=base+roll(7);
   p([[x-20,69],[x-17,y+6],[x,y],[x+5,y+1],[x+27,69]],ink);
   if(j===2)pine(x,y+7,11+roll(7),ink,'#515575')
  }
  if(j===0){
   p([[63,49],[66,31],[73,31],[76,49]],'#593751');b(68,37,3,4,Y);b(69,37,1,4,C);
   p([[63,32],[69,25],[76,32]],'#932e45');l(63,32,68,26,P);
   for(let i=0;i<4;i++){
    const a=PI/8+PI*i/2+t/4,z=(r,s)=>[69+r*cos(a)-s*sin(a),31+r*sin(a)+s*cos(a)];
    l(69,31,...z(13,0),'#5b304b',2);p([z(5,0),z(14,0),z(14,3),z(5,2)],'#c1624d');l(...z(5,0),...z(13,0),Y)
   }
   o(69,31,2,2,S);b(69,30,1,2,Y)
  }
 }
 b(0,56,160,56,'#1f3e3b');
 for(let j=0;j<75;j++){
  const x=roll(105),y=53+roll(12);
  o(x,y,2+roll(7),2+roll(4),['#163945','#226055','#518245'][roll(3)]);
  b(x-2,y-2,3,1,'#93ac4c')
 }
 for(const x of [3,21,48,77,99]){
  b(x,49,5,22,'#4e2431');b(x+1,48,3,21,'#95452c');b(x,48,5,1,G)
 }
 for(const y of [52,59]){
  b(0,y,108,5,'#331c34');b(0,y,108,3,'#83402e');b(0,y,108,1,'#f9a84a');
  for(let x=7;x<106;x+=13)b(x,y+1,7,1,'#bc632e')
 }
 // Tongue-and-groove wall, a split stable door, iron straps and brass studs.
 for(let i=0;i<6;i++){
  const u=92+i*12;
  b(u,0,12,84,'#2a1525');b(u+1,0,10,81,i%2?'#68263a':'#562138');
  b(u+2,0,1,81,'#913f36');b(u+9,0,1,80,'#401a2c');
  for(let j=0;j<6;j++)b(u+2+roll(7),roll(63),1,3+roll(16),j%2?'#8a382e':'#431929')
 }
 function beam(x,y,u,v,n=7){
  l(x,y,u,v,'#241427',n+2);l(x+1,y+1,u+1,v+1,'#693032',n);
  l(x+1,y+1,u+1,v+1,'#ae512d',2);l(x+1,y+1,u+1,v+1,'#df7737')
 }
 beam(89,0,89,72,10);beam(147,0,147,75,11);beam(92,62,151,23);beam(95,39,151,39,6);
 for(const y of [19,45,63])for(const x of [89,147]){
  b(x-1,y,14,5,I);b(x,y,12,3,'#4f3541');b(x+1,y+1,2,1,G);b(x+8,y+1,2,1,'#c47434')
 }
 beam(-2,0,-2,73,10);beam(2,29,30,1);beam(67,0,90,25);beam(0,-3,160,-3,10);
 for(const [x,y] of [[7,31],[84,21],[21,5],[78,4],[97,5],[151,6]]){o(x,y,2,2,I);b(x-1,y-1,2,2,G);b(x,y-1,1,1,W)}
 // The horseshoe and enamel rosette belong to the stall, not the bird.
 for(const x of [108,138]){
  b(x-1,5,2,9,'#2e1727');b(x,5,1,8,G);o(x,13,2,2,C);b(x,12,1,1,Y)
 }
 cut(105,12,37,22,I,3);cut(106,13,35,19,'#ac5729',2);cut(107,14,33,16,Y,2);
 cut(108,15,31,14,'#592439',2);cut(109,16,29,12,'#752e29',2);
 for(const s of [-1,1]){
  path([[123+s*6,17],[123+s*6,22],[123+s*3,25],[123,25]],'#301628',4);
  path([[123+s*6,17],[123+s*6,22],[123+s*3,25],[123,25]],G,2);
  b(123+s*6,17,2,2,W);b(123+s*11,20,2,2,Y)
 }
 d.gem(124,21,3,A);glint(122,18,16);
 lantern(18,27,7);lantern(89,24,6);
 // Ivy softens the opening. Only the hanging leaves move.
 for(const x of [0,9,17,28,45,63,73,80,97,148,156]){
  for(let j=0;j<4;j++){
   const u=x+roll(9),v=roll(7)+(j===3?R(sin(t+x)):0);
   p([[u-6,v],[u+3,v-4],[u+5,v+2],[u-2,v+6]],'#123637');
   p([[u-5,v],[u+2,v-3],[u,v+2],[u-2,v+5]],'#32733e');l(u-4,v,u,v-2,'#84aa42')
  }
 }
 b(0,70,160,42,'#492436');
 for(let i=0;i<4;i++){
  const y=70+i*10;b(0,y,160,9,i%2?'#74372b':'#80382c');b(0,y,160,1,'#9b522d');
  for(let j=0;j<16;j++)b(roll(160),y+1+roll(7),3+roll(11),1,j%3?'#5e2732':'#b86730')
 }
 o(79,88,83,17,'#8d4123');o(77,85,72,14,'#b56429');
 for(let i=0;i<117;i++){
  const x=roll(159),y=73+roll(32);
  l(x,y,x+3+roll(8),y+roll(4)-2,['#df8030','#733127','#ac5323','#e69c3c'][roll(4)])
 }
 o(112,96,32,4,'#442131');o(49,93,39,7,'#49202b');
 const bow=smooth(2,10)-smooth(13,21),rise=smooth(3,10)-smooth(14,21);
 stableParent(d,bow);
 // A woven basket with two speckled eggs and a chick in its shell.
 o(48,85,37,11,'#351625');o(48,83,36,11,'#763021');o(48,81,34,8,'#48202b');
 for(let i=0;i<34;i++){
  const a=i*PI/33,x=48+34*cos(a),y=83-10*sin(a);
  l(x-5,y-3-roll(4),x+2,y+2,i%3?G:C,2);l(x,y-4,x+4,y,Y)
 }
 function egg(x,y){
  for(const [r,ink]of [[12,'#351930'],[11,'#b95832'],[10,'#ffb751'],[8,'#ffdd86']]){
   const a=x-(12-r)*.6,v=y-Math.floor((12-r)*.7);
   o(a,v,r,r,ink);o(a,v-r*.47,r*.83,r*1.03,ink)
  }
  o(x-5,y-9,3,4,W);b(x-7,y-10,2,2,'#fff');
  for(const [u,v,r]of [[2,-11,2],[6,-4,2],[-3,1,2],[2,4,1],[-7,-1,1]])o(x+u,y+v,r,r,'#dc8037')
 }
 egg(29,77);egg(46,72);
 const head=R(62-8*rise+sin(2*t)*(1-rise));
 glow(61,head,16);
 stableChick(d,62+R(2*rise),head,rise);
 p([[51,77],[56,81],[60,76],[64,80],[69,76],[73,80],[71,88],[53,88]],'#ffdd83');
 path([[51,77],[56,81],[60,76],[64,80],[69,76],[73,80]],W,2);
 for(let i=0;i<39;i++){
  const a=PI*i/38,x=47+35*cos(a),v=83+9*sin(a);
  l(x-4,v-1,x+2,v-5,'#612319',3);l(x-3,v-1,x+2,v-5,i%3?'#df7123':'#a9491d',2);
  l(x-2,v-2,x+4,v-5,i%2?'#ffb83d':Y);
  if(i%3===1)l(x-1,v+1,x+4,v-1,'#eb8d2a')
 }
 if(f>=11&&f<21){
  const x=73+R(2*sin(t*2)),v=38-(f-11)*2;
  if(f<19){
   p([[x-5,v-2],[x-3,v-4],[x,v-2],[x+3,v-4],[x+5,v-2],[x+5,v],[x,v+5],[x-5,v]],'#842440');
   p([[x-4,v-2],[x-2,v-3],[x,v-1],[x+2,v-3],[x+4,v-2],[x+4,v],[x,v+4],[x-4,v]],K);b(x-3,v-2,2,1,W)
  }else star(x,v,W,2)
 }
 for(const [x,y] of [[1,90],[9,98],[18,111],[45,115],[85,114],[122,110],[145,107],[155,98],[159,78]]){
  for(let j=0;j<7;j++){
   const u=x+roll(14)-7,v=y-roll(8);
   p([[x-5,y+5],[u-5,v-4],[u+1,v-1],[x+6,y+7]],j%2?'#0d3434':'#13533e');
   l(u-4,v-4,u+1,v,j%2?'#529340':'#79aa43');
  }
  if(x%3===0){o(x,y-5,3,3,'#ab3043');star(x,y-6,P,3);b(x-1,y-7,2,2,Y)}
 }
 for(let i=0;i<12;i++)glint(roll(148)+6,21+roll(78),i*4.3,Y,2)
}

// The two birds share the warm feather ramp of the racing portrait.
// Each row is one row of the 160 x 112 stage. Neither face is resampled.
const stableInk={
 i:'#251526',d:'#56222a',s:'#8b3825',r:'#bc5827',h:'#ed882d',
 g:'#ffb335',y:'#ffda65',l:'#fff09c',w:'#fffbda',
 e:'#1c1123',t:'#383254',a:'#80b5c2','*':'#fffefa',
 q:'#49334a',v:'#80637a',m:'#be9291',n:'#f7c898'
};
function stableStamp(d,x,y,rows,mirrorWidth=0){
 for(let j=0;j<rows.length;j++){
  const row=rows[j];
  for(let k=0;k<row.length;){
   const start=k,key=row[k++];
   while(row[k]===key)k++;
   if(key!=='.')d.b(x+(mirrorWidth?mirrorWidth-k:start),y+j,k-start,1,stableInk[key])
  }
 }
}

// The small bird faces three-quarters toward the parent. The far eye
// is narrower and the hooked tip overlaps the chin, never the other bill.
const hatchling=[
 '...........iiiiiiiii',
 '.........iiggylllyyyii',
 '.......iigyllwwwwlllyyi',
 '......ihgyllwwlllllllyyi',
 '.....ihgyyyllllllyyyyllyi',
 '.....ighyygggyyyyyyggylyi',
 '....ihgyyllyyyllyyyyyllyyi',
 '....iggyyllllyyllllyylllyi',
 '...irggylllllyyllllllyllyi',
 '...ihgyyllllyyyllyyyylllyi',
 '..ihhgyylllyyyyllyyllllgyi',
 '.ihgygllyyyyyylllyylllyghi',
 '..iihgyygyyylylllyylyyyghsi',
 '..irhgyyyyyyyyylyyylgyygii',
 '.irhhgyylyyyyyylllyyyghri',
 '..iighgyyyyllylyyyygghsi',
 '....iihggggyyyyyygghhsi',
 '......irrhgggyyggghhdi',
 '........idrrhhhhhrdi',
 '..........iiddddi'
];
const chickCrest=[
 '.......iiiiiiii',
 '....iiirhgggyygii',
 '...idshrrrghyylyyi',
 '..idiidiiidhgyyllyi',
 '.........iiihgyyllyi',
 '...iiiiiii.isggyyyggi',
 '.iihgyyygiiiihrggygyi',
 'idrrhhhhgghihggyggyygi',
 'iiiiiidshygghgyyylllyygii',
 '..iiiiiiihygyllyylllllly',
 '.isrhhggghgyyyllyyyll',
 '.iiiiishgyyyggg',
 '......isgyyg'
];
const chickBill=[
 '...ddd',
 '..dnygs',
 '.dhhggri',
 'drrhhgri',
 '.dsshrdi',
 '..drrdi',
 '....di'
];
const chickEye=['.ieee.','i**eee','i**eee','iteeee','itette','.etaae','..eee.'];
const chickFarEye=['.ee.','e**e','e*ee','eeee','etta','.ee.'];
// Three drawn poses keep the pinions attached as the chick reaches up.
const chickWingHigh=[
 'ii',
 'iyii',
 'ilwlii',
 'ihylllii',
 '.iryyllyi',
 '..ishyylgi',
 '.irgghgyygi',
 '..isggyyylli',
 '...irhgyyygi',
 '...ishygggri',
 '....irdhhrsi',
 '.....iidddi'
];
const chickWingRest=[
 '....iiiiiii',
 '..iigylllyyi',
 '.igyyllwwlyi',
 '.iggyyllyygi',
 'ihhghgyyggi',
 'isrhggggri',
 '..irhhgri',
 '..isrrsi',
 '....iii'
];
const chickWingTip=[
 'iii',
 'iylii',
 'igylwii',
 'ihgylllii',
 '.ishgyllyi',
 '..ihhgyllli',
 '.irggyyllyi',
 '..ishgyyygi',
 '....irhgghr',
 '.....isrhrs',
 '.......idi'
];
function stableChick(d,x,y,rise){
 const {p,o,l,b,f,t}=d,{round:R,sin}=Math;
 const {i,s,r,h,g,y:gold,l:light}=stableInk;
 const flap=rise*(.5+.5*sin(3*t+.45)),shoulder=R(73-rise*4);
 const wings=flap>.68?chickWingHigh:flap>.2?chickWingTip:chickWingRest;
 const top=shoulder-R(flap*6)-3;
 const farX=68+R(rise);
 stableStamp(d,farX,top+1,wings,12);
 o(62,75,11,12,i);o(62,75,10,11,h);
 o(64,73,8,10,g);o(65,72,6,9,gold);o(66,73,5,7,light);
 // The tips of the ruff stay above the rim, even at full extension.
 const chin=y+8;
 p([[x-8,chin-4],[x+5,chin-4],[71,72],[66,75],[56,76],[54,69]],h);
 p([[x-6,chin-3],[x+4,chin-3],[70,71],[67,73],[63,72],[59,76],[56,71]],g);
 p([[x-4,chin-1],[x+5,chin-1],[69,71],[67,69],[64,75],[63,72],[60,74],[61,70],[58,72]],gold);
 l(67,chin+2,65,71,light,2);
 b(58,73,2,2,gold);b(64,75,2,2,light);b(70,72,1,2,h);
 l(54,74,56,77,r);b(53,76,1,2,s);
 stableStamp(d,49-R(rise*2),top,wings);
 const a=x-13,v=y-9;
 stableStamp(d,a,v,hatchling);
 stableStamp(d,a-4,v-9-R(rise),chickCrest);
 const blink=f===11||f===12;
 stableStamp(d,a+8+R(rise*.72),v+6-R(rise*.6),blink?['......','......','.dddi.','dd...i']:chickEye);
 stableStamp(d,a+20,v+5-R(rise*.6),blink?['....','....','.dd.','d..i']:chickFarEye);
 stableStamp(d,a+14,v+11-R(rise),chickBill)
}

// Amber hook, a pale brow and three distinct ranks of swept-back feathers.
const stableHen=[
 '....................iiiiiiiii',
 '.................iiigyyghhrsdi',
 '..............iiigyyllghsiii',
 '...........iiigyylllgggghiiiiii',
 '.........iiylllllllyyyggghhrrssi',
 '.......iillwwwwlllyygggghhssdii',
 '.....iilllllyyyyyggghhrrrriii',
 '....iyyllggggggyyllyyggghhhriii',
 '..iihryylyyygggggyyygghhhrrrssdi',
 '.ihyshggyyllllyyygghhrrsdiiddiii',
 'ihghrhgyyyyyyygghhhrsdii',
 'ighssrhggghhhhgggghhrssii',
 'ihsddssrggggyyghhrrhhsii',
 'irdidssrrrhhhhhrrssirhrsi.iii',
 'isi.iiiiidssrrghhrsi.issdi',
 'ii.........idrrhrrssi..iii'
];
const stableHenBow=[
 '......................iiiii',
 '...................iiiyggrsi',
 '.................iigyylhsii',
 '...............iigglyhhi...ii',
 '............iiigyyygghhiiirrsii',
 '..........iiylllllyygggghhhdii',
 '........iillwwwllyyggghhrsi',
 '......iillllyyyyggghhrrsiiii',
 '.....iyyllggggggyyylllyyygghhii',
 '....iyyyyyygggggyyyggghhrsssddi',
 '...ihsyylyyyyygggghhrrdi...iii',
 '..ihhrgyyllyyygghhhhrrsii',
 '.ihghrgyyyyygghrrrhhhhhrrsii',
 '.ighssrhgghhrrssdiiishhrrssdi',
 'ihhdsrrssrdsddi.....iiiidssdi',
 'irsidssddii.............iiii',
 'isi.iiii',
 'ii'
];
function stableHead(d,x,y,bow){
 const low=bow>.53;
 stableStamp(d,x,y,low?stableHenBow:stableHen);
 const eye=bow>.92?['......','.ddd.','di..d']:['.ddd.','deeed','e**ee','eette','.eae.'];
 stableStamp(d,x+(low?9:8),y+(low?8:7),eye)
}

const stableTail=[
 '...........iiiiiii',
 '.........iiggghrsdii',
 '.......iiyllgghrrssdi',
 '......iyllygriiiiiidi',
 '.....iyllyhri..iiiii',
 '....iglyghsiiiggyghhssii',
 '...ihyyghsiiiyllygghrrssii',
 '...iggyhsgiiyllyhrrdiiiiddi',
 '..ihgyghrhgyllyhrsii....iii',
 '..iggygshglygghsdii',
 '.ihgyhrhgyyghsdi..iiiiii',
 '.igyghrgyghrrsiiigyggghhssii',
 'ihyyghgyyghhhgiylllyyggggrrssi',
 'igygghyyhhggyllyyggghhrrrsssddi',
 'igggggghhggygyhhrrrssiiiiiiiiddi',
 'iyyyggghhhghhrrssdiii........iid',
 'gyyhgggghhrrssdi..............i',
 'gghhggghhhssriiiiiiiii',
 'hhggghhrrhhggyyyygghhrsiii',
 'hhgrrrsrhgggghhrrrrrssdddii',
 'grrrssrhhhrrrsssddiiiiiiiidi',
 'rrhhrhhhrssddiii..........ii',
 'hrrrssssiii',
 'ssssiiii'
];
const stableWing=[
 '........iiiiiiiiii',
 '.....iiiylllyyyyggii',
 '...iigyllwwwwllyyggghii',
 '..ihgyyylllyyygggghhghghii',
 '.ihyyylllyyygghhgyyyllyyggiiii',
 '.igylllyyyghhrhgyyygyyyyggghssi',
 'ihlylyyyggghhgyyggghhhhhrriii',
 'ihyyyyggghhgyggghrrrssssii',
 '.ihygggghhggghrhhhggggygggghiii',
 '.iggygggghhrrhggggghhhhhhhrrsi',
 '..ihygyghrrhhhhhrrrrrrsssdii',
 '..iigghrrhhrrssshhhggghhhhii',
 '...ishrrhhhggggggghhhhrrssi',
 '...ihrshhghhhhhhhrrrssddi',
 '....isrhhhhrrrssrrhhhhriii',
 '.....isrrrssrrrhhhhrrssdi',
 '......idsrrrhhrrrsssdii',
 '........idrrssssdiii',
 '..........iiiiii'
];
const stableFoot=[
 '..........ivvvqi',
 '.........ivmnvqi',
 '........iqvqvqii',
 '....iiiivmvvvqi',
 '..iivvmvvqqqvvqii',
 '.invvqqqiiiiqvvmi',
 'imiqiivvvvmi.iiqi',
 'ii..inqiiiiqi..ii',
 '....ii.....ii'
];

// Grounded talons and hips stay fixed as the chest rises. The neck has
// independent throat and nape curves, opening towards the folded wing.
function stableParent(d,bow){
 const {p,b,l,path,t}=d,{round:R,sin}=Math;
 const {i,q,v,m,s,r,h,g,y:gold,l:light,w}=stableInk;
 const breath=R(sin(2*t)),sway=R(1.5*sin(t));
 for(const [x,y,far] of [[114,94,true],[128,97,false]]){
  const joint=[[x-5,75],[x,83],[x-4,y-4]];
  path(joint,i,6);path(joint.map(([a,z])=>[a+1,z]),q,4);
  l(x+1,84,x-3,y-4,far?q:v,3);
  for(let j=0;j<3;j++){
   b(x-j+1,84+2*j,3,1,far?v:m);b(x-j+1,85+2*j,2,1,q)
  }
  stableStamp(d,x-14,y-5,stableFoot);
  p([[x-10,70],[x+4,70],[x+5,80],[x+2,79],[x,83],[x-4,81]],i);
  p([[x-9,70],[x+2,70],[x+3,78],[x+1,77],[x,81],[x-4,79]],far?s:r);
  l(x-5,74,x-1,79,far?r:h,2);b(x,77,1,2,g)
 }
 stableStamp(d,124,35+sway,stableTail);
 // Anchor the neck to the cheek and upper back through both head poses.
 const x=81-R(9*bow),y=27+R(3*bow+(1-bow)*breath);
 const u=x+15+R(4*bow),a=y+10,j=R(99-5*bow),k=R(52+3*bow);
 p([[u-5,a],[j-6,k],[91,62],[94,70],[100,76],[107,79],[118,79],[132,73],[139,63],[137,56],[129,51],[117,49],[109,50],[104,52],[j+7,k-3],[u+7,a-3]],i);
 p([[u-3,a],[j-4,k],[93,62],[96,69],[101,74],[108,77],[117,77],[131,71],[137,63],[134,56],[128,52],[114,51],[103,55],[j+5,k-2],[u+6,a-1]],s);
 p([[u-3,a],[j-4,k],[93,62],[96,69],[102,74],[112,76],[121,72],[126,58],[110,53],[103,57],[j+4,k],[u+4,a]],r);
 p([[u-3,a],[j-4,k],[93,61],[97,68],[104,73],[112,73],[118,71],[108,62],[112,56],[102,58],[j+3,k],[u+2,a]],h);
 p([[u-3,a],[j-4,k],[93,60],[97,68],[104,71],[111,70],[102,64],[103,61],[107,58],[101,59],[j+1,k],[u+1,a]],g);
 p([[u-2,a+2],[j-3,k],[94,61],[98,67],[105,69],[100,64],[103,65],[99,59],[j-1,k],[u,a+2]],gold);
 path([[u-2,a+4],[j-3,k],[95,61],[98,65]],light,2);
 l(96,58,98,62,w);l(102,59,107,55,gold);b(105,67,2,1,gold);
 // Back coverts tie the fan into the saddle instead of outlining its root.
 p([[123,55],[125,50+sway],[128,48+sway],[126,53],[133,50+sway],[130,56],[134,56],[126,61]],r);
 l(124,53,128,47+sway,g,2);l(126,55,132,51+sway,h,2);
 path([[126,54],[129,51+sway],[132,47+sway]],gold,2);l(129,54,135,50+sway,g,2);
 path([[109,74],[113,75],[122,74],[130,70]],r,2);
 l(100,70,104,72,g);l(112,63,118,67,s,2);
 l(110,73,114,72,h);l(115,75,119,74,r);l(122,74,127,72,s);
 // Golden breeches lap over the tops of the dark greaves.
 p([[118,76],[127,73],[132,71],[131,79],[128,77],[128,81],[124,79],[123,80]],s);
 p([[120,76],[128,73],[131,73],[129,78],[127,76],[126,79],[124,77],[123,79]],r);
 l(123,76,126,75,h);b(125,76,1,2,g);
 l(110,77,112,79,r,2);b(114,78,2,2,h);
 stableStamp(d,107,51+breath,stableWing);
 path([[105,65],[109,69],[113,70]],h);l(111,71,116,72,r);
 b(101,65,2,1,light);b(99,62,1,2,gold);b(98,56,1,2,gold);
 stableHead(d,x,y,bow)
}
