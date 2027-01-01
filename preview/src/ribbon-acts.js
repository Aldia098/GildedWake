// The original paddock artwork is shared by the two racing-bird activities.
function ribbonAct(id,f,compact=false){
 if(id!=="egg"&&id!=="train")return panoramaFrame(id,f,compact,atelier);
 const d=ribbonTools(160,64),{b,g,c,o,l,star,I,G,Y,W,S,C,P}=d;
 const {sin,cos,abs,round:R,PI}=Math,t=f*PI/12,v=sin(t),u=cos(t);
 function coin(x,y,w=4){
  w=Math.max(1,R(w));o(x,y,w+1,7,I);o(x,y,w,6,C);o(x,y-1,w,5,G);o(x,y-1,w-1,4,Y);b(x-1,y-3,2,5,C);b(x,y-3,1,3,G);b(x-1,y-5,2,1,W)
 }
  const train=id==='train';
  o(75,55,64,3,'#1c3035');
  // A resting and a training pose use the same authored bird as the race.
  g.save();if(!train){g.translate(157,0);g.scale(-1,1)}
  g.drawImage(raceSprite(f%12,train),16,3);g.restore();
  if(train){
   for(let j=0;j<3;j++){let x=101+18*j,y=31+(j%2?7:1)+R(3*sin(t+j));coin(x,y,4*abs(cos(t+j)));star(x-1,y-6,Y,2+(j===f%3?1:0))}
   for(let j=0;j<9;j++)b(42-(f*3+j*5)%42,51+j%6,3,1,Y)
  }else{
   for(let j=0;j<7;j++)o(25+j*6,52+(j%2),7,3,j%2?G:C);
   for(let j=0;j<3;j++){
    const x=32+j*13,y=(j===1?35:42)+R(Math.sin(t+j)*2);
    o(x,y,8,11,S);o(x,y-1,7,10,W);o(x+4,y+3,2,4,'#e89559');o(x-4,y-5,2,2,G);b(x-4,y+2,2,2,P)
   }
   for(let j=0;j<8;j++)l(20+j*6,50+j%2,26+j*6,55,Y);
   star(58,23+R(2*v),W,3);star(26,19+R(2*u),Y,2)
  }
 return c
}
