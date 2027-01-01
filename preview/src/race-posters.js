// The same 160 × 112 artwork supplies the guide and the native animation atlas.
// Fixed landmarks identify the course. Two rows of scenery scroll under the runner.
const coursePosters=['bird','bird-coast','bird-forest','bird-random'];
// Focal point in the 480-pixel strip. All crops keep the same landmark in view.
const courseAnchor=[348,119,274,320];
const coursePalette=[
  ['#693047','#683043','#914242','#d5714a','#381d3e','#53223c','#ffb163'],
  ['#ffc571','#cc8054','#e69e5d','#ffdb86','#824458','#754354','#ffe7a0'],
  ['#37714e','#23504a','#3a754c','#85b855','#142e3e','#203944','#a6ce69'],
  ['#473366','#30294a','#5c3c74','#955589','#201938','#211933','#f99680']
 ];
function courseScene(course,d,wide=false){
 const span=d.c.width,scale=span/160;
 const extend=(normal,extra)=>wide?normal.concat(extra):normal;
 const {g,b,p,o,l,path,star,D,A,S,C,G,Y,W,K,H,Q,f,t,sw,trim,lights,sky,moon}=d;
 const {round:rd,sin,cos}=Math;
 function mist(x,y,w,col){
  b(x,y,w,1,col);b(x+4,y-2,w*.57,2,col);b(x+11,y-3,w*.33,1,col);
  b(x+w+4,y,6,1,col);b(x+1,y+2,w*.5,1,col)
 }
 function bands(stops){
  let prev=0;for(const [h,c] of stops){b(0,prev,span,h-prev,c);prev=h}
 }
 function canyon(){
  bands([[7,'#583e7b'],[14,'#8e4f80'],[21,'#ca606e'],[29,'#f27a63'],[45,'#ffaf67'],[77,'#ffcd89']]);
  const sun=wide?2*courseAnchor[0]:57;
  o(sun,30,18,18,'#ff9f60');o(sun,30,16,16,'#ffd379');o(sun,30,13,13,'#fff2b2');
  for(const y of [25,31,35,39])b(sun-19,y,38,1,'#ffb265');
  mist(7+2*sw,13,22,'#ec806c');mist(65+3*sw,16,19,'#ff9e7a');mist(127+sw,7,25,'#de7c8c');
  if(wide)for(let i=0;i<14;i++)mist(172+i*57+sw,7+(i*13)%21,25+i*7%22,i%2?'#ec806c':'#ff9e7a');
  for(let i=0;i<31*scale;i++){let x=(i*41+7)%span,y=(i*17+3)%13;b(x,y,1,1,i%3?'#ffaf80':W)}
  for(let i=0;i<Math.ceil(span/24)+1;i++){
   let x=24*i-12,y=33+(i*17)%14;
   p([[x-24,62],[x-4,y+3],[x+2,y],[x+7,y+4],[x+14,y+6],[x+30,62]],'#cb6753')
  }
  function rock(x,y,w){
   p([[x-22,68],[x-8,y+25],[x-5,y+14],[x-1,y+12],[x,y],[x+w,y],[x+w+2,y+14],[x+w+6,y+17],[x+w+8,y+24],[x+w+22,68]],'#884054');
   b(x-1,y,w+2,2,'#ee8b57');b(x+2,y+3,3,9,'#9c4853');b(x+6,y+5,2,12,'#693354');
   b(x+w-4,y+2,4,14,'#b95a4b');b(x+w-1,y+11,3,8,'#da714e');
   b(x-4,y+18,w,1,'#bc5852');b(x-6,y+21,8,2,'#9e4555');
   p([[x-20,68],[x-3,y+22],[x+3,y+21],[x+6,y+32],[x+16,68]],'#683252')
  }
  rock(-4,22,29);rock(33,37,8);rock(76,27,12);rock(118,32,8);rock(134,18,21);
  if(wide)for(const a of [[186,36,14],[236,25,28],[293,43,9],[316,34,12],[328,20,23],
   [393,26,17],[428,41,10],[501,33,14],[539,14,37],[591,31,8],[635,38,11],[743,27,21],
   [778,41,10],[853,23,22],[881,33,8],[920,38,8],[948,14,35]])rock(...a);
  for(let i=0;i<span/16+2;i++)o(16*i,63+(i*7)%5,18,6+i%5,'#51294b');
  for(const [x,y] of extend([[9,30],[26,49],[63,50],[136,39],[151,27]],
   [[225,42],[292,48],[367,35],[386,49],[466,41],[517,46],[604,30],[640,44],[721,50],[789,28],[817,45],[905,39]])){
   const col='#382242';b(x,y,4,70-y,col);b(x+1,y-1,2,1,col);
   path([[x,y+13],[x-5,y+13],[x-7,y+11],[x-7,y+6]],col,3);
   path([[x+3,y+17],[x+7,y+17],[x+9,y+15],[x+9,y+10]],col,3);
   b(x+3,y+1,1,10,'#c76653')
  }
  for(let i=0;i<3;i++){let x=sun+14+i*8-5*sw,y=8+i*3+rd(sin(t+i));path([[x-3,y-1],[x,y+1],[x+3,y-1]],D)}
 }
 function coast(){
  bands([[9,'#466dba'],[18,'#508ede'],[27,'#66b5e9'],[38,'#8edbeb'],[45,'#c1edeb'],[50,'#1c78ac'],[55,'#1699be'],[64,'#24c4cb'],[75,'#8de0ce']]);
  const sun=wide?2*courseAnchor[1]:119;
  o(sun,15,12,12,'#92def4');o(sun,15,10,10,'#fffaba');o(sun,15,8,8,'#fffedc');
  for(const [x,y,w] of extend([[5,21,41],[47,13,35],[60,16,28],[106,24,44],[130,9,28]],
   [[190,12,30],[234,24,50],[312,14,28],[350,24,33],[438,12,41],[455,16,36],[520,23,76],
    [610,16,31],[639,11,19],[702,18,43],[771,10,38],[818,27,68],[905,15,42]])){
   mist(x-2*sw,y,w,'#cefbf8');b(x+10-2*sw,y-4,7,2,'#f1fff8')
  }
  for(let x of extend([-8,17,89,132],[174,256,274,298,378,461,481,556,643,701,775,789,814,910,933])){
   p([[x-15,45],[x,37],[x+5,31],[x+11,31],[x+12,35],[x+18,37],[x+30,45]],'#4485a0');
   b(x+3,31,9,2,'#5cb7a8');b(x+9,34,7,3,'#5cb7a8')
  }
  const sail=(x,y)=>{
   y+=rd(sin(t+x));
   b(x,y-20,1,20,S);p([[x-1,y-18],[x-1,y-3],[x-11,y-3]],W);
   p([[x+2,y-14],[x+3,y-4],[x+9,y-4]],'#ff9166');b(x-1,y-21,6,2,K);
   p([[x-12,y-1],[x+10,y-1],[x+6,y+2],[x-8,y+2]],'#1c4674');b(x-9,y-1,14,1,C)
  };
  sail(44+3*sw,48);sail(136+2*sw,53);
  if(wide)for(const x of [201,283,366,449,518,614,666,759,852,922])sail(x+2*sw,47+x%8);
  for(let i=0;i<52*scale;i++){
   let x=(i*47+2*rd(3*sin(t+i))+span)%span,y=46+(i*13)%20;
   b(x,y,1+(i*3)%7,1,i%4?'#77e8e2':Q);if((i*5+f)%24<2)star(x,y,Q,2)
  }
  function palm(x,h,dir){
   const z=x+dir*9;
   path([[x,71],[x+dir,47],[z,h]],'#203452',5);path([[x+dir,70],[x+dir*2,46],[z,h]],'#764353',3);
   for(let k=0;k<5;k++)b(z-dir*k*2-1,h+5+6*k,3,1,'#b5754a');
   for(let j=-2;j<=2;j++){
    let dx=j*11,dy=Math.abs(j)*5-16;
    const end=[z+dx+2*sw,h+dy+12+sw];
    p([[z,h+4],[z+dx*.48-4,h+dy+2],[z+dx*.82,h+dy+4],end,[z+dx*.56,h+dy+10],[z+dx*.42,h+dy+9]],'#0b5163');
    path([[z,h+1],[z+dx*.48-3,h+dy+2],[z+dx*.76,h+dy+4],[z+dx+2*sw,h+dy+10]],j%2?'#29a99a':'#1b8880',2);
    l(z+dx*.48-3,h+dy+1,z+dx*.74,h+dy+3,'#74d67d')
   }
   o(z-3,h+4,3,3,S);o(z+2,h+5,3,3,C)
  }
  palm(6,21,1);palm(159,23,-1);
  if(wide)for(const a of [[315,19,-1],[336,32,1],[409,24,-1],[495,17,1],[574,26,1],
   [702,17,-1],[724,34,1],[810,21,-1],[897,28,1],[954,20,-1]])palm(...a);
  for(let i=0;i<3;i++){const x=49+i*10-4*sw,y=22+(i*7)%9;path([[x-4,y-1+sw],[x-1,y],[x,y+2],[x+2,y],[x+4,y-1+sw]],Q)}
 }
 function grove(){
  bands([[15,'#366979'],[26,'#4e9692'],[34,'#7ac899'],[44,'#ade19d'],[57,'#cee69b'],[72,'#599e76']]);
  for(let j=0;j<span/8+1;j++){
   const x=8*j-1,h=55-j*7%19;
   b(x,5,2,h,'#448477');b(x+2,3,1,h,'#75b384');l(x,40,x+12,23,'#558c70');
   o(x+1,61,14,j%2?10:8,'#4c9070')
  }
  for(let i=0;i<span/5+2;i++)o(i*5,61-(i*11)%7,8,5,'#317869');
  for(const [x,w] of extend([[1,16],[26,6],[51,4],[83,11],[132,7],[153,11]],
   [[190,8],[221,13],[241,5],[284,9],[306,5],[328,18],[357,8],[411,14],[439,8],
    [461,5],[497,18],[523,6],[574,8],[590,13],[641,6],[675,19],[712,7],[734,6],
    [771,12],[821,7],[839,14],[877,8],[906,13],[932,5],[952,14]])){
   p([[x-10,66],[x-1,48],[x,-1],[x+w,-1],[x+w-2,45],[x+w+10,64]],'#1f4451');
   path([[x+2,49],[x+6,22],[x+25,7]],'#1f4451',4);
   b(x+1,17,2,31,'#305c56');b(x+w-2,8,2,34,'#488963');
   l(x+w-2,39,x+w+2,56,'#377061',2)
  }
  for(let j=0;j<33*scale;j++){
   const x=(j*41+9)%(span+1),lower=wide?rd(5+4*cos(x*.043)+2*sin(x*.097)):(x<31||x>121?8:0);
   const y=3+(j*17)%12+lower;
   o(x,y,13,7,'#245f4f');o(x+1,y-2,12,7,'#308058');
   for(let n=0;n<8;n++)b(x+((n*7)%16)-7,y+((n*3)%6),2,1,n%3?'#5aaf68':'#90c95d');
   o(x,y-8,12,8,'#123849')
  }
  for(let j=0;j<14*scale;j++){const x=(j*41)%(span+3);b(x,0,1,19+j*7%15,'#23544b');b(x-2,19+j*7%15,3,2,'#419b59')}
  for(let [x,w] of extend([[40,9],[54,3],[77,5],[110,16],[132,4]],
   [[180,21],[205,5],[253,10],[271,4],[366,8],[382,24],[439,5],[474,13],[487,4],[533,11],[551,21],[577,5],
    [621,16],[655,6],[706,22],[727,6],[787,13],[804,8],[878,17],[899,6],[935,9]])){
   g.globalAlpha=.18+sin(t+x)*.03;p([[x+sw,8],[x+w+sw,8],[x+w-29,72],[x-39,72]],'#edff9c');g.globalAlpha=1
  }
  for(let i=0;i<26*scale;i++){
   let x=(i*47+2+3*sin(t+i))%span,y=19+(i*17)%44+2*cos(t+i);
   b(x,y,2,1,'#d3fc89');if((i*7+f)%24<6)star(x,y,'#faffb0',2)
  }
  for(let x of extend([2,8,13,26,39,60,111,127,145,154,159],
   [187,196,214,231,267,290,304,337,353,382,405,414,449,489,496,532,548,581,596,604,664,693,718,739,760,814,833,847,893,938,957])){
   let y=65-(x*7)%6;
   for(const dx of [-7,-3,1,4,8])l(x,y+3,x+dx,y-5+(dx%3),'#62b855',2);
   o(x,y-2,3,2,x%2?'#ed9d77':'#a8cc68');b(x,y-3,2,2,Y)
  }
 }
 function lottery(){
  sky(0,63);moon(wide?2*courseAnchor[3]:118,18,12);
  for(let j=0;j<span/10+3;j++){
   const x=j*10,h=18+j*17%23;
   b(x,66-h,9,h,D);b(x+2,62-h,5,5,D);b(x+4,59-h,1,3,D);
   for(let k=2;k<h-1;k+=5)b(x+(k%2?2:5),66-h+k,2,2,(j*5+k+f)%24<5?Y:'#82629d')
  }
  for(const [x,y]of (wide?[[55,18],[218,14],[386,20],[544,15],[731,16],[907,19]]:[[18,16],[59,12],[144,18]])){
   const d=rd(2*sin(t+x));
   trim(x-10,y-10+d,22,22,'#42316c',G);
   for(let i=0;i<7;i++)for(let m=0;m<5;m++)if([14,17,1,6,4,0,4][i]&(16>>m))b(x-4+m*2,y-6+i*2+d,2,2,W)
  }
  for(let k=0;k<7;k++)star(7+k*23,7+k*13%31,k%2?H:Y,1+((k*7+f)%24<5?2:0));
  lights(0,60,span,8,A)
 }
 [canyon,coast,grove,lottery][course]();
 const [rim,dirt,mid,light,shade,post,top]=coursePalette[course];
 // The looping distance is a whole number of fence sections.
 b(0,65,span,47,rim);b(0,75,span,37,dirt);b(0,75,span,2,light);
 for(let x=-(f*3)%24;x<span+7;x+=24){
  b(x,55,4,18,post);b(x,55,1,17,mid);b(x,54,4,2,top)
 }
 for(let y of [59,67]){b(0,y,span,wide?4:3,post);b(0,y,span,wide?2:1,top)}
 const lane=span+32;
 for(let j=0;j<46*scale;j++){
  const y=79+(j*13)%33;
  // A full loop moves the near ground one tile and the far ground half a tile.
  const period=!wide&&y<89?lane/2:lane;
  const x=(j*47+period-f*period/24)%period-16;
  b(x,y,2+j%8,1,j%3?mid:light);
  if(period!==lane)b(x+period,y,2+j%8,1,j%3?mid:light)
 }
 // The close-up follows the bird. Only the progress view has fixed endpoints.
 if(wide)return;
 o(81,94,38,4,shade);
 for(let j=0;j<10;j++){
  const step=(f+j*5)%12,x=61-3.25*step,y=93-rd(sin(step*Math.PI/12)*9)-j%4;
  if(course===2){l(x,y,x+3,y+(j%2?1:-1),j%2?top:light,2)}
  else o(x,y,1+j%3,1+j%2,j%2?light:top)
 }
 g.drawImage(raceSprite(f),25,7,112,94)
}

// These colours also feed the four long track backdrops.
function courseArt(course,f,courseWide){
 const d=inkGrid(courseWide?960:160,112);
 const {b,o,star,cut,c}=d;
 const I='#100f28',U='#1e1836',D='#302544',D2='#443154',L='#694569',V='#9266ad',A='#8be8da',N='#196674',X='#173753',S='#653644',C='#a05a3c',B='#cf7941',G='#f4b24c',Y='#ffe18a',W='#fff6cc',R='#ab334a',K='#f06154',P='#ff9d72',F='#4f75bf',H='#8cbafd',Q='#eef6fa';
 const {floor,round:rd,sin,PI,max}=Math,t=f*(PI/12),sw=sin(t);
 function trim(x,y,w,h,color=U,edge=G){
  cut(x-1,y-1,w+2,h+2,I,3);cut(x,y,w,h,C,2);cut(x+1,y+1,w-2,h-2,edge,2);cut(x+2,y+2,w-4,h-4,S,1);cut(x+3,y+3,w-6,h-6,color,1);
  b(x+3,y+1,w-6,1,Y);
  for(const u of [x+2,x+w-4])for(const v of [y+2,y+h-4])b(u,v,2,2,W);
 }
 function lights(x,y,w,space=6,col=Y,v=0){
  for(let j=0;j<w;j+=space){let hot=(floor(j/space)+v+floor(f/2))%4===0;b(x+j-1,y-1,4,4,S);b(x+j,y,2,2,hot?W:col);if(hot){b(x+j-1,y,4,1,Y);b(x+j,y-1,1,4,W)}}
 }
 function sky(theme=0,ground=87){
  const skyT=[['#211e51','#392b67','#574181','#8f5892','#df7281','#ffaf76'],['#191a3f','#272854','#354875','#47719b','#72a3b9','#ffd496'],['#341d43','#562655','#864064','#bc5965','#fa805a','#ffd17c'],['#121629','#192342','#1d3852','#1c5066','#32676d','#80ba8d']][theme];
  let prev=0;
  for(let j=0;j<6;j++){const y=rd(ground*[.17,.35,.47,.67,.84,1][j]);b(0,prev,c.width,y-prev,skyT[j]);prev=y}
  for(let k=0;k<54*c.width/160;k++){
   let x=(k*71+5)%c.width,y=(k*13+k*k*3+5)%max(1,rd(ground*.6));
   if((k+f)%24===0)star(x,y,W,2);else b(x,y,k%9===0?2:1,1,[V,Y,L,H][k%4])
  }
  for(let j=0;j<6*c.width/160;j++){let x=13+j*29+rd(2*sin(t+j*.4)),y=rd(ground*.39)+(17*j)%25;
   b(x,y,j+11,1,skyT[4]);b(x+7,y-2,j+6,1,skyT[4]);b(x-3,y+2,j+4,1,skyT[5])}
 }
 function moon(x,y,r){
  o(x,y,r+3,r+3,'#ffac681e');o(x,y,r,r,G);o(x,y-1,r-1,r-1,Y);o(x-1,y-2,r-3,r-3,W);
  b(x-r-5,y+1,2*r+10,1,P);b(x+3,y+4,r,1,G)
 }
 const kit={...d,I,U,D,D2,L,A,N,X,S,C,B,G,Y,W,R,K,F,H,Q,f,t,sw,trim,lights,sky,moon};
 courseScene(course,kit,courseWide);
 return c
}
