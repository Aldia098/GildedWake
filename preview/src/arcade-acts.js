// The first blow is a probe. The blue marker records its angle while
// the moving ivory pointer swings back. The second blow finds the seam.
function timberBeat(d){
 const {f,ease,tween}=d;
 const first=6.5,second=16.5,q=f<10?f:f-10;
 const at=(start,end)=>ease(tween(f,start,end));
 const pointer=.06+.88*at(0,3.5)-.5*at(3.5,5.5)-.37*at(8,10.5)+.87*at(10.5,14)-.31*at(14,15.5)-.57*at(21.5,24);
 const stock=1-.27*at(first,first+1.5)-.73*at(second,second+1.5)+at(22,24);
 const pressure=ease(tween(q,5,5.5))-ease(tween(q,6.5,7.5));
 const draw=ease(tween(q,0,4.5)),strike=ease(tween(q,4.5,6.5)),settle=ease(tween(q,7,10));
 const windup=draw-strike,lean=strike-settle;
 return {first,second,pointer,stock,pressure,windup,lean,phase:q}
}
function timberDial(d,beat){
 const {compact,b,o,l,cut,star,path,glint,f,point,I,S,C,G,Y,W,A,K,B}=d;
 const {first,second,pointer,stock,pressure}=beat;
 const {round:R,PI}=Math,x=d.portrait?184:compact?177:172,y=34;
 const aim=(val,r)=>point(x,y,PI*(.94+1.12*val),r);
 // Bevelled brass rail, bolted to the same oak plinth as the strike button.
 o(x,55,24,2,'#291b23');
 cut(x-20,32,41,21,I,3);cut(x-18,33,37,18,S,2);
 for(const [r,ink] of [[21,I],[20,C],[19,G],[18,'#66322a'],[17,I],[13,'#583235'],[12,G],[11,I],[10,S]])
  o(x,y,r,r,ink);
 for(let i=0;i<=20;i++){
  l(...aim(i/20,17),...aim(i/20,i%5?16:14),i%5?'#c98949':Y)
 }
 for(const s of [-1,1]){
  cut(x+16*s-5,36,11,9,I,2);cut(x+16*s-4,37,9,6,C,2);
  b(x+16*s-2,37,5,1,G);b(x+16*s-1,39,3,2,S);b(x+16*s-1,39,2,1,Y)
 }
 // Prior swings remain visibly blue even at the bottom of the return arc.
 if(f>=first&&f<22){
  l(...aim(.44,19),...aim(.44,12),'#3266dc',3);
  l(...aim(.44,19),...aim(.44,13),B,2)
 }
 const ink=f>=second&&f<21.5?A:W;
 const [u,v]=aim(pointer,22);
 l(...aim(pointer,10),...aim(pointer,21),I,3);
 l(...aim(pointer,11),...aim(pointer,21),ink,2);
 o(u+1,v+1,3,3,I);o(u+1,v+1,2,2,ink);b(u+1,v,1,1,W);
 const press=R(2*pressure);
 o(x,y,10,10,I);o(x,y+1,9,9,'#641936');
 o(x,y-1+press,8,8,'#b32441');o(x,y-2+press,7,6,pressure>.5?G:K);
 b(x-3,y-8+press,6,1,'#ffd7a0');b(x-6,y-6+press,2,1,W);
 // A small hatchet embossed in the button.
 l(x-3,y+2+press,x+2,y-3+press,S,2);
 l(x-4,y+2+press,x+2,y-4+press,Y,2);
 path([[x-2,y-5+press],[x+1,y-6+press],[x+4,y-3+press],[x+3,y+press]],W,2);
 if(pressure>.45)star(u,v,W,4);
 // Remaining timber, with a cut log pictogram at the left of the bar.
 cut(x-23,44,47,12,I,3);cut(x-22,45,45,9,C,2);b(x-17,45,37,1,Y);
 b(x-12,46,33,7,I);b(x-11,47,31,5,'#293236');
 const n=R(31*stock);
 b(x-11,47,n,5,'#148147');b(x-11,47,n,3,'#76d438');b(x-11,47,n,1,'#dcfa78');
 for(let j=1;j<4;j++)b(x-11+j*8,47,1,5,'#17243866');
 if(n>0&&n<31)b(x+n-12,47,1,5,W);
 cut(x-20,45,9,9,I,2);b(x-17,46,5,7,'#963921');b(x-17,47,5,2,G);
 o(x-18,49,4,5,I);o(x-18,49,3,4,G);o(x-18,49,2,2,C);b(x-19,48,2,2,Y);
 glint(x-20,46,second-1,Y);
 if(f>=second+1&&f<22)for(let k=-1;k<=1;k++)glint(x+5+9*k,49,second+.6*k,k?Y:A,3)
}
function forester(d,beat){
 const {t,b,l,o,cut,g,book,I,S,C,Y,G,W,K,P}=d;
 const {round:R,sin,cos}=Math;
 const {windup,lean,phase:q}=beat;
 const sway=R(sin(t*2)),x=268+R(windup*3-lean*4),y=35+R(lean*3-windup);
 o(268,55,16,2,'#321921');
 // Boots remain planted on the trail as weight shifts forward.
 for(const s of [-1,1]){
  const u=268+s*6;
  l(u-2,50,x-2,43,I,6);l(u-1,51,x-1,45,'#39607a',3);
  l(u-1,49,x+s*2,46,'#598897',2);
  cut(u-5,50,9,5,I,1);b(u-3,51,6,2,S);b(u-2,51,3,1,G)
 }
 // Jacket, belt and scarf.
 cut(x-7,y,15,13-R(lean*2),I,3);cut(x-6,y+1,13,10-R(lean*2),'#9e3732',2);
 b(x+3,y+3,3,6,'#e95027');b(x-5,y+4,5,4,C);b(x-5,y+8,11,2,S);
 b(x-4,y+8,3,2,G);b(x-3,y+8,1,1,Y);
 for(let j=0;j<10;j++){
  const v=y-1-R(3*lean*j/10+1.4*sin(t*3-j*.4));
  b(x+5+j,v,1,4,I);b(x+5+j,v+1,1,2,K)
 }
 cut(x-8,y-12,17,14,I,4);cut(x-7,y-11,14,11,C,3);
 b(x-7,y-8,10,6,'#f49249');b(x-6,y-8,7,5,'#ffce77');
 b(x-5,y-7,2,3,I);b(x-5,y-7,1,1,W);b(x+1,y-5,4,4,S);b(x+3,y-6,3,3,P);
 b(x-7,y-2,9,3,'#863524');b(x-7,y-2,5,1,G);
 // Green felt cap and a feather, distinct from the duel's blue silhouette.
 cut(x-8,y-17,16,10,I,4);cut(x-7,y-16,14,8,'#18704a',4);b(x-4,y-16,7,2,'#83c93d');
 b(x-6,y-14,9,3,'#4aaf33');b(x-7,y-12,14,2,G);b(x-4,y-12,8,1,Y);
 cut(x-12,y-11,21,4,I,2);b(x-11,y-10,18,2,'#188e59');b(x-10,y-10,13,1,'#aada59');
 l(x+4,y-12,x+10,y-19+sway,I,3);l(x+5,y-12,x+10,y-18+sway,G,2);b(x+9,y-18+sway,2,2,Y);
 cut(x-6,y,13,4,I,1);b(x-5,y+1,11,2,K);b(x-4,y+1,5,1,P);
 // Rotate one unmodified axe sprite around the gloved hand. The same
 // contact point drives the cut in the bark, swing trail and debris.
 const hx=259+R(windup-3*lean),hy=40-R(6*windup+2*lean);
 const angle=1.18+.62*windup-.81*lean;
 const blade=a=>[hx-22*cos(a)-8*sin(a),hy-22*sin(a)+8*cos(a)];
 if(q>=5&&q<=6.5)for(let j=0;j<9;j++){
  const a=angle+j*.09;
  l(...blade(a),...blade(a+.09),j<2?W:j<5?Y:G,j<3?2:1)
 }
 l(x,y+5,hx-2,hy-2,I,6);l(x+1,y+6,hx-1,hy-1,C,4);l(x+1,y+6,hx,hy,G);
 g.save();g.translate(hx,hy);g.rotate(angle);
 g.drawImage(book.part('hatchet'),-27,-5,33,15);g.restore();
 cut(hx-3,hy-2,7,6,I,2);b(hx-2,hy-1,5,3,S);b(hx-2,hy-1,5,2,G);b(hx-1,hy-1,2,1,Y);
}
function lumberAct(d){
 const {compact,b,l,p,o,f,mod,glint,ease,tween,burst,prop,C,G,Y,A}=d;
 const {round:R,sin,PI}=Math;
 const beat=timberBeat(d);
 const {first,second}=beat;
 if(!compact){
  prop('timber',118,46,36,20);prop('logs',135,49,22,15)
 }
 o(228,54,25,1,'#362326');prop('oak',227,30,76,54);
 glint(209,14,4,Y);glint(244,17,8,Y);
 if(f>=first&&f<22.5){
  const depth=f<second?5:10;
  p([[236,35],[236-depth,38],[236,41]],'#531e23');
  l(236-depth,38,235,40,G);b(233,37,3,1,Y)
 }
 // Both swings dislodge leaves. Only the second one releases the log.
 for(const contact of [first,second]){
  const win=contact===second,a=mod(f-contact),count=win?9:4;
  for(let j=0;j<count;j++){
   const q=(a-j*.17)/9;
   if(q<=0||q>=1)continue;
   const x=205+(j*17)%42+sin(PI*q*3+j)*5+R(q*(j%2?-10:7)),y=17+4*(j%3)+q*29;
   b(x,y,3,2,j%2?'#89cf39':'#57a33e');b(x+1,y-1,1,1,Y)
  }
 }
 timberDial(d,beat);
 forester(d,beat);
 for(const contact of [first,second]){
  const win=contact===second,a=f-contact;
  if(a<0||a>6)continue;
  const q=a/6;
  burst(235,38,q*1.3,win?Y:G,win?15:7,win?24:12,win?19:9);
  for(let j=0;j<(win?10:4);j++){
   const x=235+(j%3===1?1:-1)*q*(14+j*2.6),y=38-4*q*(1-q)*(8+j)+14*q*q;
   b(x,y,3,2,C);b(x+1,y,2,1,Y)
  }
  if(win&&a>=.5){
   const x=232-R(17*q),y=32-R(sin(q*PI)*16);
   const size=R(18*ease(tween(a,0,1.5))*(1-ease(tween(a,4.5,6))));
   if(size>1)prop('logs',x,y,size,size);
   glint(x-6,y-7,second,Y,3);glint(x+7,y-3,second+.5,A,3)
  }
 }
 for(const q of [156,202,211,249,276]){
  const v=56+q%4;l(q-2,v-4,q,v,'#80bd31');l(q,v,q+2,v-3,'#cae054')
 }
}

function arcadeAct(d){
 const {id,prop,b,l,o,cut,glint,mod,burst,f,compact,tween,I,U,L,Y,W,K,P,S}=d;
 const {sin,round:R,PI,abs}=Math;
 if(id==='axe')lumberAct(d);
 else if(id==='toss'){
  const span=compact?56:119,x=240+span,px=240-span;
  o(x+12,57,19,2,U);b(x+14,12,5,46,I);b(x+15,13,2,44,L);
  cut(x+11,7,7,24,I,1);b(x+12,9,3,20,W);b(x+14,9,2,20,K);
  const q=tween(f,0,15),k=mod(f-15),drop=k/9;
  // Down through the hoop before rolling back across the lower court.
  const ret=tween(drop,.23,1);
  const bx=f<15?px+2*span*q:x-ret*(span*2);
  const by=f<15?R(46-20*q-4*q*(1-q)*23):R(26+20*tween(drop,0,.23)-12*(1-ret)*abs(sin(PI*2*ret)));
  prop('basket',x,35,32,27);
  for(let j=1;j<=6;j++){
   const z=q-j*.042;
   if(z>0&&q<1)o(px+2*span*z,46-20*z-4*z*(1-z)*23,2,1,j%3?Y:W)
  }
  o(bx,56,10,2,S);prop('ball',bx,by,19,19);
  if(k<2.4)for(let i=-2;i<=2;i++)l(x+i*5,27,x+i*3,43+R(3*sin(k)),W);
  b(x-14,26,29,2,'#c62644');b(x-12,26,25,1,P);burst(x,27,k/6,Y);
  for(let i=0;i<4;i++)glint(32+i*135,34+i%2*3,i*3,Y,2)
 }else if(id==='claw')craneAct(d);
 else if(id==='punch')strikerAct(d);
 else if(id==='hammer')malletAct(d);
 else prospectorAct(d)
}

// The prospector scans a copper-rimmed rock face. The cursor settles over
// the vein before the pick strikes, and the ore cart catches the fragments.
function prospectorAct(d){
 const {o,b,l,p,path,gem,cut,prop,compact,f,t,glint,burst,point,ease,tween,mod,I,S,Y,W,G,C,B,A}=d;
 const {sin,cos,PI,round:R}=Math;
 const strike=mod(f-13),cx=225,cy=31;
 for(let j of [-1,1]){
  const x=240+j*(compact?68:98);
  if(!compact){
   p([[x-17,52],[x-10,29],[x-18,8],[x+18,8],[x+10,29],[x+17,52]],I);
   p([[x-14,51],[x-8,29],[x-15,10],[x+15,10],[x+8,29],[x+14,51]],'#8d4a28');
   for(let s of [-1,1])path([[x+13*s,50],[x+7*s,30],[x+14*s,11]],G,2);
   cut(x-17,5,35,9,I);b(x-15,6,31,6,C);b(x-15,7,31,2,Y);
   for(let i=-1;i<=1;i++)gem(x+7*i,8,i?2:4,A);
   for(let k of [0,1,2])gem(x,16+12*k,k?4:5,k===1?G:B);
   cut(x-20,49,41,6,I);b(x-18,49,37,2,G)
  }
  glint(x,7,j>0?3:17,W)
 }
 const cartX=compact?179:98;
 prop('cart',cartX,compact?43:40,compact?34:43,compact?25:34);
 if(!compact)prop('cart',382,40,43,34);
 for(const [r,color]of [[29,I],[28,'#874025'],[27,Y],[26,C],[24,'#4e2938'],[23,G],[22,'#272139'],[21,'#45374e']])o(cx,cy,r,r,color);
 for(let j=0;j<12;j++){
  let angle=Math.PI*j/6;
  const [x,y]=point(cx,cy,angle,25);
  o(x,y,1,1,I);b(x,y-1,1,1,Y);
  p([point(cx,cy,angle,20),point(cx,cy,angle+.5,20),point(cx,cy,angle+.21,j%2?9:13)],j%3?'#62505b':'#352940')
 }
 path([[207,22],[216,29],[217,36],[228,41],[236,33],[241,39]],'#9f6744',2);
 path([[223,14],[227,24],[236,33],[231,44],[229,49]],'#dfa248');
 gem(233,33,4,G);gem(229,42,2,Y);
 for(let i=0;i<4;i++){let v=i*PI/2;l(...point(cx,cy,v,19),...point(cx,cy,v,23),W)}
 const slide=ease(tween(f,1,10))-ease(tween(f,18,24));
 const x=R(214+19*slide),y=R(24+9*slide-6*sin(slide*PI));
 const r=R(8+3*sin(t*2)+2*(1-slide));
 for(let i=0;i<40;i++){
  const at=j=>point(x,y,j*PI/20,r);
  l(...at(i),...at(i+1),slide===1?Y:'#ff8423')
 }
 for(const s of [-1,1]){l(x+4*s,y,x+9*s,y,Y);l(x,y+4*s,x,y+9*s,Y)}
 b(x-1,y-1,3,3,W);
 // The point of the curved steel pick ends on the centre of the crosshair.
 const pivot=[274,49],angle=-1.37+.55*ease(tween(f,1,9))-1.96*ease(tween(f,9,13))+1.41*ease(tween(f,14,24));
 const pos=(u,v)=>[pivot[0]+u*cos(angle)-v*sin(angle),pivot[1]+u*sin(angle)+v*cos(angle)];
 const metal=(shape,color)=>p(shape.map(q=>pos(...q)),color);
 metal([[-7,-3],[42,-3],[42,3],[-7,3]],I);metal([[-5,-2],[41,-2],[41,2],[-5,2]],'#9b492a');
 l(...pos(-5,-1),...pos(39,-1),G,2);
 for(let k=-6;k<7;k+=3)l(...pos(k,-2),...pos(k+2,1),S);
 metal([[31,-14],[39,-11],[44,-5],[46,0],[43,8],[34,14],[38,6],[37,-6]],I);
 metal([[33,-13],[39,-10],[43,-4],[45,0],[42,7],[36,12],[39,5],[38,-7]],'#6483c1');
 path([[33,-13],[39,-10],[44,-2],[43,3],[41,8],[36,12]].map(q=>pos(...q)),B,2);
 l(...pos(42,-5),...pos(44,0),W);l(...pos(38,0),...pos(43,0),Y,3);
 for(let j=0;j<6;j++){
  const q=(strike-j*.32)/8;
  if(q<0||q>=1)continue;
  const u=x+(cartX+5*j-14-x)*q,v=33-4*q*(1-q)*(18+j*2)+q*6;
  gem(u,v,2+j%2,j%3?Y:A)
 }
 burst(233,33,strike/6,Y,18,34,21);glint(217,7,3,W);glint(cartX,29,18,A);
}
// A red armoured striker mounted on a spring, with a short rebound.
// It is a machine on a base in a roped ring, with no hanging bag.
function strikerAct(d){
 const {b,o,p,l,cut,gem,prop,mod,glint,burst,f,t,compact,tween,ease,Y,G,C,W,I}=d;
 const {sin,cos,PI,round:R}=Math;
 // Mirrored ringside chasers accelerate into the strike.
 for(const side of [-1,1]){
  const x=240+side*(12+R((compact?65:132)*mod(f-8)/24));
  b(x-5,57,10,2,C);b(x-4,57,8,1,G);b(x-1,57,3,1,W)
 }
 const a=mod(f-8),kick=a<10?R(Math.sin(a*PI/5)*Math.pow(1-a/10,2)*22):0;
 const x=257+kick,y=28+R(kick*.3),base=257;
 const red='#a71532',rim='#f75743',metal='#453154';
 for(let j=0;j<17;j++)glint((j*53+9)%480,13+j*7%23,j*2,W,2);
 o(base,55,33,3,I);cut(base-21,48,43,8,I);b(base-18,49,37,4,C);b(base-16,49,33,2,Y);
 l(base-3,48,x-3,y+6,I,8);l(base-2,48,x-2,y+6,metal,5);l(base,48,x,y+6,G);
 for(let j=0;j<3;j++)l(base-6+j*kick/3,47-j*3,base+6+j*kick/3,46-j*3,j%2?'#af6570':'#ffbe6d',2);
 for(const s of [-1,1]){
  // Layered shoulder guards and swept brass tips.
  const u=x+14*s;
  for(let k=2;k>=0;k--){
   cut(u-8+s*k,y-1+4*k,17,8,I);
   cut(u-7+s*k,y+4*k,15,5,k%2?red:rim,1);
   b(u-6+s*k,y+3+4*k,13,1,G);b(u-5+s*k,y+4*k,7,1,'#ffad5c')
  }
  p([[x+4*s,y-13],[x+20*s,y-23],[x+16*s,y-10],[x+7*s,y-5]],I);
  p([[x+6*s,y-12],[x+19*s,y-21],[x+14*s,y-11],[x+7*s,y-7]],G);
  l(x+9*s,y-13,x+18*s,y-20,Y)
 }
 cut(x-12,y-16,25,31,I,6);cut(x-11,y-15,23,28,red,5);cut(x-9,y-14,19,9,rim,3);
 b(x-7,y-12,14,1,'#ff9956');cut(x-9,y-7,19,10,I,3);
 for(const s of [-1,1]){l(x+s*2,y-3,x+s*6,y-5,Y,2);l(x+s*3,y-2,x+s*7,y,'#873250')}
 gem(x,y-12,3,Y);
 cut(x-11,y+1,23,13,I,4);cut(x-9,y+1,19,11,red,3);
 for(let j=-2;j<=2;j++){b(x+j*3-1,y+4,2,5,'#41132c');b(x+j*3-1,y+3,2,1,G)}
 b(x-7,y+10,14,1,G);
 const k=ease(tween(f,3,8))*(1-ease(tween(f,8,13)));
 const u=R((compact?198:143)+(compact?23:74)*k-(1-k)*5*sin(2*t)),v=30+R((1-k)*(4*sin(t*2+.6)+2*cos(t)));
 if(k>.12)for(let i=0;i<6;i++)b(u-22-i*4,v-10+i*4,12+i*2,1,i%2?Y:W);
 prop('glove',u,v,compact?46:57,41);
 burst(239,30,a/7,Y,22,compact?45:89,24);
 for(const s of [-1,1])for(let j=0;j<(compact?2:5);j++){
  const q=mod(f-8-j),z=240+s*(compact?56+j*11:79+j*15);
  if(q<7){glint(z,26+j%3*6,8+j,Y,4);l(z,44,z+s*7,44-9*sin(q*PI/7),q<3?W:G,2)}
 }
}
// Strike the low plunger, then run the light up the height of the spire.
function malletAct(d){
 const {b,o,l,p,cut,trim,gem,glint,star,burst,mod,compact,ease,tween,f,I,G,Y,C,W,A,N,B}=d;
 const {cos,sin,PI,round:R}=Math;
 const x=225,a=mod(f-10),hit=a<4?R(3*sin(a*PI/4)):0,lit=ease(tween(a,0,6))*(1-ease(tween(a,9,14)));
 o(241,58,compact?59:86,3,I);
 trim(193,49,96,10,'#20325e',3);
 for(const s of [-1,1]){
  const u=x+19*s;
  crystalGrove(d,u,50,15);
  cut(u-6,45,13,5,I,1);b(u-5,45,11,2,Y);
  cut(x+10*s-3,18,7,32,I);b(x+10*s-1,18,3,31,'#3c4689');
  b(x+10*s-1,22,1,26,B);b(x+10*s-3,42,6,2,G)
 }
 p([[x-10,17],[x,1],[x+10,17],[x+7,47],[x-7,47]],I);
 p([[x-8,15],[x,2],[x+8,15],[x+5,46],[x-5,46]],'#1550a8');
 p([[x,3],[x,19],[x-7,14]],'#81e7ff');l(x-7,14,x,3,W);
 p([[x,3],[x+7,14],[x,19]],'#209cef');
 b(x-7,16,15,2,G);b(x-6,16,12,1,Y);b(x-5,19,11,28,'#142456');
 for(let j=0;j<7;j++){
  const v=44-j*4,active=lit*7>j;
  b(x-3,v,7,3,active?A:'#316dad');b(x-2,v,5,1,active?W:B);
  for(let s of [-1,1])b(x+7*s,v,2,2,active?Y:'#8a5341')
 }
 if(lit>.92){gem(x,10,6,A);star(x,10,W,5);burst(x,13,(a-5)/6,A,17,30,13)}
 for(const s of [-1,1]){
  const u=240+s*(d.portrait?65:compact?69:107);
  trim(u-11,18,23,37,'#1a174d');
  for(let j=0;j<5;j++){const y=46-j*5;b(u-6,y,13,3,lit*5>j?j>2?Y:A:'#3e3a70');b(u-6,y,2,3,lit*5>j?W:N)}
  gem(u,15,6,lit>.86?Y:A);glint(u,13,15+s)
 }
 // The face of the mallet is perpendicular to the handle at all times.
 // The scanner is tied to the handle's wind-up, the stack of blue lights
 // to the weight launched by the hit. They run on separate trajectories.
 for(let j=0;j<3;j++){
  const u=201+Math.round(mod((f-10)*3-4*j,72));
  b(u,53,3,2,j===0?W:j===1?Y:C)
 }
 const press=ease(tween(f,5,10))-ease(tween(f,11,21));
 const angle=-1.30+ease(tween(f,0,4))*.24-1.62*press-.24*ease(tween(f,17,24));
 const q=(u,v)=>[294+cos(angle)*u-sin(angle)*v,45+sin(angle)*u+cos(angle)*v];
 const block=(u,v,w,h,c)=>p([q(u,v),q(u+w,v),q(u+w,v+h),q(u,v+h)],c);
 cut(249,42,33,9,I);b(251,44,29,4,C);cut(254,38+hit,23,8-hit,I);
 b(256,39+hit,19,4,'#c32638');b(256,39+hit,19,1,'#ff935c');
 block(-7,-3,44,6,I);block(-6,-2,42,4,'#965133');l(...q(-5,-1),...q(28,-1),Y);
 for(let j=-5;j<10;j+=3)l(...q(j,-2),...q(j+1,1),C);
 block(24,-10,16,20,I);block(25,-9,14,18,'#a94522');block(27,-8,10,16,G);
 block(28,-8,2,15,Y);block(24,-8,16,2,'#713550');block(24,6,16,2,'#713550');
 gem(...q(32,0),3,A);
 burst(265,39,a/5,Y,19,37,19)
}

// Catch the striped blue ball, carry it without sliding, release into a chute.
// Both glints and the moving streak are reflections on one pane of glass.
function craneAct(d){
 const {b,o,p,cut,star,glint,prop,compact,mod,ease,tween,burst,t,f,I,W,G,Y,C,A}=d;
 const {sin,round:R}=Math;
 const span=compact?49:110,left=240-span,right=240+span;
 const hues=[['#9b224b','#f53e63','#ffb18b'],['#004f7a','#03afbe','#69eacf'],
  ['#ae4926','#f9a435','#ffe992'],['#462676','#9552db','#f8a9ea'],['#27539a','#3d8ef2','#a5fafa']];
 function ball(u,v,r,key,prize=false){
  const [cold,mid,lit]=hues[key];
  o(u,v+1,r+1,r+1,I);o(u,v,r,r,cold);o(u-1,v-1,r-1,r-1,mid);o(u-1,v-2,r-3,r-3,lit);
  if(prize){b(u-r,v-1,2*r+1,3,'#fff6c7');b(u-r+1,v+2,2*r-1,1,'#f58955');star(u,v,Y,3)}
  b(u-3,v-4,3,2,W);b(u+3,v+3,2,1,lit)
 }
 // Seed the pile by column, keeping a socket free at the pickup and at the chute.
 for(let row=0;row<2;row++)for(let j=-3;j<40;j++){
  const x=j*14+row*7,v=row?51:42;
  if(Math.abs(x-right)<18||Math.abs(x-left)<(row?13:14))continue;
  ball(x,v+(j*j+3*row)%3,6,(j+row*2+10)%5)
 }
 for(const s of [-1,1]){
  if(!compact){
   for(let j=0;j<4;j++)ball(240+s*(166+j*13),37-(j%2)*4,6,(j+1)%5);
   ball(240+s*188,26,7,s<0?3:1)
  }
 }
 const x=right-R(2*span*(ease(tween(f,0,6))-ease(tween(f,13,20))));
 const y=21+R(15*(ease(tween(f,6,9))-ease(tween(f,10,13))));
 cut(right-17,45,35,16,I);b(right-15,46,31,2,'#863747');b(right-13,48,27,9,'#1d142a');
 cut(x-13,2,27,9,I);b(x-11,3,23,6,'#9d4454');b(x-9,3,18,3,Y);
 for(const k of [x-8,x+8]){o(k,6,3,3,I);o(k,6,2,2,G);b(k,5,1,1,W)}
 b(x-2,8,5,y-8,I);b(x-1,8,3,y-9,C);b(x-1,9,1,y-10,Y);
 if(f<9)ball(left,46,7,4,true);
 else if(f<20)ball(x,y+10,7,4,true);
 else if(f<23)ball(right,31+R(30*tween(f,20,23)**2),7,4,true);
 if(f>=13){
  const q=ease(tween(f,13,19));
  ball(left-12+R(12*q),68-R(22*q),7,4,true)
 }
 prop('claw',x,y,28,28);
 b(right-17,50,35,8,'#693244');b(right-17,50,35,2,G);b(right-15,52,31,2,'#235e67');
 for(const u of [left,right]){b(u-12,56,25,2,'#0de7d6');b(u-7,56,15,1,W)}
 if(f>=21)burst(right,50,(f-21)/3,Y,8,17,10);
 for(let j=0;j<480;j+=8)b(j,2,3,1,mod(j/4-f)<4?W:'#ffac59');
 b(6,10,468,46,'#c8fcff0a');b(6,10,468,1,'#befff948');b(6,54,468,1,'#69fafc40');
 for(let u of [22,124,compact?215:272,391,458]){
  const z=u+R(4*sin(t));
  for(const [offset,width,col] of [[0,8,'#aedfff33'],[12,3,'#e0feff50']]){
   const i=z+offset;
   p([[i,10],[i+width,10],[i+width-26,55],[i-26,55]],col)
  }
 }
 b(0,57,480,7,I);b(0,57,480,1,Y);b(0,58,480,3,'#c5324f');b(0,58,480,1,'#fb8355');
 for(let j=0;j<480;j+=10)b(j,59,3,1,mod(j*.3-f)<4?W:'#ffb347');
 glint(x,18,9,W);glint(right,53,20,A)
}
function caseJamb(){
 const {b,c,I,Y,G,C,W}=ribbonTools(8,64);
 b(0,0,8,64,I);b(1,1,6,60,'#7c2e42');b(2,1,4,60,'#e24c49');b(2,1,1,60,'#ff9269');
 for(const y of [0,53]){
  b(0,y,8,10,I);b(1,y+1,6,8,C);b(1,y+1,6,2,G);b(1,y+1,4,1,W);
  b(3,y+4,2,2,I);b(3,y+4,2,1,Y)
 }
 for(let j=0;j<6;j++){b(3,13+j*7,2,3,G);b(3,13+j*7,2,1,W)}
 return c
}
