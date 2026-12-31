// Pixel graphics drawn locally. All coordinates are in the original low-resolution grid.
function pixel(w,h){
 const c=document.createElement('canvas');c.width=w;c.height=h;
 const g=c.getContext('2d',{willReadFrequently:true});g.imageSmoothingEnabled=false;
 function box(x,y,a,b,color){g.fillStyle=color;g.fillRect(Math.round(x),Math.round(y),a,b)}
 function oval(x,y,a,b,color){
  for(let yy=-b;yy<=b;yy++){const dx=Math.round(a*Math.sqrt(1-yy*yy/(b*b)));box(x-dx,y+yy,dx*2+1,1,color)}
 }
 function poly(p,color){
  let min=Math.min(...p.map(q=>q[1])),max=Math.max(...p.map(q=>q[1]));
  for(let y=min;y<max;y++){
   const cuts=[];for(let i=0;i<p.length;i++){
    const [x0,y0]=p[i], [x1,y1]=p[(i+1)%p.length];
    if((y0<=y&&y<y1)||(y1<=y&&y<y0))cuts.push(Math.round(x0+(y-y0)*(x1-x0)/(y1-y0)));
   }
   cuts.sort((a,b)=>a-b);for(let k=1;k<cuts.length;k+=2)box(cuts[k-1],y,cuts[k]-cuts[k-1]+1,1,color)
  }
 }
 const spark=(x,y,v)=>{box(x-1,y,3,1,v);box(x,y-2,1,5,v)};
 return {c,g,box,oval,poly,spark};
}
const assetCache={};
