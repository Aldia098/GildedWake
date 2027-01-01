// The mark, currency, race and breeding artwork retain their original grids.
function sprite(id){
 const key='i'+id;if(assetCache[key])return assetCache[key];
 if(id==='bird')return assetCache[key]=birdMedal();
 const tile=atelier.icon(id);if(tile)return assetCache[key]=tile.toDataURL();
 const {c,box:b,poly:p,oval:o,spark}=pixel(40,40);
 const I='#10172c',T='#ff9759',G='#ffcb59',Y='#fff2a0',W='#fffbed',A='#80fee1',C='#a95139';
 const bar=(x,y,X,Y,col,w=1)=>{let d=Math.max(1,Math.abs(X-x),Math.abs(Y-y));for(let i=0;i<=d;i++)b(x+(X-x)*i/d,y+(Y-y)*i/d,w,w,col)};
 const star=(x,y,col=Y)=>p([[x,y-6],[x+2,y-2],[x+6,y-2],[x+3,y+1],[x+4,y+5],[x,y+3],[x-4,y+5],[x-3,y+1],[x-6,y-2],[x-2,y-2]],col);
 if(id==='mgp'||id==='gil'){
  const m=id==='mgp',[face,hi,edge,shine,side]=m?['#b9bb83','#edeba7','#666941','#fffdd9','#3e4b40']:['#ffbf48','#ffe383','#ad5928','#fffac4','#6f3826'];
  o(20,20,19,19,I);o(20,21,17,17,side);o(20,18,17,17,edge);o(20,18,16,16,hi);o(20,19,15,15,face);
  for(let i=0;i<24;i++){let a=i*Math.PI/12;b(19+Math.sin(a)*13,18+Math.cos(a)*13,2,2,i<6||i>18?edge:hi)}
  o(20,19,12,12,edge);o(20,20,11,11,hi);o(20,19,10,10,face);
  if(m){
   p([[14,11],[26,11],[23,18],[23,20],[26,27],[14,27],[17,20],[17,18]],edge);
   b(14,11,13,3,edge);b(14,24,13,3,edge);b(15,12,11,1,hi);b(16,25,9,1,hi);
   p([[17,14],[23,14],[21,18],[21,20],[23,24],[17,24],[19,20],[19,18]],face);b(17,18,7,2,edge);b(17,20,7,1,hi);
   bar(15,11,11,14,edge);bar(25,25,29,22,edge);bar(15,25,11,22,edge);bar(25,11,29,14,edge)
  }else{p([[14,28],[18,25],[17,22],[14,21],[14,18],[12,18],[15,15],[16,12],[20,10],[25,12],[27,18],[24,23],[26,27],[24,29]],edge);b(15,16,2,1,hi);b(18,13,6,2,face);b(22,18,2,5,face)}
  b(14,3,9,2,shine);b(9,6,3,2,shine);spark(8,9,shine);b(25,31,3,1,hi)
 }else if(id==='egg'){
  for(const [dx,dy,r,ry] of [[0,4,13,13],[0,-2,11,13],[0,-7,8,10]]){
   o(20+dx,21+dy,r,ry,I)
  }
  o(20,25,11,11,T);o(20,18,9,11,T);o(20,12,6,6,T);o(19,22,10,11,Y);o(19,16,8,10,Y);o(17,16,4,6,W);
  b(23,11,3,4,G);b(25,20,3,5,C);b(22,21,7,3,C);b(13,24,4,4,T);b(18,30,5,3,G);spark(7,10,A);spark(34,13,Y)
 }else{star(20,20)}
 return assetCache[key]=c.toDataURL()
}
const img=(id,px=64)=>`<img src="${sprite(id)}" width="${px}" height="${px}" class="pixel ${id}" alt="">`;
