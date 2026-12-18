const fs=require('fs'),assert=require('assert'),crypto=require('crypto');
process.chdir(__dirname+'/../Projects/GeoMod');
const code=fs.readFileSync('Catalog.g.cs','utf8'),engine=fs.readFileSync('Actions.cs','utf8');
const rows=code.split('\n').filter(s=>s.includes(':GeoCard('));
assert.equal(rows.length,95);
assert(rows.some(x=>x.includes('Link10():GeoCard(6,5,CardType.Power,CardRarity.Rare')));
assert(rows.some(x=>x.includes('Star13()')&&x.includes('CardRarity.Uncommon')));
assert.equal((code.match(/:AbilityBadge\(/g)||[]).length,20);
for(const [id,cost,ops] of [
 ['Pact10','2,1','convert1'],['Star10','2,1','cost10'],['Star13','1,1','income4/6'],
 ['Star14','2,2','aoe25/35 charge15'],['Pillar17','3,2','chorus1 pillar3'],['Pillar18','0,0','pillar1 xpulse0/1']
]){
 const row=rows.find(x=>x.includes(id+'():GeoCard('+cost+','));
 assert(row&&row.includes('"'+ops+'"'),id);
 if(id==='Pillar18')assert(row.includes('HasEnergyCostX=>true'));
}
let sums=[0,0,0];
for(let [family,counts] of Object.entries({Pillar:[4,8,6],Jade:[4,7,5],Star:[3,7,4],Spear:[4,7,4],Pact:[2,5,4],Link:[3,6,4]})){
 ['Common','Uncommon','Rare'].forEach((r,i)=>{
 let n=rows.filter(x=>x.includes('"'+family+'"')&&x.includes('CardRarity.'+r+',')).length;
 assert.equal(n,counts[i],family+r);sums[i]+=n});
}
assert.deepEqual(sums,[20,40,27]);
for(let l of rows.concat(code.split('\n').filter(s=>s.includes(':Vial(')))){
 for(let [,k] of l.split('"').at(-2).matchAll(/([a-z]+)\d+/g))assert(engine.includes('case "'+k+'"'),k)
}
const p=fs.readFileSync('GeoMod.pck');
let off=p.readUInt32LE(32),num=p.readUInt32LE(off);off+=4;
assert.equal(num,183+require('../Projects/GeoMod/minticons.cjs').keys.length+Object.keys(JSON.parse(fs.readFileSync('voices.json'))).length+JSON.parse(fs.readFileSync('encounters.json')).length+Object.keys(JSON.parse(fs.readFileSync('terms.json'))).length);
const backgrounds=new Set();for(let i=0;i<num;i++){
 let len=p.readUInt32LE(off);off+=4;
 let key=p.toString('utf8',off,off+len).replaceAll('\0','');off+=len;
 let start=112+p.readUInt32LE(off),end=start+p.readUInt32LE(off+8);
 assert(crypto.createHash('md5').update(p.subarray(start,end)).digest().equals(p.subarray(off+16,off+32)),key);
 if(/^GeoMod\/(Bell|Kiln|Dial|Ledger|NorthBank|MintVault)\.ctex$/.test(key)){
 const w=p.readUInt32LE(start+8),h=p.readUInt32LE(start+12);
 assert(w>=1500&&h>=760&&w/h>1.94&&w/h<2.25,key);backgrounds.add(p.subarray(off+16,off+32).toString('hex'));
 }
 off+=36;
}
assert.equal(backgrounds.size,6);assert.equal(off,p.length);console.log('PASS: six unique wide event backgrounds');
console.log('PASS: 87 regular cards, 2 ancient, 6 special, effect handlers, all PCK entries');

const glossary=JSON.parse(fs.readFileSync('terms.json','utf8'));
let total=0;
for (const category of ['cards','relics','potions']) {
 const table=JSON.parse(fs.readFileSync('Localization/'+category+'.json','utf8'));
 let marked=0;
 for(const [key,desc] of Object.entries(table)){
  if(!key.endsWith('.description')||key.startsWith('GEO_MOD_TERM_'))continue;
  const tags=[...desc.matchAll(/\[gold\](.*?)\[\/gold\]/g)];
  const bare=desc.replace(/\[gold\].*?\[\/gold\]/g,'');
  for(const [name] of Object.values(glossary))assert(!bare.includes(name),key+' unmarked '+name);
  if(tags.length)marked++;
 }
 console.log(category+' with glossary: '+marked);
 total+=marked;
}
assert.equal((code.match(/^  \["\w+"\]=\[/gm)||[]).length,total);

const roads=JSON.parse(fs.readFileSync('encounters.json'));
const events=JSON.parse(fs.readFileSync('Localization/events.json'));
assert.equal(new Set(roads.map(r=>r[0])).size,4);
assert.equal((code.match(/\[RegisterSharedEvent\]/g)||[]).length,roads.length);
for(const [id,title,intro,relic,card,potion,leave] of roads){
 const key='GEO_MOD_EVENT_'+id.toUpperCase();
 assert.equal(events[key+'.title'],title);
 assert(intro && leave && relic[1]>0 && !card[1] && !potion[1]);
 for(let i=0;i<4;i++){
  const stem=key+'.pages.INITIAL.options.ROUTE'+i;
  assert(events[stem+'.title'] && events[stem+'.description'] && events[key+'.pages.ROUTE'+i+'.description']);
 }
}
console.log('PASS: 4 road events, 16 options and outcomes');


const score=fs.readFileSync('CardScore.cs','utf8');
const paint=fs.readFileSync('GeoStage.cs','utf8')+fs.readFileSync('CardArt.cs','utf8');
const cues=new Map([...score.matchAll(/\["(\w+)"\]=(\[.*?\])/g)].map(m=>[m[1],JSON.parse(m[2])]));
const effects=new Set([...paint.matchAll(/case "(\w+)":/g)].map(m=>m[1]));
assert.equal(cues.size,95);
for (const line of rows){
 const id=line.match(/class (\w+)/)[1];
 assert(cues.has(id)&&cues.get(id).length,id);
 for(const name of cues.get(id))assert(effects.has(name.replace(/^@/,'')),id+': '+name);
}
assert.equal(new Set([...cues.values()].map(s=>s.join(' '))).size,95);
console.log('PASS: 95 card effect sequences');
const {rect}=require('../Projects/GeoMod/portraits.cjs');
const reserved=new Set(['Link14','Link15','Link16','Pact15','Pact16']);
const tiles=new Set();
for(const line of rows){
 const id=line.match(/class (\w+)/)[1];
 const {sheet,slot}=rect(id),k=sheet+slot;
 assert(!reserved.has(k),id+' uses unused concept tile');
 tiles.add(k);
}
assert.equal(tiles.size,95);
const checkArt=(id,sheet,slot)=>{const r=rect(id);assert.equal(r.sheet,sheet);assert.equal(r.slot,slot)};
checkArt('Link10','Crown',1);assert(Math.abs(rect('Link10').w/rect('Link10').h-.7)<.002);
checkArt('Spear12','Spear',12);checkArt('Pact09','Pact',9);checkArt('Jade01','Revised',1);checkArt('GeoGuard','Spear',16);checkArt('GeoStrike','Star',16);checkArt('Meteor','Star',15);
console.log('PASS: 95 distinct portraits; only approved atlas cells included');



const relicIds=fs.readFileSync('items.tsv','utf8').split('# Potions')[0].trim().split(/\r?\n/).map(row=>row.split(' ')[0]);
relicIds.push('ImperialHeart','TipStun');
const iconHashes=new Set();
let offset=p.readUInt32LE(32)+4;
for(let i=0;i<num;i++){
 const len=p.readUInt32LE(offset);offset+=4;
 const key=p.toString('utf8',offset,offset+len).replaceAll('\0','');offset+=len;
 if(relicIds.some(id=>key==='GeoMod/'+id+'.ctex')){
  const start=112+p.readUInt32LE(offset);
  assert.equal(p.readUInt32LE(start+8),key.endsWith("TipStun.ctex")?96:268,key);
  iconHashes.add(p.subarray(offset+16,offset+32).toString('hex'));
 }
 offset+=36;
}
assert.equal(iconHashes.size,20);
console.log('PASS: 19 distinct relics and petrification icon');

const mintLoc=category=>JSON.parse(fs.readFileSync('Localization/'+category+'.json','utf8'));
assert.equal(mintLoc('acts')['GEO_GOLD.title'],'黄金屋');
for(const id of ['MINT_GUARD','DEBT_GATE','DUEL_GOLD'])assert(mintLoc('encounters')['GEO_MOD_ENCOUNTER_'+id+'.title']);
for(const id of ['CHILDE','FLAME_GUARD','TIDE_GUARD','THUNDER_GUARD','DEBT_BLADE'])assert(mintLoc('monsters')['GEO_MOD_MONSTER_'+id+'.name']);
for(const id of ['MINT_VAULT','NORTH_BANK'])for(const route of ['P1','P2','P3','PAY','FIGHT','SEAL','MORE','REST','GOLD']){
 const stem='GEO_MOD_EVENT_'+id+'.pages.';
 assert(events[stem+'INITIAL.options.'+route+'.description'] && events[stem+route+'.description']);
}
for(const name of ['guards','forms','whale','hall']){
 const art=fs.readFileSync('GoldArt/'+name+'.png');
 assert(art.readUInt32BE(0)===0x89504e47);
 if(['guards','forms'].includes(name))assert.deepEqual([art.readUInt32BE(16),art.readUInt32BE(20)],[2172,724]);
}
console.log('PASS: Golden House encounters, monsters, event branches, atlas dimensions');

const uiKeys=require('../Projects/GeoMod/minticons.cjs').keys;
const tipTable=mintLoc('cards');
for(const id of uiKeys){
 const prefix='GEO_MOD_TERM_'+id;
 assert(tipTable[prefix+'.title'] && tipTable[prefix+'.description'],id);
 assert(p.includes(Buffer.from('GeoMod/Tip'+id+'.ctex')),id);
}
console.log('PASS: '+uiKeys.length+' Golden House icons and hover descriptions');
for(const name of ['tide','lance','volt','abyss','shoot','melee']){
 const png=fs.readFileSync('GoldArt/'+name+'.png');
 assert.deepEqual([png.readUInt32BE(16),png.readUInt32BE(20),png[25]],[1536,1024,6],name);
}
console.log('PASS: enemy action sheets (6 RGBA atlases)');

