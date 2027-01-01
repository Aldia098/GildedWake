// One scene tick contains 48 authored half-steps. All animations use the
// same local clock as the in-game window, including the pauses between hits.
function eventAct(d){
 if(d.id==='air')rangeFlight(d);
 else if(d.id==='wind')gustStage(d);
 else bambooStage(d)
}
function starPlate(d,x,y,r,kind){
  const {b,o,l,p,path,star,I,Y,W,B}=d,ink='#111832',PI=Math.PI;
  const point=(x,y,a,r)=>[x+r*Math.cos(a),y+r*Math.sin(a)];
  const main=['#b86025','#3981c4','#e39214'][kind],face=['#80503b','#597896','#975625'][kind];
  // Tiny bent metal cactus finial, separate from the capsule's circular edge.
  const top=y-r-2;
  b(x-1,top-5,3,7,I);b(x,top-4,1,5,'#b97636');
  path([[x-3,top-3],[x-3,top-1],[x+3,top-1],[x+3,top-4]],I,1);
  if(r>=8)path([[x-4,top-4],[x-4,top],[x+4,top],[x+4,top-4]],main);
  for(let s of [-1,1]){
   p([[x+s*(r-4),y-r+1],[x+s*(r+4),y-4],[x+s*(r+1),y],[x+s*(r+4),y+4],[x+s*(r-4),y+r]],I);
   l(x+s*(r-4),y-r+2,x+s*(r+2),y-4,main,2);
   l(x+s*(r+2),y+4,x+s*(r-4),y+r-2,main,2)
  }
  for(const [k,c]of [[r+1,ink],[r,main],[r-1,kind===1?B:Y],[r-2,W],[r-3,ink],[r-4,face]])o(x,y,k,k,c);
  for(let j=0;j<8;j++)b(...point(x,y,j*PI/4,r-1),1,1,j%2?I:W);
  if(kind===0||r<8){
   const a=[];for(let i=0;i<10;i++)a.push(point(x,y+.3,i*PI/5-PI/2,i%2?2:r*.45));
   p(a,Y);b(x-1,y-1,2,2,W)
  }else if(d.portrait)for(const s of [-1,1])d.medal(x+s*3,y,3);
  else for(const s of [-1,1]){star(x+s*3,y,W,2);b(x+s*3,y-1,1,2,Y)}
 }

// Outer targets are independent of the central pose. Admit a pair only when
// both plates and both cactus tips fit, including lateral motion at full speed.
function bonusPlate(f){
 const d=ribbonTools(34,44),a=f*Math.PI/6;
 const cx=17+Math.round(2*Math.sin(a)),cy=25+Math.round(6*Math.cos(a));
 starPlate(d,cx,cy,f<12?9:8,f<12?1:0);
 return d.c
}
function drawBonusPlates(draw,w,f){
 const limit=w<336?78:158,room=Math.floor(w/2)-limit;
 const count=Math.min(2,Math.floor(room/37));
 for(let i=0;i<count;i++)for(const s of [-1,1]){
  const x=Math.ceil(w/2)+s*(limit+Math.round(room*(i+.5)/count))-17;
  const a=((s>0?1:0)+i)%2*12+(f+5*i+(s<0?0:4))%12;
  draw('target',a,x,0,34,44)
 }
}
function rangeFlight(d){
 const {o,b,l,p,path,star,cut,burst,point,compact,mod,phase,f,t,turn,ease,tween,G,Y,C,A,W,B,I}=d;
 const {sin,cos,round:R,PI}=Math;
 const sea='#0f496c',ink='#111832',hide='#282542',light='#51405a',russet='#9e5c56';
 for(let j=0;j<38;j++){
  const h=phase(j*1.37),x=(j*113+12)%480,v=37+R(26*h*h);
  b(x+(x-240)*h*.15,v,1+h*8,1,j%3?'#52c9db':'#caefea')
 }
 const cx=240,cy=31+R(2*sin(t));
 // Six independent tentacles travel in articulated arcs. The inner side
 // carries suckers, and the waves break exactly where each limb meets water.
 for(let s of [-1,1])for(let j=0;j<3;j++){
  const len=(compact?[27,47,69]:[45,100,161])[j],base=240+s*(12+len*.22);
  const reach=240+s*(len+7*sin(t+j*1.9+s*.6)),depth=49+j%2;
  const joints=[];
  for(let k=0;k<=30;k++){
   const z=k/30,u=R(base+(reach-base)*z+s*(1-z)*sin(z*PI*3)*len*.12);
   const v=R(depth-((j===0?11:j===1?14:23)+5*sin(t+s+j))*sin(z*PI*.78)-5*sin(2*PI*z+t+j)*z);
   const r=R((1-z)*(compact?3:5))+1;
   joints.push([u,v,r])
  }
  for(const [u,v,r] of joints)o(u,v,r+1,r+1,ink);
  for(const [u,v,r] of joints)o(u,v,r,r,hide);
  for(let k=1;k<joints.length;k++){
   const [u,v,r]=joints[k];
   b(u-r+1,v-r,r,1,light);
   if(k>4&&k<27&&k%3===1)b(u-s,v+r-1,2,1,russet)
  }
  b(base-6,51,13,1,A);b(base-4,52,10,1,sea)
 }
 o(cx,48,35,5,'#103452');
 o(cx,cy+5,24,16,ink);o(cx,cy+4,23,15,hide);
 for(const s of [-1,1]){
  p([[cx,cy-5],[cx+s*22,cy-12],[cx+s*29,cy-8],[cx+s*21,cy+4]],ink);
  p([[cx+3*s,cy-4],[cx+21*s,cy-10],[cx+25*s,cy-8],[cx+18*s,cy+1]],light);
  const x=cx+s*13;
  o(x,cy+5,7,6,ink);o(x,cy+5,5,4,'#ce6522');o(x,cy+5,4,3,Y);b(x-1,cy+2,3,7,I);b(x-3,cy+3,2,1,W);
  l(cx+s*4,cy+4,x+s*9,cy-3,ink,3);l(cx+s*5,cy+3,x+s*9,cy-4,'#77505b');
  for(let j=0;j<3;j++){
   const u=cx+s*(5+j*5),v=cy+12;
   path([[u,v],[u+s*2,v+4],[u+s*(3+3*sin(t+j)),v+9],[u+s*(7+j*2),v+9]],ink,4);
   b(u,v,2,6,light)
  }
 }
 o(cx,cy-3,13,10,hide);o(cx-3,cy-6,8,6,'#3b304d');b(cx-6,cy-12,7,2,'#755066');
 b(cx-9,cy-10,4,2,'#86626a');
 for(let j=0;j<5;j++)b(cx-7+j*3,cy-7+j%2*3,2,2,j%2?ink:russet);
 // Brass single-star and silver multi-star plates follow independent paths.
 const reach=compact?60:126;
 const upper=d.portrait?1:compact?20:23;
 const row=[[-1,d.portrait?19:28,0],[.55,upper,1],[1,d.portrait?24:33,0],[-.55,upper,2]];
 function targetPos(j,clock){
  const a=clock*turn/24+j*.81;
  return [R(240+reach*row[j][0]+(compact?3:12)*sin(a)),R(row[j][1]+3*cos(a))]
 }
 const aim=Math.floor(f/6),a=mod(f,6);
 for(let j=0;j<4;j++){
  const [x,y]=targetPos(j,f);
  const since=mod(f-6*j-4),r=d.portrait?11:compact?8:11;
  if(since>=2)starPlate(d,x,y,Math.max(5,R(r*(.54+.46*ease(tween(since,2,4))))),row[j][2]);
  if(since<5)burst(...targetPos(j,j*6+4),since/5,j%2?A:Y,18,compact?15:23,17)
 }
 const from=targetPos((aim+3)%4,f),to=targetPos(aim,f);
 const q=ease(tween(a,0,3)),hx=R(from[0]+q*(to[0]-from[0])),hy=R(from[1]+q*(to[1]-from[1]));
 if(a<4.5){
  for(let i=0;i<4;i++){
   const angle=i*PI/2;
   l(...point(hx,hy,angle,6),...point(hx,hy,angle,11),I,2);
   l(...point(hx,hy,angle,5),...point(hx,hy,angle,11),A)
  }
  b(hx-1,hy-1,3,3,I);b(hx,hy,1,1,W)
 }
 const kick=a===4?2:0,rail=compact?46:72;
 for(const s of [-1,1]){
  const x=240+s*rail;
  if(a>=3&&a<=4){
   const z=.22+.78*(a-3);
   l(x,54,x+(hx-x)*z,54+(hy-54)*z,'#f77924',3);l(x,54,x+(hx-x)*z,54+(hy-54)*z,W,2);star(x,51,Y,5)
  }
  p([[x-10,64],[x-4,51+kick],[x+4,51+kick],[x+9,64]],I);b(x-3,52+kick,7,6,'#4e5c78');b(x-2,52+kick,3,6,B);b(x-4,56+kick,8,2,G);
  path([[x,61],[x+s*35,57],[x+s*64,62],[x+s*180,60]],I,4);
  path([[x,61],[x+s*35,57],[x+s*64,62],[x+s*180,60]],G)
 }
 // Low, curved cockpit rim, gun sights and a glowing instrument cluster.
 for(let [r,h,col]of [[53,19,I],[50,17,G],[49,16,C],[47,14,I],[43,12,'#25304e']])o(240,67,r,h,col);
 for(let j=-5;j<=5;j++){
  const u=240+j*6,v=55+R(j*j*.2);
  b(u-1,v,3,6,j%2?'#189ca9':'#ffe896');b(u-1,v,3,1,W);b(u-1,v+3,3,1,ink)
 }
 cut(227,52,27,13,ink,3);cut(229,54,23,12,'#11677a',2);
 for(let j=0;j<5;j++)b(231+j*4,57,3,5,j<=aim?A:'#19435e');
}

// The audience and competitors have different silhouettes. Keep the tiny
// teal-coated player trackable through every warning and impact.
function stageGuest(d,x,y,k,lean=0,run=0){
 const {b,p,l,cut,I}=d,step=Math.round(run*2);
 x=Math.round(x);y=Math.round(y);
 const c=['#32eae3','#bf5bc6','#f67646','#4b7deb','#e9c765','#a0bd81'][k%6];
 for(let dir of [-1,1]){
  const u=x+dir*2+dir*step;
  l(x+dir-1,y-5,u,y-1,I,2);b(u,y-1,3,1,'#331931')
 }
 const u=Math.round(x+lean);
 p([[x-4,y-3],[u-3,y-10],[u+3,y-10],[x+4,y-3]],I);
 p([[x-3,y-4],[u-2,y-9],[u+1,y-9],[x+2,y-4]],c);
 b(x-2,y-6,5,1,'#fff1a5');
 l(u-3,y-9,u-4+step,y-6,I,2);l(u+2,y-9,u+4,y-8+step,I,2);
 cut(u-3,y-15,7,7,I);b(u-2,y-13,4,4,'#f4a365');b(u+2,y-12,1,2,'#ffe3a0');b(u+1,y-12,1,1,I);
 b(u-2,y-15,5,3,k%2?'#805543':k===0?'#437ce2':'#aa6e42');
 if(k===0){
  b(u-4,y-14,8,2,'#3267ad');b(u-4,y-13,9,1,'#79e4ff');
  b(u-3,y-10,5,2,'#dc3340');l(u-3,y-10,u-7,y-9+step,'#fb5252',2)
 }else if(k%3===1){b(u-2,y-17,2,4,c);b(u+1,y-17,2,4,c)}
}
function bambooStage(d){
 const {o,p,b,l,path,star,glint,burst,f,t,ease,tween,compact,I,G,Y,W,A}=d;
 const {sin,cos,PI,round:R}=Math;
 // A few loose leaves drift out from the standing canes between cuts.
 for(let j=0;j<12;j++){
  const q=d.phase(j*2.13),x=153+(j*37)%167+R(17*q+7*sin(q*PI*2)),v=3+q*48;
  if(q<.06||q>.95)continue;
  l(x-2,v-1,x+1,v,'#6f9746');b(x,v,2,1,j%2?'#cad65b':'#fac954')
 }
 const start=compact?23:34,reach=compact?57:112;
 const run=ease(tween(f,4,11))-ease(tween(f,19,24));
 const player=240-start+R((start+13)*run);
 const stalks=compact?[[-50,1], [47,1]]:[[-101,1],[-39,-1],[52,1],[105,-1]];
 // Tapered floor telegraphs follow the direction of each severed cane.
 for(const [offset,dir]of stalks){
  const x=240+offset,z=x+dir*36,q=ease(tween(f,1,4))*(1-ease(tween(f,16,19)));
  if(q>.02){
   const points=[[x-3,36],[x+4,36],[z+dir*3,47],[z-dir*7,49]];
   p(points,q<.5?'#e2701b6f':f<12?'#eb7815be':'#ff9624');
   path([...points,points[0]],f<12?G:W);
   for(let j=1;j<=3;j++){
    const u=x+j*10*dir,y=37+j*3;
    path([[u-dir*3,y-2],[u,y],[u-dir*4,y+1]],Y)
   }
  }
 }
 for(const [j,r] of (compact?[-73,71]:[-128,-72,78,132]).entries()){
  const hit=j%2===0?ease(tween(f,12,16))*(1-ease(tween(f,17,23))):0;
  const x=240+r+R((j%2?1:-1)*8*hit);
  stageGuest(d,x,38+(j%2)*4-hit*9,j+1,hit*3)
 }
 for(const [i,[offset,dir]] of stalks.entries()){
  const x=240+offset,base=41+i%2*4,split=base-9;
  // The portrait has room for two more joints. Project the fall towards
  // the viewer so the longer cane still lands on the same patch of floor.
  const span=compact?21:23+(i%3),height=d.portrait?span+18:span;
  const depth=span/height;
  const down=ease(tween(f,8+i*.36,15+i*.28)),regrow=ease(tween(f,19,24));
  const angle=dir*down*1.48;
  function cane(fromX,fromY,a,length,cap){
   const dx=sin(a)*depth,dy=cos(a),tilt=d.portrait?Math.atan2(dx,dy):a;
   const xy=(u,v)=>[R(fromX+u*cos(tilt)+v*dx),R(fromY+u*sin(tilt)-v*dy)];
   const area=(left,low,right,high,col)=>p([xy(left,low),xy(right,low),xy(right,high),xy(left,high)],col);
   if(length<1)return;
   area(-5,0,5,length,I);area(-4,0,4,length,'#196034');
   area(-3,0,2,length,'#4ba335');area(-2,0,0,length,'#a8d639');
   for(let j=5;j<length-2;j+=9){
    l(...xy(-5,j),...xy(4,j),'#103829',2);l(...xy(-4,j+1),...xy(4,j+1),'#c7dd52')
   }
   if(cap){
    const [u,v]=xy(0,length);o(u,v,5,2,I);o(u,v,4,1,Y);o(u,v,2,1,'#63511e')
   }
  }
  o(x,base,9,1,'#120e21');cane(x,base,0,9,f>=8);
  if(f<17+i*.35){
   const h=R(down*10)-(down>.1?R(6*sin(PI*down)):0),u=x+dir*R(down*3);
   cane(u,split+h,angle,height,true);
   if(down>.1){o(u,split+h,3,2,Y);b(u-1,split+h,3,1,'#63461e')}
   if(down<.85){
    const v=R(split+h-(height-4)*cos(angle)),top=R(u+(height-4)*sin(angle)*depth);
    p([[top,v+2],[top+dir*9,v-3],[top+dir*14,v],[top+dir*8,v]],'#81bf3c');
    l(top,v+1,top-dir*7,v-4,'#4ca633',2)
   }
  }else if(regrow>0)cane(x,split,0,R(regrow*height),true);
  if(f>7&&f<12)burst(x,split,(f-7)/5,Y,11,16,10);
  if(f>13&&f<20)for(let j=0;j<6;j++){
   const q=(f-13)/7;b(x+dir*(j*5+q*8),base-5-j%2*9+q*9,3,1,j%2?'#94d34a':Y)
  }
 }
 // A single fast unsheathing arc across the line of cut points.
 if(f>=6.5&&f<10){
  const r=(f-6.5)/3.5,edge=R((reach*2+20)*r)-reach-10;
  for(let j=0;j<reach;j++){
   const u=edge-j,v=R(34-11*u/reach+4*Math.sin(u*.042));
   b(240+u,v,2,j<8?4:j<reach*.54?2:1,j>reach*.66?'#4ac4fa':j>reach*.2?A:W)
  }
  star(240+edge,34-11*edge/reach,W,5)
 }
 o(player,50,8,1,I);stageGuest(d,player,50,0,(f<12?1:-1)*sin(run*PI)*3,sin(t*7)*sin(run*PI));
 if(f>13&&f<19)glint(player,29,13,A,4)
}
function gustStage(d){
 const {o,p,b,l,path,glint,f,t,ease,tween,compact,I,Y,W,A}=d;
 const {cos,sin,PI,round:R}=Math;
 const x=240,y=20+R(2*sin(t)),travel=d.portrait?60:compact?69:110;
 const q=ease(tween(f,1,7))*(1-ease(tween(f,17,22)));
 const breath=ease(tween(f,10,12))-ease(tween(f,15,18));
 const danger=compact?51:84;
 // An amber central disk expands into the marked side of the gilded ring.
 if(q>.02){
  const r=R(danger*(.78+.22*q));
  o(x,39,r,10,f>10?'#ffc146':'#cf7628');
  o(x,39,r-2,9,breath>.3?'#f99a1a':'#a8591f');
  for(let j=0;j<3;j++){
   const z=(f/6+j/3)%1;
   for(let i=0;i<60;i++){
    const a=PI*i/30;
    b(x+cos(a)*r*z,39+sin(a)*9*z,2,1,breath>.5?'#ffe489':'#e39429')
   }
  }
 }
 // Light runs around the stained-glass edge of the circular platform.
 for(let j=0;j<8;j++){
  const a=PI*d.phase(j*3),u=240+R((d.portrait?76:151)*cos(a)),v=44+R(15*sin(a));
  b(u-2,v,5,1,j%2?A:Y);b(u,v-1,1,3,W)
 }
 const visitors=d.portrait?[-68,-31,33,66]:compact?[-74,-31,33,73]:[-125,-87,-60,-33,30,61,90,127];
 for(let i=0;i<visitors.length;i++){
  const k=visitors[i],hit=Math.abs(k)<danger;
  if(hit&&f>16&&f<22)continue;
  const v=hit?ease(tween(f,11,16))-ease(tween(f,21,24)):0;
  const u=240+k+Math.sign(k)*v*(compact?77:124);
  const z=38+(i%3)*4-18*sin(PI*v)+13*v;
  if(v<.1)o(u,z,5,1,'#210e24');
  stageGuest(d,u,z,i+1,v*4*Math.sign(k),hit?sin(t*4):0);
 }
 // A round pink, tusked puffer above the floor, with horns, ears and tail.
 const swell=R(3*ease(tween(f,5,10))*(1-ease(tween(f,10,13))));
 const r=17+swell,dark='#572038',shadow='#aa3255',body='#e76483',light='#ff9a9a';
 o(x,38,19,2,'#6222389e');
 path([[x-11,y+1],[x-19,y+3],[x-22,y-3],[x-27,y-4],[x-28,y-1]],dark,3);
 path([[x-11,y+1],[x-19,y+3],[x-22,y-3],[x-27,y-4],[x-28,y-1]],body,2);
 for(let s of [-1,1]){
  const u=x+s*10;
  p([[u,y-8],[x+s*24,y-14],[x+s*20,y-2],[u,y+3]],dark);
  p([[u,y-7],[x+s*22,y-12],[x+s*19,y-4],[u,y]],light);
  const k=R(2*cos(t*2+s));
  o(u,y+10+k,4,5,dark);o(u,y+9+k,3,4,shadow);b(u-1,y+11+k,3,3,'#533249')
 }
 o(x,y,r+1,14+swell,dark);o(x,y,r,13+swell,shadow);
 o(x-1,y-2,r-1,11+swell,body);o(x-4,y-6,r-7,6,light);
 for(let j=0;j<3;j++)b(x-10+j*4,y-9+j%2,2,2,'#ffd4a1');
 for(let s of [-1,1]){
  const u=x+10*s;
  const horn=[[u-s*3,y-9],[u+s*3,y-11],[u+s*7,y-16],[u+s*7,y-9],[u+s*3,y-6],[u-s*2,y-6]];
  p(horn,dark);path(horn,dark);
  p([[u-s*2,y-9],[u+s*4,y-10],[u+s*6,y-14],[u+s*5,y-9],[u,y-7]],Y);
  o(u,y+5,4,4,shadow);o(x+s*6,y-2,3,3,dark);o(x+s*6,y-2,2,2,Y);b(x+s*6-1,y-4,2,3,I);
  l(x+2*s,y-4,x+10*s,y-8,dark,2);
  p([[x+6*s,y+8],[x+12*s,y+9],[x+14*s,y-2],[x+10*s,y+4]],dark);
  p([[x+7*s,y+7],[x+11*s,y+8],[x+13*s,y],[x+10*s,y+5]],Y)
 }
 o(x,y+6,7,4+R(3*breath),dark);o(x,y+3,6,3,'#b72d51');o(x,y+2,5,2,'#ff998b');
 for(let s of [-1,1])b(x+2*s-1,y+1,2,3,dark);
 if(breath>.02){
  o(x,y+8,5,3,I);b(x-2,y+9,5,1,'#e7497e');
  for(let i=0;i<10;i++){
   const v=(f*.26+i*.27)%1,sign=i%2?1:-1;
   const at=z=>[240+sign*(6+z*(danger+11)),y+9+z*(i%3*5+9)+4*sin(PI*z+i)];
   const arc=[];
   for(let j=0;j<8;j++)arc.push(at(Math.max(0,v-j*.031)));
   path(arc,i%3?W:A,i%3?1:2)
  }
 }
 const move=ease(tween(f,2,8))-ease(tween(f,18,24)),hx=240+R(12+(travel-12)*move);
 o(hx,51,7,1,I);stageGuest(d,hx,51,0,2*sin(move*PI),sin(t*7)*sin(move*PI));glint(hx,33,15,A)
}
