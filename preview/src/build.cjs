const fs=require('node:fs'),path=require('node:path');
const get=f=>fs.readFileSync(path.join(__dirname,f),'utf8').replace(/^\uFEFF/,'').trim();
const modules=['bird','land','stride','wake','atelier','postcards','race-posters','portrait-stage','portrait-stable','portrait-arcade','portrait-climb','portrait-show','portrait-salon','portrait-lobby','leap','rescue','gauges','motion','poster-sky','sprites','platforms','model','catalog','widgets','options','attractions','symbols','ui','library','guide','ribbon-world','venue','event-venue','scenery-halls','scenery-air','scenery-grove','scenery-motion','ribbon-acts','panorama','keybound-act','arcade-acts','festival-acts','event-acts','ribbon-effects','ribbon-route','ribbon','interactions','window','onsite','events'];
const js=modules.map(n=>get(n+'.js')).join('\n;\n');
// Reuse the same breakpoints inside a user-sized guide. Dialogs and the miniature
// task window remain children of the document and respond to the viewport alone.
function frameRules(styles){
 return styles.replace(/@media(\((?:min|max)-width:\d+px\)(?: and \(max-width:\d+px\))?)(\{(?:[^{}]|\{[^{}]*\})*\})/g,
  (original,query,body)=>original+'\n@container panel '+query+body)
}
const css=['theme','gallery','guide','marquee','gauges','leap','ribbon','interactions','posters','wake'].map(n=>frameRules(get(n+'.css'))).concat(get('finishing.css')).join('\n').replace('/*FONT*/',fs.readFileSync(path.join(__dirname,'Guide.woff')).toString('base64'));
// Keep the full source list for tests, but never ship unavailable entries to the CN picker.
const sample=JSON.parse(get('fixtures.json'));
const cn=sample.names.map((name,i)=>({id:i+1,name})).filter(r=>/^\p{Script=Han}+$/u.test(r.name));
sample.names=cn.map(r=>r.name);sample.nameIds=cn.map(r=>r.id);
const page=get('shell.html').replace('/*CSS*/',()=>css).replace('/*DATA*/',()=>JSON.stringify({...sample,...JSON.parse(get('sheets.json')),nameInitials:JSON.parse(get('name-initials.json')),leap:JSON.parse(get('leap-samples.json'))})).replace('/*APP*/',()=>js).replace('/*PROFILE*/',()=>fs.readFileSync(path.join(__dirname,'guide-portrait.png')).toString('base64')).replace('</head>','<!-- Guide12 is a renamed, subsetted version of Fusion Pixel.\n'+get('../../GildedWake/Art/Pixel/LICENSE-FusionPixel.txt').replaceAll('--','- -')+'\n--></head>');
function guide(wide=false){
 const textures=JSON.parse(get('../atelier/pixels.json'));
 const filled=page.replace('/*ATELIER*/',()=>JSON.stringify(textures));
 return wide?filled.replace('<body>','<body data-start-layout="wide">'):filled
}
module.exports={guide,template:page};
if(require.main===module){
 const html=guide();
 new Function(html.split('<script>').at(-1).split('</script>')[0]);
 const output=path.resolve(__dirname,'../金碟夜航-像素导览.html');
 fs.writeFileSync(output,html);
 fs.writeFileSync(path.join(path.dirname(output),'金碟夜航-全景横幅.html'),guide(true));
 console.log(output,Buffer.byteLength(html));
}
