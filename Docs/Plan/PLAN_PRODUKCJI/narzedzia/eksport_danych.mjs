// Odczytuje istniejące źródła; zapisuje wyłącznie dane planu obok tego skryptu.
import fs from 'node:fs';
import path from 'node:path';
import vm from 'node:vm';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';

const out = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../dane');
const unity = 'C:/Users/kretowicz_k/Documents/Codex/2026-10-12/new-chat/work/ember-unity';
const source = path.join(unity, 'source-snapshot/ember-isles/src/core/garden');
fs.mkdirSync(out, {recursive:true});
const texts = Object.fromEntries(['content','progression','seasons','land','house','greenhouse','minigames','ads'].map(n=>[n,fs.readFileSync(path.join(source,n+'.js'),'utf8')]));
function expression(text,name) {
  const marker = new RegExp('export const '+name+'\\s*=\\s*').exec(text);
  if(!marker) throw Error('Nie znaleziono '+name);
  const start = marker.index+marker[0].length;
  let depth=0,quote='',line=false,block=false;
  for(let i=start;i<text.length;i++) {
    const c=text[i],n=text[i+1];
    if(line){if(c==='\n')line=false;continue;}
    if(block){if(c==='*'&&n==='/'){block=false;i++;}continue;}
    if(quote){if(c==='\\'){i++;continue;}if(c===quote)quote='';continue;}
    if(c==='/'&&n==='/'){line=true;i++;continue;}
    if(c==='/'&&n==='*'){block=true;i++;continue;}
    if(c==='"'||c==="'"||c==='`'){quote=c;continue;}
    if('({['.includes(c))depth++;
    if(')}]'.includes(c))depth--;
    if(c===';'&&depth===0)return text.slice(start,i);
  }
  throw Error('Niekompletne wyrażenie '+name);
}
const plantHelper=texts.content.slice(texts.content.indexOf('const plant ='),texts.content.indexOf('export const PLANTS'));
function read(file,name){return JSON.parse(vm.runInNewContext(plantHelper+'\nJSON.stringify('+expression(texts[file],name)+')',{}, {timeout:1000}));}
const data={sourceCommit:'ef5bec0624fd6bc87c1591e9323f0233ce3fa1ff',sourceDirectory:source,exportedAt:'2026-10-14',
  plants:read('content','PLANTS'),levels:read('progression','WISDOM_LEVELS'),epochs:read('progression','EPOCHS'),
  seasons:read('seasons','SEASONS'),land:read('land','LAND_LEVELS'),house:read('house','HOUSE_LEVELS'),greenhouse:read('content','GREENHOUSE'),greenhouseLevels:read('greenhouse','GREENHOUSE_LEVELS'),minigames:read('minigames','MINIGAMES'),adsConfig:read('ads','AD_CONFIG'),
  constants:Object.fromEntries(['STEP_MS','MAX_CATCHUP_HOURS','WATER_DOSE','RAIN_GAIN_PER_MM','DRAIN_ABOVE','DRAIN_RATE','STRESS_MARGIN','PLOT_START','PLOT_MAX','PLOT_STEP'].map(n=>[n,read('content',n)])),
  sourceHashes:Object.fromEntries(Object.keys(texts).map(n=>[n+'.js',crypto.createHash('sha256').update(fs.readFileSync(path.join(source,n+'.js'))).digest('hex')]))};
fs.writeFileSync(path.join(out,'katalog-zrodlowy.json'),JSON.stringify(data,null,2)+'\n','utf8');
const csv=(rows)=>'\uFEFF'+rows.map(r=>r.map(x=>'"'+String(x??'').replaceAll('"','""')+'"').join(';')).join('\n')+'\n';
const cols=['id','name','rarity','reqLevel','unlock','seedPrice','dewPrice','growMinutes','yield','productPrice','family','sun','moisture','dryRate','tolerance','window','soilReq','needsGreenhouse','pestRisk','climateReq','storyOnly','favoredSeason'];
const plants=Object.values(data.plants).map(p=>({...p,favoredSeason:Object.values(data.seasons).filter(s=>s.favoredPlants.includes(p.id)).map(s=>s.name).join(', ')||'brak przypisania w źródle'}));
fs.writeFileSync(path.join(out,'rosliny.csv'),csv([cols,...plants.map(p=>cols.map(c=>typeof p[c]==='object'?JSON.stringify(p[c]):p[c]))]));
fs.writeFileSync(path.join(out,'madrosc-1-100.csv'),csv([['level','reqPoints','title','epoch'],...data.levels.map(l=>[l.level,l.reqPoints,l.title,l.epoch])]));
const unityRules=JSON.parse(fs.readFileSync(path.join(unity,'Assets/Data/GardenRulesSource.json'),'utf8'));
const ids=Object.keys(data.plants);
const drift={sourcePlantCount:ids.length,unityRulesCount:unityRules.rules.length,levels:data.levels.length,
  onlySource:ids.filter(id=>!unityRules.rules.some(p=>p.id===id)),onlyUnity:unityRules.rules.filter(p=>!ids.includes(p.id)).map(p=>p.id),
  changed:unityRules.rules.flatMap(u=>{const s=data.plants[u.id];return s?['seedPrice','growMinutes','productPrice','rarity','reqLevel'].filter(k=>u[k]!==s[k]).map(k=>({id:u.id,field:k,unity:u[k],source:s[k]})):[];})};
fs.writeFileSync(path.join(out,'porownanie-katalogow.json'),JSON.stringify(drift,null,2)+'\n');
console.log(JSON.stringify({plants:ids.length,levels:data.levels.length,land:data.land,house:data.house,greenhouse:data.greenhouse,constants:data.constants,drift},null,2));
