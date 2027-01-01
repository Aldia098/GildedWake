// A spelling attack, played over a single 48-pose loop. The word, key
// travel, charged shot and hit all read the same clock, including stills.
const duelWord='SPARK';
const duelGlyphs={
 S:[15,16,16,14,1,1,30],P:[30,17,17,30,16,16,16],A:[14,17,17,31,17,17,17],
 R:[30,17,17,30,20,18,17],K:[17,18,20,24,20,18,17]
};
function duelLetter(d,k,x,y,ink,scale=1){
 duelGlyphs[k].forEach((bits,row)=>{
  for(let j=0;j<5;j++)if(bits&(16>>j))d.b(x+j*scale,y+row*scale,scale,scale,ink)
 })
}
function duelTiming(f){
 const hits=[1,3.5,6,8.5,11];
 const index=hits.findLastIndex(q=>f>=q),age=index<0?Infinity:f-hits[index];
 const entered=f>=21?0:hits.filter(q=>f>=q+1.5).length;
 return {index,age,entered,release:14,impact:17}
}
function duelKeys(d,beat){
 const {b,cut,trim,compact,glint,Y,I,U,D,G,C,A,W,N}=d;
 const w=compact?7:11,left=240-w*5,top=35;
 const {index,age}=beat;
 // A three-row staggered keyboard. The small engraving uses 3 x 5
 // capitals so even the short layout has the physical key positions.
 const rows=[
  ['QWERTYUIOP',0o25573,0o55775,0o74647,0o65655,0o72222,0o55222,0o55557,0o72227,0o25552,0o65644],
  ['ASDFGHJKL',0o25755,0o74217,0o65556,0o74644,0o34553,0o55755,0o11152,0o55655,0o44447],
  ['ZXCVBNM',0o71247,0o55255,0o34443,0o55552,0o65656,0o57755,0o57555]
 ];
 const width=w*10;
 cut(left-7,top-4,width+14,29,I,4);trim(left-6,top-3,width+12,26,U,3);
 b(left-1,top-1,width+2,22,I);
 let active;
 for(const [row,[str,...masks]] of rows.entries()){
  const u=left+Math.floor(w*(10-str.length)/2),y=top+row*7;
  if(row>0)for(const x of [left,u+str.length*w]){b(x,y,u-left-1,6,D);b(x,y,u-left-1,1,'#9472a1')}
  for(let j=0;j<str.length;j++){
   const x=u+w*j,letter=str[j],on=duelWord[index]===letter&&age<2;
   const down=on&&age<1?1:0,mask=masks[j];
   if(on)active=x+Math.floor(w/2);
   b(x,y+1,w-1,5,on?N:'#7c5d87');
   b(x,y+down,w-1,5,on?A:'#fff0bf');
   if(on){b(x-1,y-1,w+1,1,W);b(x,y+6,w-1,1,A)}
   for(let j=0;j<15;j++)if(mask&(1<<(14-j)))
    b(x+Math.floor((w-4)/2)+j%3,y+down+Math.floor(j/3),1,1,on?I:'#533857')
  }
 }
 for(const x of [left-4,left+width+3]){
  b(x,top+6,1,9,C);b(x,top+7,1,4,index<0?G:Y);glint(x,top+6,x%19,W,2)
 }
 return active
}
function duelPrompt(d,beat,key){
 const {f,compact,b,l,p,cut,star,ease,tween,glint,I,G,Y,W,A,S,U}=d;
 const {index,entered,age,release}=beat;
 const {round:R}=Math;
 const x=compact?281:329,y=2,start=x-29;
 // Clear the card as the shot launches, before it can cross the word.
 const fold=ease(tween(f,release+.5,release+2))-ease(tween(f,21,23.5));
 if(!fold){
  const edge=entered===5?A:G;
  p([[x+8,20],[x+20,20],[x+20,25]],I);
  p([[x+9,19],[x+19,19],[x+19,24]],edge);
  cut(x-37,y-1,75,23,I,3);cut(x-36,y,73,20,edge,3);cut(x-35,y+1,71,18,U,2);
  b(start-1,y+1,61,1,entered===5?W:S);
  for(let j=0;j<duelWord.length;j++){
   const u=start+12*j;
   duelLetter(d,duelWord[j],u,y+3,j<entered?A:j===entered?Y:W,2);
   if(j===entered)b(u,y+18,10,1,Y)
  }
  if(entered===5){glint(x-32,y+2,11,A);glint(x+33,y+17,12,Y)}
 }else if(fold<1){
  const w=R(35*(1-fold)),h=R(8*(1-fold));
  for(const side of [-1,1])for(const end of [-1,1]){
   const u=x+side*w,v=y+10+end*h;
   l(u,v,u-side*Math.min(7,w),v,f<20?A:Y);star(u,v,W,2)
  }
 }
 if(index>=0&&age<1.5){
  // Anchor the rising letter to its key. Only the light travels, so a
  // switch from the leftmost to the rightmost key cannot smear the text.
  const v=28-4*age,goal=start+index*12+5;
  for(let i=0;i<6;i++){
   const q=(age*4-i)/6;
   if(q<=0)continue;
   const u=R(key+(goal-key)*q),h=R(v+(18-v)*q-24*q*(1-q));
   b(u,h,2,1,i?A:W)
  }
  cut(key-5,v-6,11,12,I,2);cut(key-4,v-5,9,10,A,1);
  duelLetter(d,duelWord[index],key-2,v-4,I)
 }else if(index>=0&&age===1.5)star(start+12*index+10,y+3,W,3)
}
// Both boots stay on the terrace. The scarf, hat, casting arm and
// staff pivot independently so the sprite never stretches to aim.
function duelCaster(d,base,beat){
 const {compact,b,p,l,o,cut,gem,t,f,ease,tween,star,I,S,G,Y,W,A,N,E,B,K,P}=d;
 const {sin,cos,round:R,PI}=Math;
 const brace=ease(tween(f,10,13))-ease(tween(f,13,14.5));
 const throwArm=ease(tween(f,13,14.5))-ease(tween(f,17,21));
 const x=base+R(4*throwArm-2*brace),y=35+R(1.3*sin(t*2)+brace+throwArm);
 const teal='#185885',blue='#218cce',red='#ba2642';
 o(base,54,17,2,'#211436');
 for(const foot of [base-6,base+5]){
  l(foot-2,50,x-2,44,I,5);cut(foot-3,49,9,6,I,1);b(foot-2,50,5,3,S);b(foot-2,50,5,1,G);b(foot+2,52,2,1,Y)
 }
 p([[x-6,y],[x+4,y],[x+8,49],[x-5,51],[x-15,49],[x-10,45]],I);
 p([[x-5,y+2],[x+3,y+2],[x+6,48],[x-7,49],[x-12,48]],teal);
 l(x-8,47,x-5,y+5,blue,2);b(x-6,48,12,1,G);b(x-6,y+7,10,2,S);b(x+1,y+7,3,2,G);
 const tail=d.portrait?11:compact?15:21;
 for(let j=0;j<tail;j++){
  const v=y+R(sin(2*t-j*.31)*(1+j*.09))-R(j*(.17+throwArm*.15));
  const depth=Math.min(3,tail-j);
  b(x-6-j,v,1,depth+2,I);b(x-6-j,v+1,1,depth,red);b(x-6-j,v+1,1,1,K)
 }
 cut(x-8,y-11,17,14,I,4);b(x-5,y-7,12,7,'#301734');
 for(const u of [x+1,x+5]){b(u,y-6,2,4,'#fd7f30');b(u,y-6,2,3,Y);b(u,y-6,1,2,W)}
 cut(x-8,y,17,5,I,2);b(x-7,y+1,14,3,red);b(x-6,y+1,12,1,K);b(x+3,y+2,3,1,P);
 // Swept blue cap with a gold band, a feather and a turquoise clasp.
 p([[x-12,y-18],[x-1,y-24],[x+11,y-9],[x-11,y-9],[x-6,y-18]],I);
 p([[x-9,y-18],[x-1,y-22],[x+8,y-10],[x-9,y-10],[x-4,y-18]],blue);
 p([[x-8,y-18],[x-2,y-20],[x-4,y-16],[x-3,y-10],[x-9,y-10],[x-4,y-18]],teal);
 l(x,y-20,x+5,y-13,B);b(x-8,y-13,15,3,G);b(x-6,y-13,10,1,Y);
 cut(x-14,y-11,29,5,I,2);b(x-12,y-10,25,2,blue);b(x-11,y-10,23,1,A);
 const plume=R(1.5*sin(2*t));
 p([[x-5,y-13],[x-14,y-14],[x-19,y-20+plume],[x-11,y-19],[x-7,y-17]],I);
 l(x-15,y-19+plume*.5,x-8,y-15,G,2);b(x-15,y-19+plume,4,1,Y);
 gem(x-6,y-12,3,A);
 // In a narrow window the cast goes over the keyboard. Raising the
 // hand keeps the full staff visible without shrinking the key labels.
 const hx=x+10+R((compact?1:4)*throwArm-2*brace);
 const hy=y+4-R(brace*2+throwArm*(compact?6:3));
 const tipX=hx+R(7+(compact?6:10)*throwArm-5*brace);
 const tipY=hy-(compact?16:12)+R((compact?2:-1)*throwArm);
 l(x+1,y+5,hx-1,hy-2,I,6);l(x+3,y+6,hx-1,hy-1,blue,3);
 const endX=hx-R((tipX-hx)*.7),endY=hy+R((hy-tipY)*.7);
 l(endX-1,endY-1,tipX-1,tipY-1,I,4);l(endX,endY,tipX,tipY,G,2);l(hx,hy,tipX,tipY,Y);
 cut(hx-3,hy-2,7,6,I,2);b(hx-2,hy-1,5,3,G);b(hx-1,hy-1,3,1,W);
 o(tipX,tipY,5,5,I);o(tipX,tipY,4,4,G);o(tipX,tipY,3,3,N);gem(tipX,tipY,3,A);
 const have=beat.entered;
 if(f<beat.release)for(let i=0;i<have;i++){
  const a=t*2+i*2*PI/5,r=8+R(2*cos(a))-3*brace;
  const u=tipX+R(cos(a)*r),v=tipY+R(sin(a)*r);
  b(u-1,v-1,3,3,E);b(u-1,v-1,2,2,A);b(u,v,1,1,W)
 }
 if(f>=12&&f<=15)star(tipX,tipY,W,7-R(Math.abs(f-14)*2));
 return [tipX,tipY]
}
// A clockwork sentry. The far and near vanes fold back on the same
// impact pose as the hit flash. The brass armour reopens as it recovers.
function duelSentry(d,base,beat){
 const {compact,b,l,o,p,cut,path,t,f,ease,tween,glint,I,C,G,Y,W,K,P}=d;
 const {sin,cos,round:R}=Math;
 const a=f-beat.impact;
 const hit=ease(tween(a,0,1))-ease(tween(a,2,6));
 const x=base+R((compact?5:10)*hit+2*sin(t)),y=38+R(1.4*cos(t*2)-5*hit);
 const red='#ac2742',shade='#5e253d';
 o(base,53,14,2,'#261632');
 for(const s of [-1,1]){
  const k=R(4*sin(t*3)-7*hit);
  const end=d.portrait?14:compact?17:24;
  for(let j=2;j>=0;j--){
   const h=y-4+j*4,v=h-2+k+j*2;
   const tip=x+s*(end-3*j);
   p([[x+s*7,h],[tip,v-3],[tip-s,v+4],[x+s*10,h+6],[x+s*6,h+4]],I);
   p([[x+s*9,h+1],[tip-s,v],[tip-s*2,v+3],[x+s*10,h+4]],red);
   l(x+s*9,h+1,tip-s,v,G);l(tip-s*3,v+1,tip-s,v,Y)
  }
  cut(x+9*s-3,y-2,7,7,I,2);cut(x+9*s-2,y-1,5,5,C,1);b(x+9*s-1,y,2,2,Y)
 }
 p([[x-5,y+5],[x,y+15],[x+5,y+5]],I);l(x,y+5,x,y+11,G);
 for(const [r,color] of [[10,I],[9,C],[8,G],[7,shade],[6,I]])o(x,y,r,r,color);
 path([[x-9,y-3],[x-10,y-10],[x-4,y-7],[x,y-12],[x+4,y-7],[x+10,y-10],[x+9,y-3]],I,2);
 p([[x-8,y-4],[x-9,y-8],[x-3,y-5],[x+1,y-10],[x+4,y-6],[x+10,y-8],[x+8,y-3],[x,y-1]],C);
 l(x-8,y-8,x-3,y-5,Y);l(x-3,y-5,x,y-10,G);l(x,y-10,x+4,y-6,Y);l(x+4,y-6,x+9,y-8,G);
 b(x-5,y+7,10,1,G);b(x-3,y+7,5,1,Y);
 if(hit>.45){l(x-4,y-1,x+3,y+4,P,2);l(x-4,y+4,x+3,y-1,P,2)}
 else{
  o(x-1,y+1,5,4,red);o(x-2,y+1,4,3,K);o(x-3,y+1,2,2,Y);b(x-4,y,2,2,W);
  glint(x+4,y-6,4,Y,2)
 }
 return [x,y]
}
function duelShot(d,beat,[start,y],[target,v]){
 const {f,b,o,star,burst,tween,A,E,N,W,Y,G}=d;
 const {cos,sin,round:R,PI}=Math;
 const {release,impact}=beat;
 const q=(f-release)/(impact-release),age=f-impact;
 if(q>=0&&age<=2){
  // The back of the energy trail catches up after the tip hits the target.
  const from=start+R((target-start)*tween(q,.32,1.63));
  const to=start+R((target-start)*Math.min(q,1));
  const height=x=>{
   const k=(x-start)/(target-start);
   return y+R((v-y)*k*k-(d.compact?14:13)*sin(k*PI))
  };
  for(let x=from;x<=to;x++){
   const u=(x-from)/(to-from||1),z=height(x);
   const r=R(1+3*u),s=R(4*sin(u*PI*3)*u);
   b(x,z-r,1,2*r+1,N);b(x,z-r+1,1,2*r-1,E);b(x,z-1,1,2,A);b(x,z+s,1,1,W);
   if(x%6===0)b(x,z+R(6*cos(x+f)),2,1,x%4?Y:A)
  }
  if(q<1){
   const z=height(to);o(to,z,8,6,E);o(to,z,6,5,A);o(to+1,z,4,3,W);
   star(to,z,W,8)
  }
 }
 if(age>=0&&age<6){
  const q=age/6;
  if(age<1.5){
   const r=R(11*(1-age/2));
   o(target,v,r+2,r+2,G);o(target,v,r,r,W);star(target,v,W,15-R(age*6))
  }
  burst(target,v,q,Y,15,d.compact?19:30,19);
  burst(target,v,q*1.35,A,9,d.compact?22:39,24)
 }
}
function typingDuel(d){
 const {compact,f,glint,Y,A}=d,beat=duelTiming(f);
 for(let i=0;i<17;i++)glint((i*73+19)%480,4+(i*7)%42,i*2.3,i%2?Y:A,2);
 const key=duelKeys(d,beat);
 const player=duelCaster(d,d.portrait?180:compact?177:137,beat);
 const enemy=duelSentry(d,d.portrait?296:compact?301:343,beat);
 duelPrompt(d,beat,key);
 duelShot(d,beat,player,enemy)
}
