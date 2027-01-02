function btn(text,action,cls='',extra=''){return `<button type="button" data-act="${action}" class="${cls}" ${extra}>${text}</button>`}
const sp='<span class="spc"></span>';
const sec=(head,stuff)=>`<section>${head}${stuff}</section>`;
const tag=(t,more='')=>`<div class="tags"><span class="tag">${t}</span>${sp}${more}</div>`;
const grid=(contents,cl='')=>`<div class="gr ${cl}">${contents.join('')}</div>`;
const info=(l,v)=>`<div class="info"><span>${l}</span><span class="value">${v}</span></div>`;
const stat=(l,v)=>`<div class="tile"><span class="num">${v}</span><span>${l}</span></div>`;
const actions=(...a)=>`<div class="actions">${a.join('')}</div>`;
const field=(l,v,hint='')=>`<div class="field"${hint?` title="${hint}"`:''}><span>${l}</span>${v}</div>`;
const check=(key,name,checked=s[key],extra='',hint='')=>`<label class="check"${hint?` title="${hint}"`:''}><input type="checkbox" data-key="${key}" ${checked?'checked':''} ${extra}><span class="ck"></span>${name}</label>`;
const pick=(key,items,selected=s[key])=>`<span class="choice"><select data-key="${key}" aria-label="${({rescueMap:'预演场地',rescueDemo:'预演情况',leapMap:'预演关卡',track:'赛道',type:'比赛目标',mode:'培养方式',sprint:'超级冲刺',lane:'偏好路线',focus:'训练重点',mini:'小游戏'})[key]||key}">${items.map((item,i)=>`<option value="${i}" ${i===selected?'selected':''}>${item}</option>`).join('')}</select></span>`;
const count=(key,min=1,max=99)=>`<div class="counter">${btn('−','dec:'+key,'',`aria-label="减少" ${s[key]<=min?'disabled':''}`)}<output>${s[key]}</output>${btn('+','inc:'+key,'',`aria-label="增加" ${s[key]>=max?'disabled':''}`)}</div>`;
const sw=(id)=>`<span class="chip" style="--coat:${color(id).c}"></span>`;
const feather=(id)=>sw(id)+color(id).n;
const xpBar=()=>meter('等级经验　Lv.'+s.level+(s.level<50?' → Lv.'+(s.level+1):'  满级'),number(s.exp)+' / '+number(s.threshold),xp()*100,'xp');
const navArrow=()=>'<span class="right-arrow">›</span>';
function summary(){
 return '<div class="bird-panels">'+
  sec('<div class="passport">'+'<div class="passport-image"><img alt="赛鸟像素立绘" class="standing" src="data:image/png;base64,/*PROFILE*/"></div>'+'<span>G9</span>'+'<strong>Lv.'+s.level+'</strong></div>',
   '<div class="row identity">'+feather(s.coat)+sp+'<b>'+division()+'</b></div>'+xpBar()+
   '<div class="row sub tiny"><span>评分 '+rating()+'</span><span>可训练 '+s.sessions+' 次</span>'+sp+btn('详细属性 '+navArrow(),'dialog:stats','plain')+'</div>')+
  sec(heading('五项全 4 星','<span class="sub tiny">'+skills.join(' · ')+'</span>'),birdStats())+'</div>';
}
function trainingPanel(){
 let desc=s.train?eligible().map(i=>attributes[i]).join(' · '):'只参加比赛';
 let status=s.level>=50?'已达到目标等级':!s.train?'保留本次训练次数，继续比赛。':nextStat()==null?'已选属性均已练满。':s.sessions?'先使用 3 级饲料训练，再继续比赛。':'升级获得训练次数后，自动使用 3 级饲料。';
 return sec(heading(s.train?'自动训练和比赛':'自动练级','<b class="mint">目标 50 级</b>'),
  '<div class="row">'+desc+sp+'<span class="sub">已训练 '+s.trained+' 次</span></div>'+
  (s.train?meter('饲料支出',number(s.feedSpent)+' / '+number(s.feedLimit)+' 金碟币',s.feedLimit?s.feedSpent*100/s.feedLimit:0,'budget'):'')+
  '<p class="sub tiny">'+status+'</p>');
}
function goalLine(){
 return grid([field('比赛目标',pick('type',goals)),s.type===2?info('目标等级','Lv.40'):field(s.type?'目标胜场':'目标场数',count(s.type?'wins':'count'))]);
}
function fold(id,name,label,content){
 const active=s.open===id;
 return `<div class="fold">${btn(`${icon('arrow',12)} ${name}${sp}<span class="sub">${label}</span>`,'fold:'+id,active?'expanded':'','aria-expanded="'+active+'"')}${active?'<div class="folded stack">'+content+'</div>':''}</div>`;
}
function breedingBill(items,b=null,needs=false){
 const gil=b?b.costs[s.covers-1]:0, permit=needs&&!b&&s.buy&&s.permits?2950:0;
 const mgp=permit+items.reduce((sum,item)=>sum+item.cost,0);
 const lines=[], limits=[];
 function line(label,value,tint='yellow'){
  const parts=label.split(' · ');
  lines.push('<span class="bill-item"><span>'+parts[0]+(parts.length>1?'<span class="bill-sub">'+parts[1]+'</span>':'')+
   '</span><span class="'+tint+'">'+value+'</span></span>');
 }
 if(gil)line('配种',number(gil)+' 金币','bill-gil');
 else if(needs)line('配种','待配对');
 if(permit)line('补证',number(permit)+' 金碟币');
 for(const item of items)line(item.label,item.cost?number(item.cost)+' 金碟币':'使用背包道具');
 if(needs){
  limits.push('配种 '+number(s.covers*fixture.fee)+' 金币');
  if(s.buy)limits.push('补证 '+number(s.permits*2950)+' 金碟币');
 }
 const heading='<span class="bill-item"><span class="mint">费用明细</span>'+(needs?'<span class="sub">不含传送费</span>':'')+'</span>';
 const limit=limits.length?'<span class="bill-limit sub">本轮上限　'+limits.join(' · ')+'</span>':'';
 const amount=(gil?'<span class="bill-gil">'+number(gil)+' 金币</span>':'')+
  (mgp?'<span class="yellow">'+number(mgp)+' 金碟币</span>':gil?'':'<span class="yellow">'+(needs?'待配对':'无需购买')+'</span>');
 return '<div class="breeding-bill" tabindex="0" aria-describedby="bill-tip"><span class="bill-title">'+img('mgp',20)+
  '预计花费<i aria-hidden="true">?</i></span><span class="bill-amount">'+amount+'</span>'+
  '<span role="tooltip" id="bill-tip">'+heading+lines.join('')+limit+'</span></div>';
}
function plan(items=[]){
 const b=pair();
 const match=b?grid([info('父鸟　G9 · #'+b.slotF,feather(b.father)),info('母鸟　G9 · #'+b.slotM,feather(b.mother))])+
 grid([stat('登记全 4 星',pct(b.star)),stat('命中羽色',pct(b.hue)),stat('本胎达标',pct(b.p))],'three'):
 `<div class="note">示例背包没有携带目标羽色的亲鸟。${s.buy?'先补购一张 9 级配种证，取得证书后重新计算。':'请换一种羽色，或开启自动补证。'}</div>`;
 return match+breedingBill(items,b,true);
}
function skillField(key,label,other){
 const group=i=>breedingSkills[i].replace(/[IV]+$/,'');
 return field(label,`<span class="choice"><select data-key="${key}" aria-label="${label}">${breedingSkills.map((name,i)=>
  i&&group(i)===group(s[other])?'':`<option value="${i}" ${i===s[key]?'selected':''}>${name}</option>`).join('')}</select></span>`,key==='hereditary'?'G9 前优先升代，按需学习经验值提高 III。&#10;G9 后筛选羽色、星级和先天技能。&#10;达标后再学习指定后天技能。':'')
}
// This offline sample has a G9 racer and no spare books or water.
// In game the price and stock come from the character and the shop.
function sampleLessons(){
 const lessons=[];
 function add(id,stage){
  const name=breedingSkills[id],tier=(name.match(/(II|III|IV|V)$/)||[])[0]||'';
  const prices=/^(加重|失控)耐性/.test(name)?{'':425,II:800,III:1260,IV:1610,V:2420}:{'':425,II:1610,III:2420};
  const book=({'道具变换':800,'超级冲刺':1610,'起跑冲刺':0})[name]??prices[tier];
  lessons.push({label:stage+' · '+name,cost:book?book+10:0});
 }
 if(s.hereditary&&!skills.includes(breedingSkills[s.hereditary]))add(s.hereditary,'退役前传承');
 if(s.learned&&(raising()||breedingSkills[s.learned]!==skills[1]))add(s.learned,'达标后学习');
 return lessons
}
function breed(){

 const target=s.mode===1,needs=raising();
 const lessons=target?sampleLessons():[],blocked=lessons.some(item=>!item.cost);
 const items=blocked?[]:lessons.slice();
 const feeds=needs?Math.min(50,34*eligible().length):feedCount();
 if(target&&s.train&&feeds)items.push({label:'达标后训练 · 3 级饲料 × '+feeds,cost:feeds*feedUnit});
 const permission=blocked?'<div class="note">起跑冲刺的教材需要自备，示例背包里没有。</div>':lessons.length?
  check('allowLessons','自动购换技能并购买缺少道具',s.allowLessons,'','G9 前按需学习经验值提高 III。&#10;G9 后按目标选育并更换后天技能。&#10;优先使用背包道具，缺少时按预算补买。'):'';
 const choose=field('培养方式',pick('mode',modes))+(target?
  grid([field('目标羽色',btn(feather(s.colour)+navArrow(),'dialog:color','goal-btn')),check('perfect','要求五项全 4 星')])+
  grid([skillField('hereditary','先天技能','learned'),skillField('learned','后天技能','hereditary')])+permission:'');
 let settings=`<div class="row">${check('train',needs?'达标后自动训练':'自动训练（3 级饲料）')}${needs?check('wait','等雏鸟时参加机遇任务'):''}</div>`;
 if(needs){
  settings+=fold('costs','配种与补证','最多 '+s.covers+' 胎 · '+(s.buy?'可补 '+s.permits+' 张':'只用背包证书'),
   grid([field('配种次数',count('covers',1,12)),check('buy','缺少配对时自动补证')])+(s.buy?field('最多补证',count('permits',1,40)):''));
 }else{
  settings+=s.train?fold('training','训练偏好',eligible().map(i=>attributes[i]).join(' · '),
    '<div class="filters">'+attributes.map((n,i)=>btn(n,'targetStat:'+i,s.trainStats.includes(i)?'on':'','aria-pressed="'+s.trainStats.includes(i)+'"')).join('')+'</div>'+
    '<p class="tiny sub">优先补所选属性中最低的一项。全部取消时均衡训练五项。</p>')+
    (target?'':'<div class="row sub tiny">预计还可训练 '+feedCount()+' 次 · 饲料最多 '+cash(feedCount()*feedUnit)+'<span>按示例每份 1,345 金碟币估算</span></div>'):'';
  if(target&&items.length)settings+=breedingBill(items);
 }
 const modeNote=s.mode===2?'当前赛鸟已达 G9，直接练到 50 级。':target&&!needs?'当前赛鸟已经达标，保留赛鸟并继续练级。':'';
 const startBtn=btn(needs?'预演配种与巡回':s.train?'开始训练并练级':'开始练级','start:raise','gold',
  blocked||lessons.length&&!s.allowLessons||needs&&!pair()&&!s.buy?'disabled':'');
 return sheet('egg','赛鸟培养',needs?'配对与巡回':'训练与练级',sec(heading('培养目标'),choose+(modeNote?`<div class="mint">${modeNote}</div>`:'')+settings+
  (s.mode===2?pedigreeOptions():'')+(!needs?actions(startBtn):'')))+
  (needs?sec(tag('下一胎预估',btn('背包证书 × '+fixture.forms.length+navArrow(),'dialog:forms','plain')),plan(items)+actions(btn('巡回安排','page:3'),startBtn)+'<small class="sub">预演到领鸟结束，保留当前赛鸟。实机更换赛鸟前需另外确认退役。</small>'):summary()+sec(heading('背包证书',btn('查看 '+fixture.forms.length+' 张'+navArrow(),'dialog:forms','plain')),'<small class="sub">只查看证书。选育时自动挑选合适的双亲。</small>'));
}
function log(limit=12,rows=s.results){
 const entries=rows.slice(0,limit);
 return entries.length?'<div class="stack">'+entries.map(x=>`<div class="listitem"><span>${x.what}</span><span class="sub">${x.detail}</span>${sp}<span class="yellow">${x.amount?(x.amount>0?'+':'−')+cash(Math.abs(x.amount)):x.gil?'−'+cash(Math.abs(x.gil),true):''}</span></div>`).join('')+'</div>':'<div class="note">这里还没有记录。预演完成后可查看结果。</div>'
}
function raceReadout(){
 const p=barPercent(),r=s.run;
 return {rank:p>90?[2,1,4,1,3,1][r.done%6]:Math.max(1,7-Math.floor(p*.065)),energy:100-Math.round(p*.94)}
}
function monitor(){
 if(inRescue(s.run))return rescueMonitor();
 if(inLeap(s.run))return leapMonitor();
 const r=s.run,p=barPercent(),z=Math.ceil(r.duration-r.elapsed);
 if(r.phase==='break')return meter('距离继续游戏',z+' 分钟',p,'task')+'<div class="tiny sub">预览中 1 秒代表 1 分钟</div>';
 if(r.phase==='mini')return grid([info('本轮目标',r.game.continuous?'不限局数 · 第 '+(r.done+1)+' 局':r.game.wins?r.wins+' / '+r.game.n+' 胜':(r.done+1)+' / '+r.game.n+' '+r.game.unit),info('当前安排',r.game.detail)])+meter('进度',z+' 秒',p);
 if(r.phase==='race')return grid([info('当前名次','第 ' +raceReadout().rank+' 名'),info('已跑场数',r.done+' 场')])+meter('赛程',p+'%',sceneTime(r),'route')+meter('体力',raceReadout().energy+'%',100-p*.94,'energy');
 if(r.phase==='wait')return info('当前活动',waitMessage())+meter('距离领鸟',z+' 分钟',p,'xp')+'<div class="sub tiny">预览中 1 秒代表 1 分钟</div>';
 return meter(r.phase==='queue'?'匹配中':'当前进度',z+' 秒',p,'task');
}
function colorItem(c){return btn(feather(c.id),'color:'+c.id,s.colour===c.id?'on':'','title="'+c.n+'" data-name="'+c.n+'"')}
function toast(str){
 clearTimeout(toastTimer);$('#toast').hidden=false;$('#toast').textContent=str;toastTimer=setTimeout(()=>$('#toast').hidden=true,2800)
}
function pedigreeOptions(){
 return fold('pedigreeOptions','逐代配种设置','证书与命名',
   numberField('每代比较证书数','compareForms',s.compareForms,1,20)+
   check('discardExtra','用完本代后丢弃多余的配种许可')+check('discardOld','达标后清理旧证书')+
   grid([field('名字前半',btn((nameById.get(s.nameFirst)||'随机')+navArrow(),'dialog:firstName','goal-btn')),
   field('名字后半',btn((nameById.get(s.nameSecond)||'不加后半')+navArrow(),'dialog:secondName','goal-btn',nameById.has(s.nameFirst)?'':'disabled'))])+
   info('登记名预览',nameById.has(s.nameFirst)?nameById.get(s.nameFirst)+(nameById.get(s.nameSecond)||''):'随机')+
   '<small class="sub">只预览选项。当前已是 G9，不会配种、退役或丢证。</small>')
}
function certificateList(){
 return '<p class="sub">8 张示例退役证明。按最高速度、加速力、体力、持久力、适应力列出双亲星级。</p>'+
  '<div class="certs">'+fixture.forms.map(f=>{
   const best=raising()&&pair()&&[pair().slotF,pair().slotM].includes(f.slot);
   return `<div class="certificate${best?' chosen':''}"><div class="row">#${f.slot}　${f.female?'母':'公'}鸟　G${f.grade}　${feather(f.colour)}${sp}${best?'<strong class="mint">本次推荐</strong>':''}</div><div class="row sub">父系　${f.sire.join('　')}${sp}余 ${f.remaining} 次</div><div class="row sub">母系　${f.dam.join('　')}</div></div>`
  }).join('')+'</div>'
}
