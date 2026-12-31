// 金碟夜航. The transparent mark uses a 48 px master. The launcher has its own 64 px night tile.
const wake={zh:'金碟夜航',en:'GildedWake',version:'0.1.0.4',owner:'Aldia098'};
function wakeArt(framed=false){
 const {c,g,b,l,p,o,star,path,cut}=inkGrid(framed?64:48,framed?64:48);
 const ink='#100e25',plum='#472648',umber='#924237',bronze='#d47938',amber='#ffb54c',
  gold='#ffda79',glow='#fff1af',white='#fff9dc',turq='#38bdc0',teal='#145478',ice='#8ef9de';
 if(framed){
  cut(0,0,64,64,ink,9);cut(1,1,62,62,'#b5723f',8);cut(2,2,60,60,gold,8);
  cut(3,3,58,58,'#221831',7);cut(5,5,54,54,'#614362',6);cut(6,6,52,52,'#211d42',5);
  cut(7,7,50,49,'#24214c',5);cut(9,8,46,45,'#292555',4);
  for(const [x,y]of [[31,3],[3,31],[60,31],[31,60]]){
   p([[x, y-3],[x+3,y],[x,y+4],[x-3,y]],ink);star(x,y,gold,2);b(x,y,1,1,white)
  }
  for(const [x,y]of [[9,16],[17,9],[48,10],[54,24],[50,49],[15,52],[8,38],[55,42]])b(x,y,1,1,'#82608d');
  g.translate(8,8)
 }
 // A thin, incomplete aureole behind the sail.
 path([[9,28],[7,25],[7,19],[9,14],[14,9],[19,7],[24,7]],'#92515a');
 path([[10,19],[12,15],[16,12],[20,11]],'#d58556');
 path([[34,10],[39,14],[41,19],[41,22]],'#a56046');
 // The gold sail wraps around a negative-space sky.
 const sail=[[25,3],[19,9],[16,14],[16,19],[18,23],[23,27],[30,28],[35,25],[32,31],[25,34],[13,30],[9,25],[8,19],[10,13],[14,8],[20,5]];
 p(sail,ink);
 p([[24,4],[17,11],[15,16],[15,20],[18,25],[23,28],[32,28],[26,32],[16,30],[11,25],[9,20],[11,13],[15,8]],bronze);
 p([[24,4],[17,10],[14,15],[14,21],[18,27],[13,24],[10,21],[10,15],[13,10],[17,7]],gold);
 path([[10,19],[11,14],[14,10],[18,7],[24,4]],glow);b(10,16,1,5,white);
 p([[13,21],[18,26],[28,29],[19,30],[14,27]],amber);
 b(13,15,1,4,glow);l(14,13,16,10,glow);
 // North star. Four long rays, a faceted central diamond and a small blue reflection.
 const ray=[[27,1],[30,11],[33,13],[41,15],[33,17],[30,19],[27,29],[24,19],[22,17],[15,15],[22,13],[24,11]];
 p(ray,ink);
 p([[27,2],[29,11],[32,14],[39,15],[32,16],[29,19],[27,27],[25,19],[22,16],[16,15],[22,14],[25,11]],amber);
 p([[27,2],[27,15],[17,15],[24,13],[26,9]],white);
 p([[27,15],[37,15],[30,18],[27,26]],glow);
 p([[27,9],[31,15],[27,22],[23,15]],gold);
 p([[27,11],[30,15],[27,20],[24,15]],white);
 b(27,14,1,3,'#fffef7');star(38,6,ice,2);star(5,23,glow,2);b(32,4,1,1,gold);b(6,11,1,1,ice);
 // A stepped saucer in three bands, with a turquoise wake.
 p([[1,29],[8,29],[20,31],[34,28],[46,22],[42,30],[37,35],[28,40],[24,46],[19,40],[8,36]],ink);
 p([[3,30],[13,32],[27,31],[40,27],[45,24],[41,30],[33,34],[19,36],[9,34]],bronze);
 path([[3,30],[12,32],[21,32],[33,30],[40,27],[45,24]],glow,1);
 path([[6,32],[15,33],[25,33],[36,30],[42,27]],gold);
 p([[12,35],[25,36],[37,33],[31,37],[23,41]],amber);
 path([[15,35],[24,36],[33,34],[37,33]],glow);
 b(20,37,8,1,bronze);b(22,38,4,1,glow);
 p([[19,39],[25,41],[31,38],[24,45]],turq);p([[23,41],[28,40],[24,45]],ice);
 path([[2,38],[7,38],[14,40],[18,40]],teal);
 path([[7,37],[14,39],[18,39]],turq);b(12,42,8,1,ice);
 path([[32,27],[37,24],[39,21],[39,23],[37,26],[33,27]],turq);
 l(34,26,38,23,ice);star(40,37,gold,2);b(36,42,1,1,turq);
 return c
}
function mark(){
 return assetCache.wakeLogo??=wakeArt().toDataURL()
}
function wakeTile(){
 return assetCache.wakeTile??=wakeArt(true).toDataURL()
}
const wakeCredits=[
 ['PunishXIV','Saucy','金碟玩法基础'],
 ['extrant','SirenBox','Siren · 跳跳乐引擎与 27 关路线'],
 ['rooroodev','ffxivgateschedule','机遇任务时间推算'],
 ['PunishXIV','PunishLib','界面与通用组件'],
 ['Kagekazu','Genesis','主题与控件'],
 ['NightmareXIV','ECommons','插件公共库'],
 ['OhKannaDuh','Ocelot','Genesis 中部分控件的原型'],
 ['naudio','NAudio','提示音播放'],
 ['PunishXIV','WrathCombo','Genesis 中的缓动效果'],
 ['TakWolf','fusion-pixel-font','像素字体'],
 ['PunishXIV','MappingTheRealm','内置寻路与跨区路线'],
 ['awgil','ffxiv_navmesh','寻路组件的早期基础'],
 ['oleg-st','ZstdSharp','地图缓存压缩'],
 ['awgil','ffxiv_bossmod','快刀斩魔 · 危险范围参考'],
 ['PunishXIV','AutoRetainer','雇员探险 · 传唤铃交互参考'],
 ['PunishXIV','Questionable','幻卡与配种 · 任务路线'],
 ['PunishXIV','YesAlready','确认框冲突处理']
];
