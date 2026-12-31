// Native pixel grid shared by the portrait, the race strip and ImGui sprite sheets.
// Each point is an integer texel. The two feet take opposite phases of a 12-pose gait.
function inkGrid(w,h){
 const d=pixel(w,h),{g,box:rect,oval:ellipse,poly:shape}=d,rd=Math.round;
 const b=(x,y,w,h,col)=>{if(rd(w)>0&&rd(h)>0)rect(rd(x),rd(y),rd(w),rd(h),col)};
 const p=(pts,col)=>shape(pts.map(([x,y])=>[rd(x),rd(y)]),col);
 const o=(x,y,r,s,col)=>{r=rd(r);s=rd(s);if(s<1)return b(x-r,y,2*r+1,1,col);ellipse(rd(x),rd(y),r,s,col)};
 function l(x,y,X,Y,col,size=1){
  x=rd(x);y=rd(y);X=rd(X);Y=rd(Y);
  let dx=Math.abs(X-x),ax=x<X?1:-1,dy=-Math.abs(Y-y),ay=y<Y?1:-1,err=dx+dy;
  for(;;){b(x,y,size,size,col);if(x===X&&y===Y)break;const twice=2*err;if(twice>=dy){err+=dy;x+=ax}if(twice<=dx){err+=dx;y+=ay}}
 }
 const path=(a,col,k=1)=>{for(let i=1;i<a.length;i++)l(...a[i-1],...a[i],col,k)};
 const ring=(x,y,w,h,col)=>{b(x,y,w,1,col);b(x,y+h-1,w,1,col);b(x,y,1,h,col);b(x+w-1,y,1,h,col)};
 const star=(x,y,col,n=2)=>{b(x-n+1,y,n*2-1,1,col);b(x,y-n,1,n*2+1,col)};
 const cut=(x,y,w,h,col,d=2)=>{b(x+d,y,w-d*2,h,col);b(x,y+d,w,h-d*2,col);for(let i=1;i<d;i++){b(x+i,y+d-i,w-2*i,i,col);b(x+i,y+h-d,w-2*i,i,col)}};
 return {...d,b,p,o,l,path,ring,star,cut};
}
const birdFrames=new Map();
// Coordinates of hock, ball of foot, toe angle. During stance the toes stay on y=50.
const legPose=[
 [28,36,39,46,0],[25,37,34,46,0],[22,38,29,46,0],[19,37,24,46,0],
 [16,36,19,45,-1],[13,34,13,43,-1],[12,32,8,38,-1],[14,32,10,35,1],
 [17,33,17,38,1],[21,34,27,41,0],[25,33,36,41,0],[29,34,42,43,0]
];
function raceSprite(frame=0,ride=true,ready=false){
 const f=(frame%12+12)%12,index=(ride?0:ready?24:12)+f;
 if(birdFrames.has(index))return birdFrames.get(index);
 const {g,c,b,p,o,l,path}=inkGrid(64,54);
 const line='#261827',shade='#633638',umber='#914936',red='#b86437',rust='#d98539',gold='#eaa444',lit='#ffc966',lemon='#ffe296',sun='#fff3bc';
 const bounce=ride?[0,1,2,1,0,-1][f%6]:f>=4&&f<=8?1:0;
 const wing=ride?[0,0,1,2,2,1,0,0,1,2,2,1][f]:0;
 const dark='#302737',steel='#514458',glint='#837284',toe='#b99b88';
 function leg(k,far){
  const [x,y,u,v,angle]=ride?legPose[k]:far?[21,36,23,46,0]:[26,36,33,46,0];
  const start=far?25:29,K=far?'#47374d':'#63576b';
  const hip=26+bounce,heel=y+Math.round(bounce/2);
  const joint=[[start-2,hip-1],[x-2,heel-2],[u-2,v-1]];
  path(joint,line,5);
  path([[start-1,hip-1],[x-1,heel-1],[u-1,v]],K,3);
  l(x,heel,u,v,far?'#807183':'#b6a2a4');
  for(let j=2;j<8;j+=2)b(x+(u-x)*j/9-1,heel+(v-heel)*j/9,2,1,dark);
  o(x,heel,2,2,dark);b(x,heel-1,2,1,far?steel:glint);
  const endX=u+(angle===1?3:angle===-1?(v>42?2:-4):8),endY=v+(angle===1?8:angle===-1?Math.min(50-v,7):4);
  p([[u-2,v],[u+1,v-1],[endX-1,endY-2],[endX+1,endY],[endX-2,endY-1],[endX-5,endY],[u-4,v+3],[u-1,v+1]],line);
  l(u-1,v,u+1,v+2,K,2);
  l(u,v+1,endX-1,endY-2,K);l(u-1,v+1,endX-4,endY-1,K);
  b(u-2,v+1,3,2,K);b(endX-1,endY-2,2,1,far?glint:toe);
  b(u,v,2,1,far?steel:glint);
  const highlight=far?'#8e7a84':'#c4aca1';
  if(!angle){b(u-3,v+2,12,2,line);b(u-3,v+2,8,1,K);b(u+4,v+2,3,1,highlight);
   b(u+1,v+3,4,1,steel);b(u+3,v+4,2,1,highlight);b(u-3,v+3,1,1,glint);b(u+8,v+3,1,1,toe)}
  else {l(u,v+1,endX-1,endY-2,far?steel:glint);b(endX,endY-1,1,1,highlight)}
  // The upper leg is feathered down to the hock.
  p([[start-5,hip-5],[start+7,hip-6],[start+5,hip+2],[x+2,heel+1],[x-3,heel],[x-4,heel+1],[x-4,heel-3],[start-5,hip+1]],line);
  p([[start-4,hip-4],[start+5,hip-4],[x+1,heel],[x-1,heel-1],[x-3,heel],[x-3,heel-3]],far?umber:rust);
  if(far)l(x-1,heel-1,start,hip+1,red);else path([[x-3,heel-3],[x-1,heel-4],[x+1,heel-2],[x+4,heel-5]],red);
 }
 leg((f+6)%12,true);leg(f,false);
 g.save();g.translate(0,bounce);
 const tail=ride?[0,1,2,1,0,-1][(f+5)%6]:0;
 // Brown-tipped, swept, separate tail plumes.
 for(const [a,z,m,j,color] of [[5,21,10,17,rust],[2,16,8,13,red],[2,10,9,9,gold],[6,5,13,6,lit]]){
  const q=z+tail,t=j+tail;
  p([[21,23],[13,t+2],[m,t+1],[a,q],[m-3,t-1],[m+2,t-1],[16,t+1],[21,17]],line);
  p([[19,21],[12,t+1],[m,t],[a+2,q],[m+1,t],[16,t+2],[21,18]],umber);
  p([[20,22],[m+1,t],[16,t+3],[20,17]],color);
  path([[a+2,q],[m,t],[m+2,t]],red);
 }
 path([[14,14+tail],[19,17],[22,18]],lit);b(16,16,2,1,sun);
 p([[14,17],[20,15],[27,15],[36,17],[43,21],[43,27],[39,31],[34,32],[28,30],[22,29],[16,24]],line);
 p([[14,17],[22,16],[29,16],[39,19],[42,23],[41,28],[37,31],[33,31],[24,28],[17,23]],red);
 p([[16,17],[28,16],[38,18],[42,23],[40,29],[36,30],[28,27],[21,24]],gold);
 p([[17,17],[25,16],[32,17],[27,18],[20,19]],lemon);
 g.save();g.translate(0,wing-1);
 p([[31,21],[31,25],[27,28],[22,28],[16,26],[19,25],[13,24],[16,23],[11,20],[15,20],[11,17],[16,17],[18,16],[25,16],[30,18]],shade);
 p([[30,21],[29,25],[25,27],[19,26],[23,25],[16,24],[20,23],[14,21],[18,21],[15,18],[23,16],[28,18]],red);
 p([[30,21],[26,25],[21,24],[24,23],[18,22],[21,21],[16,19],[23,17],[28,18]],rust);
 p([[30,20],[27,23],[24,21],[19,20],[23,17],[28,18]],gold);
 path([[20,18],[25,17],[28,18],[29,19]],lit);b(23,18,4,1,lemon);
 path([[17,20],[21,22],[25,22]],gold);b(24,24,3,1,'#ac5631');b(19,23,3,1,umber);b(25,26,3,1,umber);
 g.restore();
 // At the start line the neck is already leaning forward, with both feet planted.
 const lean=ride?[0,-1,0,1,2,1][f%6]-2:ready?-2:-6, headX=45+lean,headY=(ride||ready?9:5)+(ride?[0,0,-1,-1,0,1][f%6]:0);
 // The breast and neck join in a smooth S, with a small narrow skull.
 p([[31,18],[35,17],[38,15],[headX-1,headY+1],[headX+6,headY+2],[45,18],[43,25],[41,29],[38,31],[35,31]],line);
 p([[30,20],[36,17],[39,15],[headX,headY+1],[headX+5,headY+2],[44,18],[42,25],[40,29],[37,30],[33,29]],rust);
 p([[31,21],[36,18],[40,16],[headX+1,headY+2],[headX+4,headY+2],[43,19],[41,26],[38,29],[34,29],[32,27]],lit);
 path([[40,26],[42,21],[43,17],[headX+4,headY+3]],lemon);b(34,28,4,1,lemon);b(33,24,2,1,gold);b(38,21,1,2,gold);
 g.save();g.translate(headX,headY);
 p([[5,-4],[-2,-4],[-6,-2],[-3,-2],[-8,1],[-5,1],[-7,4],[-3,3],[-4,6],[1,4],[7,2]],line);
 p([[4,-3],[-2,-3],[-1,-2],[-6,0],[-2,0],[-5,2],[0,1],[-3,4],[2,3],[6,1]],umber);
 p([[-3,-2],[2,-4],[8,-4],[11,-2],[14,-1],[15,2],[14,4],[12,2],[6,3],[2,4],[-1,3],[0,1]],line);
 p([[-3,0],[1,-3],[7,-3],[11,-1],[11,1],[7,2],[3,3],[0,2]],gold);
 p([[0,-2],[4,-3],[7,-3],[11,-1],[8,-1],[4,0],[1,2]],lit);
 b(3,-3,4,1,sun);b(1,-2,2,1,lemon);b(7,1,3,1,lemon);b(4,2,2,1,lemon);b(4,4,3,1,red);b(3,3,2,1,rust);
 p([[10,-1],[13,0],[14,1],[14,3],[12,1],[10,1]],rust);b(10,1,4,1,umber);b(12,0,2,1,lemon);b(10,-1,2,1,lemon);
 if(ride||f!==9){b(5,-1,3,2,line);b(5,0,2,1,shade);b(7,-1,1,1,sun)}else b(5,0,3,1,umber);
 b(-4,-2,4,1,red);b(-3,0,3,1,red);b(-1,-1,3,1,rust);b(-1,3,2,1,rust);
 g.restore();g.restore();
 birdFrames.set(index,c);return c;
}
function birdMedal(){
 const {c,g,star,b}=inkGrid(44,44);
 g.drawImage(raceSprite(11,true),0,0,64,54,0,3,44,37);
 b(14,40,22,1,'#9b6445');b(10,39,16,1,'#f6ce83');b(3,34,7,1,'#fbd68e');star(8,25,'#ffe596');
 return c.toDataURL()
}
