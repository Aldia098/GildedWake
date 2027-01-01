
// A shallow view across the event floor. The back balcony and fanlights
// stay behind the crowd. The attack warnings are painted over the stage.
function saucerBalcony(d,sunset=false){
 const {o,b,p,gem,I,Y,G,W,A}=d;
 b(0,0,480,64,sunset?'#3e152f':'#271636');
 for(let x of [16,92,157,240,323,388,464]){
  const tall=x===240||x===92||x===388;
  o(x,18,29,24,I);o(x,18,27,22,'#965327');o(x,18,25,20,'#472039');
  b(x-25,16,51,20,'#36192c');
  if(tall){
   roseWindow(d,x,10,12,x!==240);
   for(let s of [-1,1]){
    b(x+s*18-2,4,5,20,'#161635');b(x+s*18-1,5,3,16,'#e38b3a');b(x+s*18,7,1,12,Y)
   }
  }else{
   for(let k=-2;k<=2;k++){
    const u=x+k*8,y=1+Math.abs(k)*3;
    p([[u-3,y+4],[u,y-1],[u+3,y+4],[u+3,24],[u-3,24]],I);
    b(u-2,y+4,5,19-y,['#953c67','#426cb3','#164560','#774991','#a84968'][k+2]);
    gem(u,y+8,3,k%2?A:Y);b(u-2,y+12,1,8,'#b2604a')
   }
  }
  for(let j=0;j<8;j++)b(x-24+j*7,23,3,1,j%2?G:Y)
 }
 for(const x of [51,125,194,286,355,429]){
  brassPier(d,x,-3,34,5,'#451527');gem(x,8,3,'#fc8352');
  b(x-1,13,3,9,'#eb8131');b(x-1,13,1,8,Y)
 }
 for(let x=0;x<480;x++){
  const y=Math.round(23+5*((x-240)/240)**2);
  b(x,y,1,16,'#241428');b(x,y,1,4,'#522e5a');b(x,y,1,1,Y);
  b(x,y+2,1,1,['#f3bb53','#e166a1','#af78ff','#54e7dc','#c6e889'][Math.floor(x/4)%5])
 }
 for(let x of [3,63,180,301,416,476]){
  const v=x<240?-1:1;
  p([[x-4,27],[x-6+v*15,0],[x+6+v*15,0],[x+4,27]],sunset?'#ffc56432':'#91e9ef32');
  p([[x-1,27],[x-3+v*15,0],[x+1+v*15,0],[x+2,27]],sunset?'#ffe6a834':'#bbffff28');
  o(x,28,6,2,I);b(x-3,26,7,1,W)
 }
 for(let x of [0,42,75,109,152,307,361,409,441])audience(d,x,x+29,35,x+47,1);
}
function festivalStage(d,id){
 const {b,o,l,path,gem,I,Y,S,G,A}=d,blade=id===15;
 saucerBalcony(d,blade);
 const colors=['#fb8f58','#eca249','#cbb34e','#30ceaa','#8be9ff','#9d8bd7','#e5568e'];
 // Coloured tiles follow the curve of the rim. The edge remains readable
 // below a bright attack and catches a short reflection on the marble.
 for(let y=34;y<64;y++)for(let x=0;x<480;x+=6){
  b(x,y,6,1,colors[(Math.floor((x+y*.85)/10)+Math.floor(y/6))%7]+(y>55?'55':'36'))
 }
 const rx=blade?145:154;
 o(240,42,rx+50,16,'#44232c');o(240,42,rx+46,15,'#ffe68d');o(240,42,rx+32,14,'#683831');
 for(let j=0;j<72;j++){
  const a=j*Math.PI/36;
  l(240+(rx+23)*Math.cos(a),42+13*Math.sin(a),240+(rx+46)*Math.cos(a),42+16*Math.sin(a),'#a96328',2)
 }
 for(let j=0;j<6;j++)o(240,48-j,rx+5,15,j%2?'#7f3e20':'#e99139');
 const marble=blade?'#441b2b':'#211727';
 for(let x=-rx;x<=rx;x++){
  const y=41+Math.round(Math.sqrt(1-(x/rx)**2)*15);
  b(240+x,y+2,1,4,'#351e3c');
  for(let k=0;k<3;k++)b(240+x,y+2+k,1,1,colors[(Math.floor((x+rx+k)/4))%7]);
  b(240+x,y+5,1,1,G);b(240+x,y+6,1,1,I)
 }
 for(const [h,v,c]of [[rx+4,16,I],[rx+2,16,G],[rx,15,'#663621'],[rx-4,15,marble],[rx-9,14,'#a16833'],[rx-13,14,marble]])o(240,40,h,v,c);
 const at=(a,r,h)=>[240+Math.cos(a)*r,40+Math.sin(a)*h];
 for(let i=0;i<16;i++){
  const a=i*Math.PI/8;
  path([at(a,47,5),at(a+.12,92,9),at(a,rx-19,12),at(a-.12,92,9),at(a,47,5)],'#88582b');
  b(...at(a,rx-21,12),2,1,'#e09341')
 }
 o(240,40,60,7,'#977038');o(240,40,58,6,marble);
 for(const side of [-1,1]){
  if(blade){
   velvet(d,side<0?0:479,44,-side,'red',57);
  }else{
   const x=240+side*211;
   d.cord(x-38,-5,x+36,-1,9,true);
   b(x-14,45,29,9,S);b(x-14,45,29,2,G);b(x-8,51,17,1,Y);
   gem(x,39,5,A)
  }
 }
}
function pillarHall(d){
 const {b,cut,gem,I,Y,G,A,C}=d;
 saucerBalcony(d,true);
 // The course winds past the giant ribbed green column above the floor.
 for(let x of [0,39,84,123,197,238,318,368,427,462]){
  const y=30+(x*13%18);
  b(x-27,y,54,64-y,'#331436');b(x-24,y,48,2,'#8c4c2e');
  for(let j=-3;j<=3;j++)b(x+j*6,y+6,2,8,j%2?'#995034':'#b58256')
 }
 for(let u of [54,394]){
  const right=u>240;
  const stem=(x,y,w,h)=>{
   cut(x-2,y-2,w+4,h+4,I,5);cut(x,y,w,h,'#08494a',4);
   for(let j=3;j<w-2;j+=7){b(x+j,y+2,4,h-3,'#0f7267');b(x+j,y+3,1,h-4,'#5aa65b')}
   for(let v=y+7;v<y+h;v+=19){b(x-1,v,w+2,4,I);b(x-1,v,w+2,2,C);b(x,v,w,1,Y)}
  };
  const a=right?-1:1;stem(u-18,right?7:-2,38,66);
  stem(u+14*a-10,27,27,13);stem(u+34*a-8,17,17,22);gem(u+34*a,17,4,A);
  if(right){b(u-22,5,46,4,I);b(u-21,5,44,2,G);b(u-17,5,31,1,Y)}
 }
 for(let x=113;x<356;x++){
  const v=45+Math.round(13*Math.sin((x-113)*Math.PI/243));
  b(x,v,1,7,'#44162b');b(x,v,1,1,'#e77a4f');
  if(x%6<3)b(x,v+3,1,1,'#fa933d')
 }
}
