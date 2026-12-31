// 400 x 280. All shapes, light clusters, rooflines and pixels below are specified on this grid.
// Shared between the offline view and the texture export for the in-game window.
const districts=[
 {id:'race',name:'陆行鸟广场',short:'陆行鸟',caption:'竞赛与培养',x:73,y:55,rx:60,ry:37,baseline:85,links:['ChocoboRacing','ChocoboBreeding'],pages:[1,2]},
 {id:'triad',name:'幻卡广场',short:'幻卡',caption:'九宫幻卡',x:50,y:136,rx:45,ry:35,baseline:165,links:['TripleTriad','Deck','CardTour','OpenTournament','BattlehallCup'],pages:[6]},
 {id:'arcade',name:'游乐机街',short:'街机',caption:'六种游乐机',x:106,y:220,rx:66,ry:38,baseline:249,links:['OutOnALimb','FinerMiner','CuffACur','CrystalTowerStriker','MonsterToss','MooglesPaw'],pages:[4]},
 {id:'gate',name:'演出广场',short:'机遇',caption:'机遇任务',x:182,y:117,rx:67,ry:50,baseline:158,links:['Timeline','GateRunner','SliceIsRight','AnyWayTheWindBlows','AirForceOne','LeapOfFaith','Cliffhanger'],pages:[3,11,12]},
 {id:'mahjong',name:'奇妙广场',short:'方城',caption:'多玛方城战',x:302,y:54,rx:57,ry:39,baseline:85,links:['Mahjong'],pages:[7]},
 {id:'stage',name:'魔光剧场',short:'魔光',caption:'魔光键影',x:344,y:137,rx:46,ry:34,baseline:166,links:['KeyboundBrawler'],pages:[8]},
 {id:'lotto',name:'仙人彩亭',short:'仙人彩',caption:'每日与每周开奖',x:278,y:207,rx:53,ry:38,baseline:238,links:['MiniCactpot','JumboCactpot'],pages:[9,10]}
];
// Wider theatre-bill layout. Separate staging rather than a stretched bitmap.
const promenadeGrid={
 race:[84,54,65,40,84], triad:[52,140,45,36,169], arcade:[178,139,68,42,171],
 gate:[293,91,67,55,136], mahjong:[496,54,59,41,87],
 stage:[410,142,45,36,171], lotto:[527,143,52,38,173]
};
const promenade=districts.map(d=>{
 const [x,y,rx,ry,baseline]=promenadeGrid[d.id];
 return {...d,x,y,rx,ry,baseline}
});
const inks=[
 ['#0e0f22','#17172e','#282343','#393254','#524060','#836179','#4d3443','#865146','#bc7444','#e4a54f','#ffda75','#fff1bc','#9e3042','#db5550','#fa9670','#144758','#237074','#3cbaad','#8eead0','#ffe8ad','#b87672','#433659'],
 ['#0b1720','#12252a','#183737','#284c46','#416354','#75836a','#453d37','#785339','#ad7440','#d39e52','#f2d18b','#ffedc0','#8f3826','#c25630','#ec975a','#243d46','#2e6c72','#64ab94','#bee4bb','#ffe8b3','#9e795e','#334b44'],
 ['#100f27','#1d1b36','#322a51','#473568','#655184','#957eab','#4a334d','#7a5360','#a47268','#db9c77','#f7ce91','#fff2c9','#913e66','#ca5c78','#f4a09b','#323960','#4d69a0','#82a5d8','#c7e0ed','#ffedcf','#d99da9','#483668']
];
const diagramCache={};
function planImage(variant=0,wide=false){
 const key=variant+(wide?3:0);
 if(diagramCache[key])return diagramCache[key];
 const W=wide?584:400,H=wide?200:280;
 const {c,g,box:b,poly:p,oval:o,spark}=pixel(W,H);
 const [ink,deep,shade,stone,slate,haze,umber,bronze,ochre,gold,lamp,white,red,rose,coral,jade,teal,aqua,ice,cream,blush,lilac]=inks[variant];
 const L=(x,y,x2,y2,color,w=1)=>{const n=Math.max(Math.abs(x2-x),Math.abs(y2-y),1);for(let i=0;i<=n;i++)b(x+(x2-x)*i/n,y+(y2-y)*i/n,w,w,color)};
 const pts=(v,color,w=1)=>{for(let i=1;i<v.length;i++)L(...v[i-1],...v[i],color,w)};
 const rh=(x,y,w,h,color)=>p([[x,y-h],[x+w,y],[x,y+h],[x-w,y]],color);
 const rect=(x,y,w,h,color,border=ink)=>{b(x-1,y-1,w+2,h+2,border);b(x,y,w,h,color)};
 const gem=(x,y,k=3,hot=false)=>{
  rh(x,y,k+2,k+3,ink);rh(x,y,k+1,k+2,gold);rh(x,y,k,k+1,hot?red:teal);p([[x,y-k],[x,y+k],[x-k+1,y]],hot?coral:aqua);b(x-1,y-1,1,2,white)
 };
 const strokeArc=(x,y,rx,ry,a,z,color,w=1)=>{
  for(let i=a;i<=z;i+=.65){let q=i*Math.PI/180;b(x+rx*Math.cos(q),y+ry*Math.sin(q),w,w,color)}
 };
 const post=(x,y,h=9)=>{
  b(x-2,y,5,2,ink);b(x-1,y-h,3,h+1,ink);b(x,y-h,1,h,ochre);b(x-1,y-2,3,1,gold);
  b(x-1,y-h,3,4,bronze);b(x-2,y-h,5,1,ink);b(x,y-h-2,1,2,gold);b(x-1,y-h+1,3,2,gold);b(x,y-h+1,1,2,white)
 };
 const star=(x,y,r,col)=>p([[x,y-r],[x+1,y-1],[x+r,y],[x+1,y+1],[x,y+r],[x-1,y+1],[x-r,y],[x-1,y-1]],col);
 const dots=(x,y,count,d=4,col=lamp)=>{for(let i=0;i<count;i++)b(x+d*i,y,1,1,col)};
 const plane=(x,y,rx,ry,color,border)=>{
  o(x,y,rx,ry,border);o(x,y,rx-1,ry-1,color)
 };
 let seed=1520;
 const rnd=k=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return (seed>>>8)%k};
 // Distance. Staggered seven-tone cloud banks, stars and the city beyond the lift.
 b(0,0,W,H,deep);
 for(const [y,h,v] of [[13,17,shade],[30,14,stone],[44,12,lilac],[56,20,slate],[76,24,stone],[100,192,deep]]){
  b(0,y,W,h,v);for(let x=0;x<W;x+=3+rnd(19))b(x,y-rnd(3),3+rnd(23),3,v)
 }
 for(let i=0;i<140;i++)b(rnd(W-1),rnd(57),1,1,[slate,haze,haze,cream,stone][rnd(5)]);
 for(let [x,y]of [[16,16],[135,12],[224,8],[267,19],[380,14],[358,37],[104,8],[179,20]])spark(x,y,cream);
 for(let x=-8;x<W+8;){
  const w=5+rnd(9),y=31+rnd(27);
  b(x,y,w,67,shade);b(x+1,y-3,w-2,4,shade);
  if(rnd(3)===0){p([[x-1,y],[x+4,y-8],[x+w,y]],shade);b(x+4,y-11,1,5,shade);b(x+4,y-11,1,1,gold)}
  for(let f=0;f<6;f++)for(let u=x+2;u<x+w-1;u+=3)if(rnd(3))b(u,y+f*5,1,2,rnd(6)?slate:blush);
  x+=w+rnd(3);
 }
 // Receding curved casino galleries and windows in the depths.
 for(let j=0;j<3;j++){
  const base=90+j*69;
  for(let x=-7;x<W+10;x+=9){
   let at=base-Math.floor((x-W*.47)*(x-W*.47)/(wide?3160:1500))+Math.round(7*Math.sin(x*.025+j));
   b(x,at,10,68,deep);
   for(let k=0;k<3;k++){
    let y=at+k*20; b(x,y,10,2,shade);b(x,y+2,9,1,stone);
    b(x+1,y+6,6,13,shade);b(x+2,y+4,4,2,shade);
    b(x+2,y+7,4,10,ink);b(x+3,y+5,2,2,ink);
    const z=rnd(5);
    if(z){b(x+3,y+8,2,6,z===1?bronze:stone);b(x+3,y+8+rnd(4),2,1,z===1?ochre:slate)}
    if(!rnd(3))b(x+4,y+1,1,1,ochre)
   }
  }
 }
 for(let i=0;i<96;i++){let x=rnd(W+5),y=65+rnd(H-66),v=[shade,stone,shade,deep][rnd(4)];o(x,y,9+rnd(19),2+rnd(4),v);b(x-7,y-3,19,2,v)}
 for(let i=0;i<320;i++)b(rnd(W),65+rnd(H-66),1,1,[slate,shade,haze,shade,bronze][rnd(5)]);
 if(wide)for(let [x,y] of [[270,10],[304,9],[352,15],[426,5],[495,17],[500,37],[561,9]])spark(x,y,cream);
 // Steam gondola with brass ribs and a tiny passenger deck.
 function blimp(x,y){
  p([[x-14,y],[x-23,y-7],[x-21,y],[x-23,y+6]],ink);
  p([[x-15,y],[x-21,y-5],[x-20,y],[x-21,y+4]],red);
  plane(x,y,17,7,bronze,ink);o(x,y-1,15,5,ochre);o(x,y-2,14,3,gold);
  for(let d of [-11,-5,5,11]){
   let h=Math.abs(d)===11?4:6;L(x+d,y-h,x+d+Math.sign(d)*2,y,bronze);L(x+d+Math.sign(d)*2,y,x+d,y+h,umber);
   b(x+d+1,y-h+1,1,2,lamp)
  }
  b(x-16,y+1,33,2,red);b(x-15,y,30,1,lamp);b(x-8,y-4,9,1,white);
  L(x-7,y+4,x-3,y+10,ink);L(x+8,y+5,x+5,y+10,ink);
  rect(x-5,y+9,12,3,ochre);dots(x-4,y+10,4,3,white);b(x-4,y+12,9,1,umber);b(x-12,y+9,4,1,cream)
 }
 if(wide)blimp(231,21);else blimp(217,17);
 function cable(v){
  pts(v,ink);for(let k=1;k<v.length;k++){
   const [x1,y1]=v[k-1],[x2,y2]=v[k];
   for(let i=0;i<x2-x1;i+=5){let y=y1+(y2-y1)*i/(x2-x1);b(x1+i,y+1,1,2,[gold,rose,aqua][rnd(3)])}
  }
 }
 if(wide){
  cable([[0,41],[42,56],[86,43],[147,56],[186,64],[241,44],[296,24],[327,46],[372,57],[419,52],[495,27],[550,51],[584,41]]);
 }else cable([[0,57],[26,70],[72,64],[119,73],[154,59],[190,76],[230,69],[275,45],[325,62],[382,49],[400,40]]);


 // Bridges: each span has a shadow, riveted underside, strip of carpet and separate railings.
 function span(x,y,u,v,half=10){
  const dx=u-x,dy=v-y,len=Math.hypot(dx,dy),nx=-dy/len,ny=dx/len;
  const pt=(t,r,h=0)=>[Math.round(x+t*dx+nx*r),Math.round(y+t*dy+ny*r*.73+h)];
  const band=(r,col,h)=>p([pt(0,-r,h),pt(1,-r,h),pt(1,r,h+1),pt(0,r,h+1)],col);
  const N=Math.ceil(len/15);
  for(let i=1;i<N;i+=2){
   const [a,z]=pt(i/N,0);
   b(a-3,z,7,58,ink);b(a-2,z,2,56,shade);b(a+1,z,1,40,stone);
   p([[a-11,z+7],[a+12,z+7],[a,z+24]],ink);p([[a-9,z+7],[a+8,z+7],[a,z+19]],shade)
  }
  for(let j=8;j>=0;j--)band(half+1,j===8?ink:j===6?bronze:j===3?ochre:j===0?gold:umber,j);
  band(half-2,slate,0);band(half-4,bronze,0);band(half-5,red,0);
  for(let i=1;i<N;i++){const [a,z]=pt(i/N,0);rh(a,z,2,2,rose);b(a,z,1,1,gold)}
  for(let sign of [-1,1]){
   const r=sign*half;L(...pt(0,r,-3),...pt(1,r,-3),ink);L(...pt(0,r,-4),...pt(1,r,-4),ochre);
   for(let i=0;i<=N;i++){
    const [a,z]=pt(i/N,r);
    b(a-1,z-5,3,6,umber);b(a,z-5,1,6,gold);b(a-1,z-5,3,1,lamp);
    if(i%3===1)post(a,z,9);
   }
  }
 }
 if(wide){
  span(52,146,86,57,10);span(84,56,293,105,13);span(293,105,496,57,13);
  span(495,60,526,146,11);span(86,56,178,145,9);span(496,57,409,145,9);
  span(55,147,178,145,12);span(527,149,410,147,12);
  span(177,146,295,105,13);span(410,146,292,105,13);
  span(292,111,293,223,23);
 }else{
 span(52,133,74,62,9);span(80,56,183,126,13);span(177,123,304,55,12);
 span(302,59,345,142,10);span(42,142,108,225,10);span(185,128,48,140,10);
 span(184,126,339,139,13);span(343,141,279,209,12);
 span(102,218,185,124,12);span(183,126,274,210,14);
 span(106,223,282,218,12);span(181,132,211,298,19);
 }
 function dish(x,y,r,t,pattern=0){
  // Scalloped supports, recessed turquoise-light ring, chased brass lip.
  let bottom=Math.floor(r*.64);
  p([[x-r,y],[x+r,y],[x+r*.75,y+t+10],[x+11,y+bottom+6],[x+4,y+bottom+28],[x-4,y+bottom+28],[x-11,y+bottom+6],[x-r*.75,y+t+10]],ink);
  for(let i=-5;i<=5;i++){
   let X=x+Math.round(i*r/5.5),z=y+t+6-Math.round(i*i*.37);
   p([[X-r*.085,z-3],[X+r*.09,z-2],[x+i*2,y+bottom+4]],i%2?umber:shade);
   L(X,z,x+i*2,y+bottom+2,bronze);
  }
  for(let i=10;i>0;i--)o(x,y+i,r-Math.floor(i*.39),t,[ink,ochre,bronze,ink,umber,shade,shade,bronze,ochre,ink,ink][i]);
  for(let i=8;i<177;i+=9){
   const q=i*Math.PI/180,xx=x+(r-2)*Math.cos(q),yy=y+t*Math.sin(q);
   b(xx-1,yy+3,3,4,ink);b(xx,yy+3,1,4,ochre);b(xx+1,yy+4,1,2,pattern===1?aqua:lamp)
  }
  for(const [q,z,color]of [[0,0,ink],[1,1,gold],[3,2,bronze],[5,3,ink],[6,4,slate],[9,5,stone],[11,6,pattern===1?jade:umber],[12,7,pattern===1?teal:bronze]]){
   o(x,y,r-q,t-z,color)
  }
  for(let k=-t+6;k<=t-6;k+=4)for(let j=-r+6;j<=r-6;j+=9)
   if(Math.pow(j/(r-9),2)+Math.pow(k/(t-5),2)<.88)rh(x+j+(k%8>0?2:0),y+k,3,1,pattern===1?jade:umber);
  strokeArc(x,y,r-1,t-1,15,128,lamp);
  for(let angle of [9,29,45,136,154,174]){
   const a=angle*Math.PI/180;
   const xx=Math.round(x+(r-3)*Math.cos(a)),yy=Math.round(y+(t-2)*Math.sin(a));
   if(angle===29||angle===154)post(xx,yy,10);else{b(xx-1,yy-3,3,4,bronze);b(xx-1,yy-3,3,1,lamp)}
  }
 }
 function pennant(x,y,d=1,tall=29){
  b(x-1,y-tall,3,tall,ink);b(x,y-tall,1,tall,ochre);b(x,y-tall-2,1,3,lamp);
  if(d<0){
   // At map scale the start arrow still points toward the finish on the right.
   const top=y-tall;
   for(let i=0;i<8;i++){
    const r=Math.floor(Math.abs(i-3.5)),left=x-10-r;
    b(left-1,top+i,x-left+1,1,ink);
    b(left,top+i,x-left-1,1,i===0?'#91f9d1':i>=6?'#075462':'#079b94');
    if(r<=2)b(x-5-r,top+i,2,1,'#fffce4');
    if(r===0)b(x-9,top+i,5,1,'#fffce4')
   }
  }else for(let i=0;i<6;i++)for(let j=0;j<4;j++)b(x+2*i+1,y-tall+Math.round(Math.sin(i-2))+2*j,2,2,(i+j)%2?ink:cream)
 }
 function split(x,y,h,r=3){
  b(x-r,y,r*2+1,h,ink);b(x-r+1,y,r*2-1,h,bronze);b(x-1,y,r,h,ochre);b(x-1,y,1,h,gold);
  for(let d of [0,h-4]){rect(x-r-1,y+d,2*r+3,3,bronze);b(x-r,y+d,2*r+1,1,gold)}
 }
 function track(x,y){
  dish(x,y,63,25,1);
  for(let t=0;t<4;t++){
   strokeArc(x,y-10+t*3,58-t*2,19-t,186,353,ink,4);strokeArc(x,y-10+t*3,58-t*2,19-t,186,353,t===0?gold:bronze);
   for(let a=190;a<352;a+=4){
    let u=a*Math.PI/180;
    b(x+(58-t*2)*Math.cos(u),y-9+t*3+(19-t)*Math.sin(u),1,2,[rose,coral,stone,slate,cream,gold][rnd(6)])
   }
  }
  for(let d of [-1,1]){
   for(let q of [18,37,51]){let yy=y-(q===18?23:q===37?17:11);b(x+d*q,yy-10,1,10,bronze);b(x+d*q,yy-10,4,3,red);b(x+d*q+1,yy-10,3,1,rose)}
  }
  for(let [w,h,color]of [[54,18,ink],[53,17,cream],[51,16,bronze],[48,15,ochre],[46,14,bronze],[44,13,ochre],[40,12,bronze],[37,11,gold],[35,10,jade],[30,8,teal]]){
   o(x,y,w,h,color)
  }
  for(let i=0;i<4;i++)for(let j=0;j<3;j++)b(x+10+i*2,y+11+j*2,2,2,(i+j)%2?ink:cream);
  for(let dx of [-25,-17,-6,14,19]){let v=y+13-Math.floor(dx*dx/240);b(x+dx,v-3,4,3,ink);b(x+dx+2,v-5,2,3,ink);b(x+dx+1,v-3,2,2,dx===14?teal:lamp);b(x+dx+4,v-4,1,1,gold)}
  // The gatehouse carries the same two signals as the course.
  rect(x-13,y-31,26,12,umber);rect(x-10,y-28,20,10,red);b(x-8,y-26,16,9,ink);
  for(let d of [-1,1]){split(x+12*d,y-31,15,2);pennant(x+d*13,y-26,d,16)}
  for(let j=0;j<3;j++){b(x-16+j*2,y-31-j*2,33-j*4,2,j===1?ochre:bronze);b(x-15+j*2,y-31-j*2,31-j*4,1,gold)}
  gem(x,y-36,4);
  // Small golden feather carved in the turf.
  p([[x-11,y+2],[x-5,y-3],[x+12,y-6],[x+6,y],[x,y+2],[x-6,y+2]],gold);
  pts([[x-14,y+5],[x-1,y-1],[x+7,y-3]],cream);
  b(x+5,y-1,4,1,teal);b(x-1,y+1,2,1,teal)
 }
 if(wide)track(84,56);else track(73,56);


 function pagoda(x,y){
  dish(x,y,55,24);
  // The Grand Cactus pillar, with luminous folded copper arms.
  const stem=[[x-27,y-3],[x-27,y-45]],limb=[[x-27,y-19],[x-37,y-25],[x-37,y-32]],arm=[[x-27,y-31],[x-18,y-32],[x-18,y-38]];
  for(const [w,col]of [[11,ink],[9,bronze],[7,teal],[5,aqua],[3,teal]]){
   for(const v of [stem,limb,arm]){
    pts(v.map(([a,z])=>[a-Math.floor(w/2),z-Math.floor(w/2)]),col,w)
   }
  }
  for(let d=0;d<6;d++){b(x-30,y-40+6*d,1,2,ice);b(x-24,y-42+6*d,1,1,cream)}
  plane(x-27,y-45,5,3,aqua,gold);o(x-28,y-46,2,1,ice);
  plane(x-27,y-2,14,5,bronze,ink);plane(x-27,y-3,12,4,gold,ochre);plane(x-27,y-5,7,3,jade,teal);
  function roof(X,Y,W){
   p([[X-W,Y-3],[X-W+6,Y-1],[X-9,Y-9],[X,Y-13],[X+9,Y-9],[X+W-6,Y-1],[X+W,Y-3],[X+W-3,Y+3],[X+W-10,Y+5],[X-W+10,Y+5],[X-W+3,Y+3]],ink);
   p([[X-W+3,Y],[X-W+7,Y],[X-7,Y-8],[X,Y-11],[X+7,Y-8],[X+W-7,Y],[X+W-3,Y],[X+W-10,Y+3],[X-W+10,Y+3]],jade);
   for(let i=-W+11;i<W-7;i+=4)L(X+i*.47,Y-8+Math.abs(i)*.17,X+i,Y+2,teal);
   pts([[X-W,Y-3],[X-W+4,Y+1],[X-W+10,Y+3],[X+W-10,Y+3],[X+W-4,Y+1],[X+W,Y-3]],gold);
   dots(X-W+10,Y+4,Math.floor((2*W-16)/4),4,lamp);
   for(let d of [-1,1]){b(X+d*(W-1),Y-4,1,2,lamp);b(X+d*(W-6),Y+1,1,8,bronze);o(X+d*(W-6),Y+7,2,4,red);b(X+d*(W-6)-1,Y+5,2,4,rose);b(X+d*(W-6),Y+6,1,2,lamp)}
  }
  function room(X,Y,W){
   rect(X-W,Y-14,W*2+1,15,umber);b(X-W,Y-12,W*2,8,bronze);
   for(let i=-W+2;i<W-3;i+=6){rect(X+i,Y-12,4,8,ochre);b(X+i+1,Y-11,2,6,lamp);b(X+i,Y-8,4,1,bronze)}
   b(X-W-2,Y-3,W*2+4,1,rose);
   for(let u of [-1,1]){b(X+u*W-1,Y-15,3,17,red);b(X+u*W-1,Y-13,1,12,rose)}
  }
  let X=x+12;
  room(X,y-1,20);room(X,y-16,13);
  roof(X,y-31,23);roof(X,y-15,31);
  b(X,y-48,1,6,gold);gem(X,y-45,2);
  for(let i=0;i<4;i++)b(X-7-2*i,y+i*2,16+i*4,2,i%2?haze:slate);
  for(let j of [-1,1]){
   let a=X+22*j;
   rect(a-5,y-4,10,10,jade);b(a-5,y-4,9,8,cream);b(a-2,y-3,2,6,red);b(a-4,y-2,6,4,red);b(a-3,y-1,1,2,cream);b(a,y-1,1,2,cream)
  }
 }
 if(wide)pagoda(496,58);else pagoda(301,57);
 function theatre(x,y){
  dish(x,y,70,27);
  // Inlaid stage, two ring ramps, radial rays and a rotating sunburst motif.
  for(let j=5;j>=0;j--)o(x,y+j,55,21,[gold,umber,aqua,jade,ochre,ink][j]);
  for(let j=0;j<24;j++){
   const pol=(i,r)=>[x+Math.round(Math.cos(i*Math.PI/12)*49*r),y+Math.round(Math.sin(i*Math.PI/12)*18*r)];
   p([pol(j,1),pol(j+1,1),[x,y]],j%2?ochre:bronze);
   rh(...pol(j,.91),1,1,j%2?lamp:ink)
  }
  o(x,y,31,13,umber);plane(x,y,28,11,red,gold);
  for(let j=0;j<16;j++){
   const ray=(i,a)=>[x+Math.cos(i*Math.PI/8)*a,y+Math.sin(i*Math.PI/8)*a*.43];
   p([[x,y],ray(j-.8,6),ray(j,j%2===0?24:13),ray(j+.8,6)],j%2?rose:lamp)
  }
  rh(x,y,8,4,ochre);rh(x,y,5,3,cream);
  // Rear shell.
  const Y=y-24;
  g.save();g.beginPath();g.rect(x-72,y-92,144,81);g.clip();
  for(let i=-4;i<=4;i++){
   let ox=x+i*12,oy=Y-38+Math.abs(i)*5;
   p([[x,Y+4],[ox-7,oy+7],[ox,oy],[ox+7,oy+7]],ink);
   p([[x,Y+4],[ox-5,oy+7],[ox,oy+2],[ox+5,oy+7]],i%2?bronze:ochre);
   L(ox,oy+2,x,Y+2,gold);
   b(ox,oy-5,1,6,gold);b(ox,oy-6,1,2,lamp)
  }
  for(let z=0;z<5;z++){
   let col=[ink,gold,bronze,ochre,ink][z];o(x,Y+2,42-z,32-z,col);b(x-42+z,Y,85-2*z,16,col)
  }
  o(x,Y,35,25,red);b(x-35,Y,71,14,red);
  for(let dx=-32;dx<=32;dx+=3){
   let yy=Y-Math.round(23*Math.sqrt(1-dx*dx/1250));
   b(x+dx,yy,2,12+Y-yy,dx%2?rose:umber)
  }
  for(let d of [-1,1]){
   p([[x+4*d,Y-22],[x+32*d,Y-12],[x+28*d,Y+11],[x+5*d,Y+11]],red);
   for(let j=1;j<4;j++)pts([[x+d*(4+j),Y-25],[x+d*(10+4*j),Y-12-j],[x+d*26,Y-5-j]],j===3?gold:rose)
  }
  p([[x-5,Y-23],[x+5,Y-23],[x+15,Y-8],[x+22,Y+13],[x-22,Y+13],[x-15,Y-8]],ink);
  for(let j=-12;j<=12;j+=4)b(x+j,Y-13+Math.abs(j),2,26-Math.abs(j),Math.abs(j)>8?umber:bronze);
  for(let i=-4;i<=4;i++)L(x,Y+9,x+i*4,Y-6+Math.abs(i)*2,ochre);
  star(x,Y-4,9,lamp);gem(x,Y-3,4);
  b(x-24,Y+10,48,2,gold);dots(x-22,Y+12,12,4,lamp);
  g.restore();
  for(let d of [-1,1]){
   let a=x+47*d;
   split(a,Y-15,36,5);split(a+d*9,Y+1,24,3);
   b(a-2,Y-8,5,15,jade);b(a-1,Y-7,3,12,teal);b(a,Y-7,1,9,ice);
   gem(a,Y-17,4,true);post(a+d*9,Y,9);
   for(let j=0;j<4;j++){
    let k=x+d*(27+j*5),v=Y-22-j*3;
    p([[x+d*(27+j*2),Y-13+j*2],[k+d*11,v+j],[k+d*10,v-5+j],[k,v-1+j]],ochre);
    L(k,v-1+j,k+d*10,v-5+j,lamp);L(x+d*(27+j*2),Y-13+j*2,k+d*10,v-3+j,gold)
   }
   for(let j=0;j<5;j++){const bx=x+d*(34+j*6),by=y+Math.floor(Math.sin(j*.68)*5)-4;
    b(bx-2,by-3,5,7,ink);b(bx-1,by-2,3,4,ochre);b(bx-1,by-2,2,3,white)}
  }
  strokeArc(x,Y,40,30,193,348,lamp);
  for(let t=0;t<23;t++){
   const a=(192+t*7)*Math.PI/180;
   b(x+40*Math.cos(a),Y+30*Math.sin(a),2,2,t%2?gold:white)
  }
  // Stacked saucers on the roof and an Art Deco crown.
  for(let d of [-1,1]){
   p([[x,Y-22],[x+d*25,Y-34],[x+d*13,Y-42],[x,Y-28]],umber);
   for(let j=0;j<4;j++){
    let vx=x+d*(10+j*4),vy=Y-40+j;
    p([[x+d*4,Y-25],[vx,vy],[vx+d*3,vy-2],[vx+d*1,vy+6]],gold);
    L(vx,vy,x+d*4,Y-26,lamp)
   }
  }
  for(let j=0;j<3;j++){
   let r=19-j*5,v=Y-30-j*7;
   o(x,v+3,r,4,ink);o(x,v+1,r-1,4,bronze);o(x,v,r,3,gold);o(x,v-1,r-3,2,teal);
   dots(x-r+4,v+2,Math.floor((2*r-5)/3),3,white)
  }
  b(x-1,Y-60,3,15,bronze);b(x,Y-62,1,14,gold);gem(x,Y-50,5);gem(x,Y-28,5,true);
  spark(x,Y-62,lamp);
 }
 if(wide)theatre(293,105);else theatre(182,126);


 function cards(x,y){
  dish(x,y,45,18,1);
  plane(x,y-2,37,12,teal,gold);plane(x,y-2,32,10,jade,ink);
  for(let i=0;i<3;i++){
   let d=[-1,1,0][i],ox=x+d*16,oy=y-16-(i===2?8:0);
   // Tilted, stepped card silhouettes. Every scanline stays on grid.
   for(let j=-16;j<=16;j++){
    let cx=ox-d*Math.round(j/3);
    for(let k=-11;k<=11;k++){
     let z=oy+j+d*Math.round(k/3), a=Math.abs(k),u=Math.abs(j);
     if(a+u>25)continue;
     const v=a===11||u===16?ink:a===10||u===15?gold:a===9||u===14?lamp:a===8||u===13?bronze:d===0?shade:d===1?red:jade;
     b(cx+k,z,1,1,v)
    }
   }
   if(i===2){star(ox,oy,9,gold);star(ox,oy,6,white);rh(ox,oy,2,3,aqua)}
   if(!i){o(ox-2,oy-1,3,3,rose);o(ox+2,oy-1,3,3,rose);p([[ox-5,oy],[ox,oy+6],[ox+5,oy]],rose)}
   if(i===1)rh(ox,oy,5,8,lamp)
  }
  for(let i=-1;i<=1;i++){
   const a=x+i*24,v=y+(i===0?5:1);rect(a-6,v-1,12,5,bronze);o(a,v-2,11,4,ink);o(a,v-3,10,3,gold);o(a,v-3,9,2,teal);b(a-4,v-4,3,2,cream);b(a+1,v-3,3,2,rose)
  }
 }
 if(wide)cards(52,145);else cards(50,143);
 function keys(x,y){
  dish(x,y,46,19);
  for(let j=-5;j<=5;j++){
   let X=x+j*5,h=22+Math.round(7*Math.cos(j*1.15))-Math.abs(j);
   split(X,y-11-h,h,2);b(X-1,y-7-h,3,h-6,jade);b(X-1,y-7-h,1,h-8,aqua)
  }
  for(let d of [-1,1]){
   rect(x+d*28-5,y-22,10,20,umber);
   for(let v of [-18,-9]){let X=x+d*28;o(X,y+v,4,4,ink);o(X,y+v,3,3,slate);o(X,y+v,2,2,ink);b(X,y+v,1,1,coral)}
  }
  for(let i=-8;i<=8;i++){
   let X=x+i*4,Y=y+2-Math.round(i*i*.14);
   rect(X-1,Y-7,3,10,cream);b(X-1,Y+2,3,2,bronze);if(i%3!==0)b(X+1,Y-7,2,6,ink)
  }
  for(let i=0;i<3;i++){
   const X=x-15+i*13,Y=y-32-(i===1?7:0);
   rect(X-2,Y-7,5,7,ink);b(X+2,Y-13,2,12,lamp);b(X+4,Y-13,3,3,gold);o(X,Y,3,2,lamp)
  }
 }
 if(wide)keys(410,146);else keys(347,143);
 function lottery(x,y){
  dish(x,y,55,23);
  // A brass armillary cage, with a little cloud of lottery balls.
  const X=x-10,Y=y-25;
  split(X,Y+5,26,5);rect(X-20,y-1,40,4,bronze);
  for(let d of [-1,1]){
   const a=X+22*d;split(a,Y,24,3);gem(a,Y,3,true);
   pts([[a,Y+5],[X+15*d,Y+16],[X,Y+20]],gold,2)
  }
  plane(X,Y,21,21,gold,ink);plane(X,Y,19,19,shade,bronze);
  for(let [dx,dy,v]of [[-11,3,rose],[-5,4,teal],[2,3,gold],[8,1,aqua],[12,5,rose],[-7,10,gold],[1,11,rose],[7,8,lamp],[-7,-7,cream],[5,-10,rose],[13,-5,gold],[-1,-2,aqua]]){
   o(X+dx,Y+dy,4,4,ink);o(X+dx,Y+dy,3,3,v);b(X+dx-1,Y+dy-2,2,1,white)
  }
  for(let r of [8,15])strokeArc(X,Y,r,19,0,360,ochre);
  strokeArc(X,Y,19,7,0,360,gold);strokeArc(X,Y,20,20,180,301,lamp);
  b(X-19,Y,39,1,gold);b(X-2,Y-22,5,3,bronze);spark(X-13,Y-15,white);
  // The small lottery counter, canvas awning and a lit ticket panel.
  rect(x+11,y-18,29,23,umber);rect(x+12,y-14,27,11,ink);rect(x+21,y-13,10,9,lamp);
  for(let i=0;i<6;i++){
   const X=x+7+i*6;
   p([[X+2,y-24],[X+7,y-24],[X+9,y-15],[X,y-15]],i%2?cream:red);
   b(X,y-16,6,4,i%2?gold:rose);b(X+1,y-12,4,1,i%2?ochre:red)
  }
  rect(x+14,y-2,24,8,bronze);for(let i=0;i<4;i++){rect(x+16+i*5,y-1,3,5,ink);b(x+17+i*5,y,1,3,lamp)}
  gem(x+26,y-27,4)
 }
 if(wide)lottery(527,147);else lottery(278,212);
 function arcade(x,y){
  dish(x,y,70,25);
  // Neon midway. Six different cabinet profiles and the big striker hammer.
  b(x-55,y-16,110,15,ink);b(x-56,y-18,112,2,bronze);b(x-54,y-17,109,1,lamp);
  for(let i=-3;i<=3;i++)split(x+i*17,y-21,21,2);
  p([[x-61,y-18],[x-47,y-28],[x-13,y-30],[x,y-38],[x+13,y-30],[x+47,y-28],[x+61,y-18]],ink);
  for(let i=-8;i<=8;i++){let t=Math.abs(i),v=y-24+Math.floor(t/3);b(x+i*7-3,v-3,7,y-v-14,i%2?red:rose);b(x+i*7-3,v+3,7,2,bronze);b(x+i*7-2,v+3,5,1,gold)}
  pts([[x-58,y-19],[x-48,y-25],[x-12,y-28],[x,y-37],[x+12,y-28],[x+48,y-25],[x+58,y-19]],gold,2);
  for(let i=0;i<6;i++){
   let X=x-41+i*16,Y=y-1-(i%3===0?0:2),v=[aqua,gold,rose,aqua,lamp,ice][i];
   rect(X-6,Y-12,12,20,stone);b(X-5,Y-10,10,1,v);b(X-5,Y-8,10,7,ink);b(X-4,Y-7,8,4,i%2?bronze:jade);
   if(i===2)o(X,Y-5,2,2,rose);else if(i===4){b(X-2,Y-7,5,1,gold);b(X,Y-5,2,1,cream)}else rh(X,Y-5,2,2,v);
   b(X-6,Y,12,2,v);b(X-5,Y+2,10,1,umber);b(X-4,Y+4,8,4,shade);b(X-2,Y+5,2,1,lamp);
   b(X-3,Y-3,1,3,ink);b(X-4,Y-3,2,2,red)
  }
  o(x,y-36,14,14,ink);o(x,y-36,13,13,ochre);o(x,y-36,12,12,red);
  for(let i=0;i<16;i++){let a=i*Math.PI/8;b(x+12*Math.cos(a),y-36+12*Math.sin(a),1,1,lamp)}
  L(x-4,y-45,x+10,y-27,ink,5);L(x-4,y-45,x+10,y-27,gold,3);
  let v=[[x-17,y-41],[x+4,y-55],[x+10,y-44],[x-11,y-31]];
  p(v,ink);p([[x-15,y-41],[x+3,y-53],[x+8,y-45],[x-10,y-33]],gold);
  L(x-11,y-42,x+3,y-51,lamp,2);L(x-11,y-44,x-6,y-36,bronze,2);L(x-1,y-50,x+5,y-42,bronze,2);
  spark(x+6,y-52,white);spark(x-18,y-36,white);
  for(let d of [-1,1]){b(x+d*54,y-35,1,22,gold);p([[x+d*54,y-35],[x+d*66,y-31],[x+d*54,y-28]],rose)}
 }
 if(wide)arcade(178,145);else arcade(105,223);
 if(wide){
  // Centre aisle and matching brass newels. A few lamps punctuate the curved galleries.
  for(let i=0;i<10;i++){
   let x=293,y=151+i*5,w=22+i;
   b(x-w-1,y,2*w+2,4,ink);b(x-w,y,2*w,3,bronze);b(x-w,y-1,2*w,1,lamp);
   b(x-w+6,y-1,2*w-12,5,red);b(x-w+6,y-1,2*w-12,1,rose);
   if(i%2===1){rh(x,y+1,2,1,gold);b(x-w+7,y,1,1,lamp);b(x+w-8,y,1,1,lamp)}
   for(const d of [-1,1]) if(i%2===0){const X=x+d*(w-1);post(X,y,12+i);rh(X,y-12-i,2,2,cream)}
  }
  for(const [x,y]of [[22,96],[145,66],[264,149],[328,148],[386,77],[466,145],[567,96],[87,133],[186,67],[546,31]])spark(x,y,lamp);
 }else{
 // A connected terminal in the foreground, with stair lights and a thin steam trail.
 for(let i=0;i<8;i++){
  let y=246+i*5,x=202+i,w=16+Math.floor(i/2);
  b(x-w,y,2*w,2,bronze);b(x-w,y-1,2*w,1,gold);b(x-w+6,y-1,2*w-12,4,red);b(x-w+7,y,2*w-14,1,rose);
  if(i%2===0)rh(x,y+1,2,1,lamp)
 }
 for(let i of [-1,1]){post(204+i*19,252,16);post(208+i*23,274,20)}
 for(let [x,y]of [[20,183],[141,179],[316,100],[382,205],[232,245],[166,45],[262,84],[98,110],[22,234],[334,222],[62,200]])spark(x,y,lamp);
 }
 return diagramCache[key]=c.toDataURL()
}
