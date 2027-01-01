// Offline pixel sheets. Pages and native export share one edition. No async decode or
// image loading in the drawing path, including the first frame of a resized window.
function atelierBook(edition){
 const {icons,props}=edition,cache=new Map();
 function texture(id,sheet){
   if(cache.has(id))return cache.get(id);
   if(!sheet)throw Error('Unknown sheet '+id);
   const [w,h,dyes,plane]=sheet,palette=atob(dyes),indices=atob(plane);
   const {g,c}=pixel(w,h),buf=g.createImageData(w,h);
   for(let i=0;i<w*h;i++){
     const n=indices.charCodeAt(i);if(!n)continue;
     for(let j=0;j<3;j++)buf.data[4*i+j]=palette.charCodeAt((n-1)*3+j);
     buf.data[4*i+3]=255;
   }
   g.putImageData(buf,0,0);cache.set(id,c);return c
 }
 return {icon:id=>icons[id]?texture(id,icons[id]):null,part:id=>texture('prop-'+id,props[id])}
}
const atelier=atelierBook(/*ATELIER*/);
function sceneBits(id){return id==='lotto'||id==='scratch'?16:8}
