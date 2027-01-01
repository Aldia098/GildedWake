// Each screen has its own 160 x 112 stage. Frame 0 is also the still for reduced motion.
// All layers are drawn on an integer grid. No portion of the overview map is sampled.
const sceneKeys=['axe','pick','punch','hammer','toss','claw','clock','gate','slice','wind','air','leap','rescue','colossus','card','keys','bird','mahjong','scratch','lotto','egg','deck','compass','flags','cup','ledger','gear','about'];
const roomArt={race:'bird',stage:'keys',mahjong:'mahjong',lotto:'lotto',gate:'gate',triad:'card',arcade:'hammer'};
const storyFrames=24;
function frameArt(id,n=0,courseWide=false){
 const f=(Math.floor(n)%storyFrames+storyFrames)%storyFrames;
 const course=coursePosters.indexOf(id);
 if(course>=0)return courseArt(course,f,courseWide);
 const d=portraitStage(id,f);
 if(id==='egg')stablePortrait(d);
 else if(['axe','pick','punch','hammer','toss','claw'].includes(id))arcadePortrait(d);
 else if(['leap','rescue','colossus'].includes(id))climbPortrait(d);
 else if(['air','wind','slice','gate','keys'].includes(id))showPortrait(d);
 else if(['mahjong','scratch','lotto','card','deck','flags','cup','compass'].includes(id))salonPortrait(d);
 else if(['clock','ledger','gear','about'].includes(id))lobbyPortrait(d);
 else throw Error('Unknown portrait '+id);
 return d.c
}
