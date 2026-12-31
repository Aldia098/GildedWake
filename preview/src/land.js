// The framed preview is the master artwork. The wide view extends its landscape
// sideways, then resolves to the same 480 × 58 pixel grid in both renderers.
function courseBackdrop(track){
 const course=track%4,key='backdrop'+course;
 if(!assetCache[key]){
  const {c,g}=inkGrid(480,58);
  g.imageSmoothingEnabled=false;
  g.drawImage(frameArt(coursePosters[course],0,true),0,0,480,58);
  assetCache[key]=c
 }
 return assetCache[key]
}
function panorama(track){
 return assetCache['road'+track%4]??=courseBackdrop(track).toDataURL()
}
// Only the environment moves on this clock. Race distance comes from the session.
function courseAtmosphere(course,f){
 const {c,b,star}=inkGrid(480,58);
 const tau=Math.PI/12;
 if(course===0){
  for(let i=0;i<31;i++){
   const x=(i*89+21)%480,y=(i*7)%10,t=(f+i*11)%24;
   if(t===1&&i%4===1)star(x,y,'#ffe0a5',2);
   else if(t<4)b(x,y,1,1,'#fffbe3')
  }
  for(let i=0;i<14;i++){
   const t=(f+11*i)%24,x=(52+i*147)%480-t,y=31-(i%5)-Math.round(Math.sin(t*Math.PI/24)*2);
   if(t<20)b(x,y,1+Math.min(t,20-t)/2,1,i%2?'#bc5852':'#9c4853');
   if(t>6&&t<16)b(x+8,y-2,2,1,'#f29966')
  }
 }else if(course===1){
  for(let i=0;i<49;i++){
   const t=(f+17*i)%24,x=(i*53)%480,y=24+(i*13)%10;
   if(t<11)b(x+Math.floor(t*.4),y,1+Math.min(t,11-t),1,i%3?'#77e8e2':'#ecffff');
   if(t===3&&i%4===0)star(x+2,y,'#fffbe4',2)
  }
 }else if(course===2){
  // Light caught between the vines, and two tones of windblown leaves.
  for(let i=0;i<34;i++){
   const t=(f+i*7)%24,x=i*109%480+2*Math.cos(t*tau),y=10+i*17%21+2*Math.sin(t*tau);
   if(t<15)b(x,y,1,1,'#d3fc89');
   if(t>=4&&t<=6)star(x,y,t===5?'#ffffd6':'#faffb0',t===5?2:1)
  }
  for(let i=0;i<16;i++){
   const t=(f+11*i)%24;if(t>=21)continue;
   const x=(i*117+23)%480+Math.cos(t*.34+i)*4-t*.32,y=8+i%6+t;
   b(x,y,1+(t%9<6),1,i%3?'#90c95d':'#d3fc89');
   if(t%9<4)b(x+1,y-1,1,1,'#62b855')
  }
 }else{
  for(let i=0;i<68;i++){
   const t=(f+7*i)%24;
   if(t<6)star((i*79+4)%480,2+i*5%24,t===3?'#fff6cc':'#ffbf7a',t===3?2:1)
  }
 }
 return c
}
// The foot, contact shadow and material in front of the pole stay still.
// All window sizes use the same ground contact, only the cloth changes frame.
const poleWidth=36,poleCenter=8;
function plantCourseFlag(d,course,x,y,clothTop,f,finish){
 const {g,b,l,p,o}=d;
 const [,dirt,mid,light,shade,post,top]=coursePalette[course];
 const ink='#1c152b',cream='#fff5d7',gold='#ffc666';
 // Perspective paint starts just beneath the stake. Only the finish gets checks.
 const deep=d.c.height>64,tile=deep?3:2,rows=deep?8:4;
 g.save();g.globalAlpha=finish?.86:.74;
 for(let j=0;j<rows;j++){
  const yy=y+3+tile*j,edge=x-(deep?Math.round(j*1.35):j);
  if(finish){
   for(let i=-1;i<=1;i++)b(edge+i*tile,yy,tile,tile,(i+j)%2?ink:cream)
  }else{
   const xx=x-(deep?Math.round(j*.75):j);
   b(xx,yy,2,tile,'#40dcc3');b(xx+2,yy,1,tile,'#b1fff0')
  }
 }
 g.globalAlpha=.60;
 p([[x-2,y],[x+2,y-1],[x+16,y+3],[x+12,y+4],[x+8,y+2],[x+3,y+2]],shade);
 g.restore();
 o(x+1,y,6,2,shade);b(x-5,y-1,10,1,mid);
 b(x-1,clothTop-2,3,y-clothTop+3,ink);
 b(x,clothTop-2,1,y-clothTop-2,gold);
 b(x-1,y-7,1,5,post);
 // An iron ferrule and a brass collar, partially buried.
 b(x-2,y-5,5,6,ink);b(x-1,y-4,3,4,post);
 b(x-2,y-5,5,1,'#b67038');b(x-1,y-5,3,1,gold);b(x-1,y-4,1,2,'#e69640');
 b(x-3,y,7,2,mid);b(x-2,y,4,1,light);b(x+2,y+1,2,1,dirt);
 if(course===2){
  for(const [dx,h]of [[-5,3],[-4,5],[-2,2],[3,3],[6,4],[7,2]]){
   const a=dx<0?-3:3;l(x+a,y+1,x+dx,y-h,dx%2?mid:light);
   b(x+dx,y-h,1,1,top)
  }
  b(x-4,y+1,4,1,mid);b(x-2,y+2,3,1,light);b(x+4,y,2,1,light)
 }else if(course===3){
  b(x-5,y,11,2,post);b(x-4,y,9,1,light);b(x-2,y,4,1,top);
  b(x+6,y+1,2,1,mid)
 }else{
  // Shallow sand ridges on the coast, a chipped stone lip in the canyon.
  p([[x-5,y+1],[x-3,y-2],[x-1,y-2],[x+1,y+1],[x+3,y-1],[x+5,y-1],[x+7,y+2],[x-5,y+2]],mid);
  b(x-4,y-1,3,1,light);b(x-3,y-2,2,1,course===1?top:light);
  b(x+2,y,3,1,light);b(x+3,y-1,1,1,top);b(x-1,y+1,3,1,post);
  if(course===1){b(x-6,y+2,6,1,light);b(x+5,y+2,5,1,mid);b(x+7,y,3,1,top)}
  else{b(x+8,y,2,1,mid);b(x+5,y+2,2,1,light);b(x-5,y+3,3,1,mid)}
 }
 o(x,clothTop-2,2,2,ink);o(x,clothTop-2,1,1,gold);b(x,clothTop-3,1,1,cream);
 b(x+1,clothTop,1,2,gold);b(x+1,clothTop+10,1,2,gold);
 const length=deep?15:21;
 for(let i=0;i<length;i++){
  const a=i*.37-f*Math.PI/12,yy=clothTop+Math.round(1.75*i/length*Math.sin(a)),xx=x+2+i;
  if(finish){
   b(xx,yy-1,1,14,ink);
   for(let j=0;j<4;j++)if((Math.floor(i/3)+j)%2===0)
    b(xx,yy+j*3,1,3,Math.cos(a)>.45?'#e4d4d6':cream);
   continue
  }
  // A split tail and bold right arrow remain distinct at small sizes or in grey.
  const notch=Math.max(0,i-length+6),lit=Math.cos(a)>.35;
  b(xx,yy-1,1,8-notch,ink);
  b(xx,yy+5+notch,1,8-notch,ink);
  for(let j=0;j<12;j++){
   if(j>=6-notch&&j<6+notch)continue;
   const u=i-(deep?1:3),r=Math.floor(Math.abs(j-5.5));
   const arrow=(r<=1&&u>=1&&u<=7)||(r<=4&&u>=7-r&&u<=9-r);
   const color=arrow?'#fffce4':j===0?'#94ffde':j>=10?'#075462':lit?'#079b94':'#087078';
   b(xx,yy+j,1,1,color)
  }
 }
}
function courseFlag(course,f,finish){
 const d=inkGrid(poleWidth,58);
 plantCourseFlag(d,course,poleCenter,46,finish?6:21,f,finish);
 return d.c
}
