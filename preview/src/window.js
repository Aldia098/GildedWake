// A real resizable panel. Reflow at the same breakpoints as the standalone page.
const frame=$('#guide-frame'),frameGrip=$('#resize-main');
let desiredFrame=null,frameDrag=null;
function scrollHome(){
 $('#window-content').scrollTop=0
}
function applyFrame(next){
 const wasWide=isWide();
 desiredFrame=next;
 if(!next){
  frame.removeAttribute('data-sized');frame.removeAttribute('style')
 }else{
  const pad=10,maxWidth=Math.max(1,document.documentElement.clientWidth-pad*2),maxHeight=Math.max(1,innerHeight-pad*2);
  const w=Math.round(Math.min(maxWidth,Math.max(320,next.width)));
  const h=Math.round(Math.min(maxHeight,Math.max(240,next.height)));
  const left=Math.round(Math.max(pad,Math.min(next.left,maxWidth+pad-w)));
  const top=Math.round(Math.max(pad,Math.min(next.top,maxHeight+pad-h)));
  frame.dataset.sized='';
  Object.assign(frame.style,{left:left+'px',top:top+'px',width:w+'px',height:h+'px'});
  frame.style.setProperty('--guide-height',h+'px')
 }
 if(closed||minimized)return;
 if(!s.page&&wasWide!==isWide())draw();
 else animateGuide(true)
}
function resetFrame(){
 applyFrame(null)
}
function stretchFrame(base,dx,dy){
 // The top left stays fixed during drag. The grip always remains inside the viewport.
 const {left,top,width,height}=base;
 applyFrame({left,top,width:Math.min(width+dx,document.documentElement.clientWidth-left-10),
   height:Math.min(height+dy,innerHeight-top-10)})
}
function endFrameDrag(cancel=false){
 if(!frameDrag)return;
 const saved=frameDrag;
 frameDrag=null;frame.removeAttribute('data-drag');
 if(frameGrip.hasPointerCapture(saved.id))frameGrip.releasePointerCapture(saved.id);
 if(cancel)applyFrame(saved.prior)
}
frameGrip.addEventListener('pointerdown',ev=>{
 if(frameDrag||ev.button!==0||!ev.isPrimary||minimized||closed||popup)return;
 ev.preventDefault();
 frameDrag={id:ev.pointerId,x:ev.clientX,y:ev.clientY,base:$('#app').getBoundingClientRect(),prior:desiredFrame};
 frame.dataset.drag='';
 frameGrip.setPointerCapture(ev.pointerId)
});
frameGrip.addEventListener('pointermove',ev=>{
 if(ev.pointerId!==frameDrag?.id)return;
 const dx=ev.clientX-frameDrag.x,dy=ev.clientY-frameDrag.y;
 if(!frameDrag.moved&&Math.abs(dx)+Math.abs(dy)<2)return;
 frameDrag.moved=true;
 stretchFrame(frameDrag.base,dx,dy)
});
for(const event of ['pointerup','pointercancel','lostpointercapture']){
 frameGrip.addEventListener(event,ev=>{
  if(ev.pointerId===frameDrag?.id)endFrameDrag(event==='pointercancel')
 })
}
frameGrip.addEventListener('dblclick',resetFrame);
frameGrip.addEventListener('keydown',ev=>{
 const step=ev.shiftKey?8:32;
 const delta={ArrowRight:[step,0],ArrowLeft:[-step,0],ArrowUp:[0,-step],ArrowDown:[0,step]}[ev.key];
 if(!delta&&!['Home','Enter',' '].includes(ev.key))return;
 ev.preventDefault();ev.stopPropagation();
 if(delta)stretchFrame($('#app').getBoundingClientRect(),...delta);else resetFrame()
});
window.addEventListener('keydown',ev=>{
 if(frameDrag&&ev.key==='Escape'){ev.preventDefault();ev.stopPropagation();endFrameDrag(true)}
},true);
window.addEventListener('blur',()=>endFrameDrag());
window.addEventListener('resize',()=>{
 if(desiredFrame)applyFrame(desiredFrame)
});
