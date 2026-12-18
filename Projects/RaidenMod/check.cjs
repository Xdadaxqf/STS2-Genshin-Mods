const fs=require('fs'),assert=require('assert'),crypto=require('crypto')
const b=fs.readFileSync('RaidenMod.pck'),u=i=>b.readUInt32LE(i)
let p=u(32),n=u(p),files={}
p+=4
for(let i=0;i<n;i++){
 let l=u(p),name=b.toString('utf8',p+4,p+4+l).replace(/\0/g,'').slice(10)
 p+=l+4
 let start=112+u(p),buf=b.subarray(start,start+u(p+8))
 assert(crypto.createHash('md5').update(buf).digest().equals(b.subarray(p+16,p+32)),name)
 files[name]=buf;p+=36
}
let powers=JSON.parse(files['localization/zhs/powers.json'])
let src=fs.readFileSync('Combat.cs','utf8'),catalog=fs.readFileSync('Catalog.cs','utf8')
// CalculatedDamageVar rejects callbacks bound to an AbstractModel/card instance.
for(const name of ['TriggerMultiplier','ChargeMultiplier']){
 assert(new RegExp('static decimal '+name+'\\(').test(src),name+' must be static')
 assert(src.includes('WithMultiplier('+name+')'),name+' must be used by WithMultiplier')
}
for(let [,id] of catalog.matchAll(/class (Storm\d+)\(/g)){
 assert(files[id+'.ctex']&&powers['RAIDEN_MOD_POWER_'+id.toUpperCase()+'.title'],id)
}
for(let [,id,k] of catalog.matchAll(/class (\w+)\(\):EiCard\((\d+),\d,CardType.Power/g))assert(files['Storm'+k+'.ctex'],id)
console.log(n,'entries verified',Object.keys(powers).length/3,'statuses')
let s={charge:0,used:true,triggers:2},energy=1,draws=0,damage=0,up=false
const N=(a,b)=>up?b:a,Charge=eval('(n)=>{'+src.split('void Charge(int n){')[1].split('Refresh();')[0].replace('int total','let total').replace('Math.Min','Math.min').replace('Math.Clamp(total,0,9)','Math.max(0,Math.min(total,9))')+'}'),Draw=v=>draws+=v,Hit=v=>damage+=v,Owner={},PlayerCmd={GainEnergy:v=>energy+=v}
let cases=src.split('\n').filter(x=>/case (51|53|62):/.test(x)).join('\n').replaceAll('await ','')
let play=eval('(i)=>{switch(i){'+cases+'}}')
for(let pair of [[51,53],[62,62]]){
 draws=damage=0
 for(let i=0;i<1000;i++){
  for(let id of pair){
   let cost=+catalog.match(new RegExp('EiCard\\('+id+',(\\d)'))[1]
   assert(energy>=cost);energy-=cost;Charge(cost);if(id===53)assert(s.charge>=2)
   let prev=draws;play(id);assert.equal(draws,prev+1)
  }
  assert.equal(energy,1);assert.equal(draws,2*(i+1))
 }
 console.log(pair,draws,damage,energy)
}

const cards=JSON.parse(files['localization/zhs/cards.json'])
assert.equal(Object.keys(cards).filter(k=>k.endsWith('.title')).length,92)
assert(cards['RAIDEN_MOD_CARD_CONVERGENCE.description'].includes('{CalculatedDamage:diff()}'))
assert(!/\d或\d|每回合仍只能拔刀|每回合限一次|每回合一次。/.test(JSON.stringify([powers,cards])))
for(const amount of [6,9,15])assert.equal(powers['RAIDEN_MOD_POWER_STORM39.smartDescription'].replace('{Amount}',amount),'每次拔刀时，获得'+amount+'点格挡和{Bonus}层雷眼。')
let total=0
for(const [,name] of catalog.matchAll(/class (\w+)\(\):EiCard\(/g)){
 const b=files[name+'.ctex'],w=b.readUInt32LE(8),h=b.readUInt32LE(12)
 assert(w*19===h*25&&b.length===52+w*h*4,name)
 for(let p=55;p<b.length;p+=4)assert(b[p]===255,name)
 total++
}
assert.equal(total,88)
console.log('88 full-frame textures and status text OK')
// Execute the slash branch with deterministic command substitutes.
let branch=src.split('case 4:')[1].split('case 5:')[0].replaceAll('await ','').replaceAll('int ','let ').replace('FullHit','((tide?108:72)+(s.storedDamage??0))').replace('Has<TideGuard>()','tide').replace('bool chain=CanChain','let chain='+src.split('internal bool CanChain=>')[1].split(';')[0]).replace('bool first','let first').replace('Has<Milk>()','false').replace('break;','')
let blocked=0,aoe=false
let Refined=false,tide=false
const slash=eval('(Ready,Block,Hit)=>{'+branch+'}')
function swing(shell=false){
 s.slashes??=0;
 slash(s.charge>=(shell?9:3),n=>blocked+=n,(n,all)=>{damage+=n;aoe=all})
}
for(const charge of [0,2,3,4,8,9]){
 s={charge,used:false};energy=draws=damage=0;aoe=false;swing()
 assert.deepEqual([damage,energy,draws,aoe],charge<3?[0,0,0,false]:charge===9?[72,2,2,true]:[charge*5,1,1,false])
}
s={charge:3,revolve:4,glowEyes:1,afterglow:6,eye:0};energy=draws=damage=blocked=0
swing();swing();swing()
assert.deepEqual([damage,energy,draws,s.charge,blocked,s.eye],[35,1,1,0,12,2])
s.charge=8;swing(true);assert.equal(s.charge,8)
s.charge=9;swing(true);assert.deepEqual([damage,energy,draws],[107,2,2])
const base=+src.match(/CalculationBaseVar\((\d+)m/)[1],extra=+src.match(/ExtraDamageVar\((\d+)m/)[1]
for(const upgraded of [0,1])for(const t of [0,1,3,10,100]){
 const a=+src.split("if(index==42){")[1].match(/CalculationBase.UpgradeValueBy\((\d+)m/)[1],b=+src.match(/ExtraDamage.UpgradeValueBy\((\d+)m/)[1]
 assert.equal(base+upgraded*a+(extra+upgraded*b)*t,upgraded?22+7*t:16+5*t)
}
assert(src.includes('case 42:int burst=(int)card.DynamicVars.CalculatedDamage.Calculate(null);s.eye-=SpareEyes;await Hit(burst,true)'))
console.log('Slash thresholds, repeated hits, refund, Shell, status stacking and damage coefficients OK')
for(let overflow of [0,1,4,12,17]){
 s={charge:8,dreams:1,dream:2,storedDamage:0};damage=draws=energy=0
 Charge(1+overflow);assert.equal(s.charge,9)
 swing();assert.deepEqual([damage,s.storedDamage,s.charge,energy,draws],[72+Math.min(144,12*overflow),0,0,3,4])
 Charge(9);swing();assert.equal(damage,144+Math.min(144,12*overflow))
}
s={charge:9,dream:0,storedDamage:0};Charge(5);assert.equal(s.storedDamage,0)
s.dreams=1;s.dream=3;Charge(6);Charge(-3);damage=0;swing();assert.equal(s.storedDamage,72);Charge(9);swing();assert.equal(damage,30+72+72+2*12)
const more=src.split('\n').filter(x=>/case (27|38|39|45|47|53|56|57|62|63|80|84):/.test(x)).join('\n').replaceAll('await ','').replace('int i','let i').replace('Math.Min','Math.min').replaceAll('Math.Min','Math.min')
const card={},Block=v=>blocked+=v,run=eval('(id)=>{switch(id){'+more+'}}')
for(up of [false,true]){
 for(let slashes of [0,1,2,4,9]){
  s={slashes};damage=0;run(57);assert.equal(damage,(up?36:28)+12*Math.min(4,slashes))
 }
 s={counter:0,bastion:0,returned:card,charge:0,afterglow:0,revolve:0}
 damage=energy=draws=0;run(27);run(45);assert.equal(damage,up?122:92);assert.equal(s.charge,3)
 run(84);damage=0;run(47);assert.equal(damage,up?45:31);run(80);assert.equal(s.counter,up?5:3)
 run(39);assert.equal(s.afterglow,up?9:6);run(38);assert.equal(draws,2);run(56);assert.equal(s.revolve,up?5:4)
 s.charge=1;run(53);assert.equal(energy,0);s.charge=2;run(53);assert.equal(energy,1)
 s.eye=2;run(63);assert.equal(s.eye,0);assert.equal(energy,2)
 s.triggers=0;run(62);assert.equal(energy,2);s.triggers=1;run(62);assert.equal(energy,3)
}
const upgrades=fs.readFileSync('升级调整.md','utf8').split('\n').filter(x=>x.startsWith('|')&&!x.startsWith('|-')&&!x.startsWith('| 卡牌')).map(x=>x.split('|'))
assert.equal(upgrades.length,17)
const rows=['调整一览.md','白卡调整.md'].map(f=>fs.readFileSync(f,'utf8')).join('\n').split('\n').filter(x=>/^\|[白蓝金]/.test(x))
const pool=require('./data.json').cards.concat(require('./expansion.json').map(x=>x.slice(1)))
for(const [rarity,label,count] of [['普','白',36],['罕','蓝',27],['稀','金',17]]){
 const group=pool.filter(x=>x[1][2]===rarity);assert.equal(group.length,count)
 for(const [name,kind,desc] of group){
  const row=rows.find(x=>x.startsWith('|'+label+'|'+name+'|'));assert(row,name)
  assert.notEqual(row.split('|')[3],row.split('|')[4]);if(!upgrades.some(x=>x[1]===name))assert.equal(row.split('|')[4],desc.replace('{CalculatedDamage:diff()}',name==='回风薙'?'11/15':'16/22'))
  const k=Object.keys(cards).find(x=>cards[x]===name&&x.endsWith('.title'));assert(k,name)
  assert.equal(cards[k.replace('.title','.description')],desc.replace(/。消耗。$/,'。').replace(/(\d+)\/(\d+)/g,'{IfUpgraded:show:$2|$1}'))
 }
}
console.log('Overflow cap/reset, combo finishers, storage, counters, thresholds and 80 card descriptions verified')
for(const [i,[name,kind,desc]] of pool.entries()){
 if(kind[2]!=='普')continue
 const code=src.split('   case '+i+':')[1].split('break;')[0]
 const pair=desc.match(/\d+\/\d+/)[0].replace('/',',')
 const values=Array.from(code.matchAll(/N\((\d+,\d+)\)/g),m=>m[1])
 const pairs=Array.from(desc.matchAll(/(\d+)\/(\d+)/g),m=>m[1]+','+m[2])
 if(i===40)pairs.push(pair)
 assert.deepEqual(values.sort(),pairs.sort(),name)
}
const simple=src.split('\n').filter(x=>/case (6|15|23|40|43):/.test(x)).join('\n').replaceAll('await ','')
const testCommon=eval('(i,StoreOne)=>{switch(i){'+simple.replace('int flowDraw','let flowDraw')+'}}')
for(up of [false,true]){
 s={charge:0,eye:0};damage=blocked=draws=0
 testCommon(6);assert.equal(s.charge,up?4:3)
 testCommon(15);assert.equal(s.eye,up?4:3)
 testCommon(40);assert.equal(damage,up?14:10)
 testCommon(23,()=>false);assert.deepEqual([blocked,draws],[0,1])
 testCommon(23,()=>true);assert.deepEqual([blocked,draws],[3,up?3:2])
 testCommon(43,()=>false);assert.equal(blocked,3)
 testCommon(43,()=>true);assert.deepEqual([s.eye,s.charge,s.craneDraw,blocked],up?[6,4,1,12]:[4,3,1,9])
 s.eye=4;draws=0;testCommon(15);assert.equal(draws,2)
}
console.log('36 common card value pairs and conditional effects verified')
const upgraded=x=>x.replace(/(\d+)\/(\d+)/g,'$2')
const ids=[]
for(const [,name,old,now] of upgrades){
 const i=pool.findIndex(c=>c[0]===name);ids.push(i)
 const desc=pool[i][2],k=Object.keys(cards).find(x=>cards[x]===name&&x.endsWith('.title'))
 assert.notEqual(old,now);assert.equal(upgraded(desc),now,name)
 assert.equal(cards[k.replace('.title','.description')],desc.replace(/。消耗。$/,'。').replace(/(\d+)\/(\d+)/g,'{IfUpgraded:show:$2|$1}'),name)
}
const code=ids.map(i=>src.split('\n').find(x=>x.includes('case '+i+':'))).join('\n')
 .replaceAll('await ','').replace('int foes=Battle.HittableEnemies.Count;','').replace('Math.Max','Math.max')
 .replace('Battle.HittableEnemies.Any(x=>x.Monster?.IntendsToAttack==true)','incoming')
 .replace('s.charge/N(3,2)','Math.floor(s.charge/N(3,2))')
const StoreOne=()=>false,Battle={HittableEnemies:{Count:1}}
const resource=eval('(i,foes=1,incoming=true)=>{switch(i){'+code+'}}')
for(up of [false,true]){
 function reset(charge=0){s={charge,eye:0,shadow:0,shadowCharge:0,nextCharge:0,screen:0,wide:0,raven:0,storedDamage:0};draws=0}
 const u=Number(up)
 for(const [i,amount] of [[2,3],[16,1],[18,2],[20,4],[40,1],[58,1],[60,2],[64,3]]){
  reset();s.returned=card;resource(i);assert.equal(s.eye,amount+u,i)
 }
 reset();s.eye=1;resource(58);assert.equal(s.eye,1)
 reset();resource(60,1,false);assert.equal(s.eye,0)
 for(let q=0;q<=9;q++){
  reset(q);resource(54);assert.equal(s.eye,Math.floor(q/(up?2:3)))
  reset(q);resource(49);assert.equal(s.charge,q<3?q+1+u:q)
  reset(q);resource(38);assert.equal(s.charge,Math.min(9,q+3+u));assert.equal(draws,q+3+u>=9?2:0)
 }
 reset();resource(3);assert.equal(s.charge,2+u)
 reset();resource(10,3);assert.equal(s.charge,3*(1+u))
 reset();resource(50);assert.equal(s.nextCharge,3+u)
 reset();resource(51);assert.equal(s.charge,0);s.used=true;resource(51);assert.equal(s.charge,2+u)
 reset();resource(26);assert.equal(s.shadowCharge,2+u);up=!up;resource(26);assert.deepEqual([s.shadow,s.shadowCharge],[13,3])
}
assert(src.includes('Charge(s.shadowCharge)'))
assert(powers['RAIDEN_MOD_POWER_STORM26.smartDescription'].includes('{Bonus}点愿力'))
console.log('17 resource upgrades verified in both modes, including conditions and mixed stacks')
// Both native upgrades are optional and must resolve from their original starter IDs.
assert(/RegisterArchaicToothTranscendence\(typeof\(DivineNaginata\)\)\]\s*\[RegisterCard.*class Naginata\(/.test(catalog))
assert(/RegisterTouchOfOrobasRefinement\(typeof\(EternalMusou\)\)\]\s*\[RegisterRelic.*class Musou:EngineRelic/.test(catalog))
assert(catalog.includes('EternalMusou():EngineRelic(RelicRarity.Ancient)'))
assert(catalog.includes('DivineNaginata():EiCard(85,1,CardType.Attack,CardRarity.Ancient,TargetType.AnyEnemy)'))
assert(!src.includes('GetRelic<Musou>'))
assert(src.includes('Relics.OfType<EngineRelic>()'))
assert(src.includes('charge=Refined?4:2,eye=(Refined?4:2)+(Has<Grass>()?2:0)'))
const main=fs.readFileSync('Main.cs','utf8')
assert(!/EternalMusou|DivineNaginata/.test(main))
for(const lang of ['zhs','eng']){
 const table=k=>JSON.parse(files['localization/'+lang+'/'+k+'.json'])
 assert.equal(table('cards')['RAIDEN_MOD_CARD_DIVINE_NAGINATA.title'],'薙刀术·雷光断')
 assert.equal(table('relics')['RAIDEN_MOD_RELIC_ETERNAL_MUSOU.title'],'梦想一心·万愿归宗')
}
assert(files['EternalMusou.ctex']&&files['DivineNaginata.ctex'])
const ancient=eval('()=>{'+src.split('case 85:')[1].split('break;')[0].replaceAll('await ','')+'}')
for(Refined of [false,true]){
 for(up of [false,true]){
  s={charge:0,storedDamage:0};damage=draws=0;ancient()
  assert.deepEqual([damage,draws,s.charge],up?[32,1,4]:[24,1,3])
 }
 s={charge:4,storedDamage:0};damage=energy=draws=0;swing()
 assert.deepEqual([damage,s.charge,energy,draws],[20,Refined?2:0,1,1])
 Charge(3);swing();assert.deepEqual([s.charge,energy,draws],[0,1,1])
 s.used=false;Charge(9);swing(true);assert.deepEqual([s.charge,energy,draws],[Refined?2:0,3,3])
 s={charge:9,storedDamage:144,dreams:1,dream:2,revolve:5};damage=0;swing(true)
 assert.deepEqual([damage,s.charge,s.storedDamage],[216,Refined?7:5,0])
 swing(true);assert.equal(damage,216)
 swing();assert.equal(s.charge,0)
}
console.log('Ancient mappings, text, base/plus, first slash refund, Shell and overflow passed')
const prizeNames=['StormCrown','TideGuard','WishHalo'],prizeLabels=['鸣神之冠','断海刀镡','千愿法轮']
const prizeLoc=JSON.parse(files['localization/zhs/relics.json'])
const victory=src.split('AfterCombatVictory(CombatRoom room){')[1].split('}')[0]
assert(victory.trim().startsWith('if(room.RoomType!=RoomType.Boss)return;'))
const rewards=[...victory.matchAll(/if\(!Has<(\w+)>\(\)\)await RelicCmd.Obtain<(\w+)>\(Owner\);/g)]
assert.deepEqual(rewards.map(x=>x[1]),prizeNames);assert.deepEqual(rewards.map(x=>x[2]),prizeNames)
const award=eval('(room,held)=>{'+victory.replace('RoomType.Boss','"Boss"').replaceAll(/Has<(\w+)>\(\)/g,'held.includes("$1")').replaceAll(/await RelicCmd.Obtain<(\w+)>\(Owner\)/g,'held.push("$1")')+'}')
for(const type of ['Monster','Elite','Boss'])for(let mask=0;mask<8;mask++){
 const held=prizeNames.filter((_,i)=>mask&(1<<i)),expected=[...held]
 if(type==='Boss'&&mask!==7)expected.push(prizeNames.find(x=>!held.includes(x)))
 award({RoomType:type},held);assert.deepEqual(held,expected)
}
for(const [i,id] of prizeNames.entries()){
 assert(catalog.includes('class '+id+'():EiRelic(RelicRarity.Event)'))
 assert.equal(prizeLoc['RAIDEN_MOD_RELIC_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()+'.title'],prizeLabels[i])
 const icon=files[id+'.ctex'];assert.equal(icon.length,52+256*256*4)
}
assert(src.includes('internal int FullHit=>(Has<TideGuard>()?108:72)+s.storedDamage;'))
assert(src.includes('if(Has<WishHalo>())Charge(3);'))
assert(src.includes('s.eye+=s.omen+(Has<StormCrown>()?2:0)'))
for(const [method,variable,bonus] of [['ModifyMaxEnergy','amount',2],['ModifyHandDraw','count',2]]){
 const formula=src.split('override decimal '+method+'(')[1].split('=>')[1].split(';')[0].replaceAll(/Has<(\w+)>\(\)/g,'held.includes("$1")')
 const value=eval('(player,held,'+variable+')=>'+formula)
 assert.equal(value(Owner,[],4),4);assert.equal(value({},[...prizeNames,'Shell'],4),4)
 assert.equal(value(Owner,[...prizeNames,'Shell'],4),4+bonus)
 assert.equal(value(Owner,prizeNames,4),method==='ModifyMaxEnergy'?5:6)
}
tide=true
for(Refined of [false,true]){
 s={charge:9,storedDamage:144,dreams:1,dream:2};energy=draws=damage=0;swing()
 assert.deepEqual([damage,draws,energy],[252,5,3])
 Charge(3);swing();assert.equal(draws,6);Charge(3);swing();assert.equal(draws,6)
 s.slashes=0;s.used=false;Charge(3);swing();assert.equal(draws,8)
}
console.log('Boss rewards: 24 room/inventory combinations, owner checks, 252 full hit and draw resets OK')
for(const lang of ['zhs','eng']){
 const strings=JSON.parse(files['localization/'+lang+'/cards.json'])
 const desc=name=>strings[Object.keys(strings).find(k=>k.endsWith('.title')&&strings[k]===name).replace('.title','.description')]
 for(const [k,v] of Object.entries(strings))if(k.endsWith('.description'))assert(!/(^|。)消耗。$/.test(v),k)
 for(const [name,part] of [['清响','消耗2层雷眼'],['留灯','消耗2点愿力'],['无想的一刀','消耗全部愿力'],['兜割','消耗1层反制'],['燕返','消耗了雷眼']])assert(desc(name).includes(part),name)
 console.log(lang,desc('清响'))
}
assert(src.includes('6 or 12 or 23 or 46=>[CardKeyword.Exhaust]')&&catalog.includes('index is 58 or 63 or 67 or 71 or 83;'))

tide=Refined=false
const castDream=eval('()=>{'+src.split('case 11:')[1].split('break;')[0]+'}')
s={charge:9,dreams:0,dream:0,storedDamage:0,triggers:1}
up=false;castDream();Charge(1);assert.equal(s.storedDamage,12)
up=true;castDream();Charge(2);assert.deepEqual([s.dreams,s.dream,s.storedDamage],[2,5,60])
Charge(40);assert.equal(s.storedDamage,288)
damage=energy=draws=0
Charge(-6);swing();assert.deepEqual([damage,s.charge,s.storedDamage],[15,2,288])
Charge(1);swing();assert.equal(s.charge,0)
Charge(9);swing();assert.deepEqual([damage,s.charge,s.storedDamage,energy,draws],[390,0,0,4,7])
for(let q=3;q<=9;q++)for(let triggers of [0,1,4]){
 s={charge:q,triggers,storedDamage:0};swing();assert.equal(s.charge,(triggers||q>=6)&&q<9?2:0)
}
assert(powers['RAIDEN_MOD_POWER_STORM86.smartDescription'].includes('{Amount}'))
console.log('Mixed Dream stacks, bank preservation and full release, 21 combo thresholds passed')
const scenes=new Set(),gestures=new Set()
for(let name of ['Statue','Puppet','Sweet','Spring']){
 const img=files[name+'.ctex']
 assert(img.readUInt32LE(8)>1500&&img.readUInt32LE(12)>750,name)
 scenes.add(crypto.createHash('sha256').update(img).digest('hex'))
}
for(const name of ['Point','Rock','Paper','Scissors']){
 const arm=files['Arm'+name+'.ctex']
 assert.deepEqual([arm.readUInt32LE(8),arm.readUInt32LE(12)],[422,1200])
 const a=(x,y)=>arm[55+4*(y*422+x)]
 assert(a(name==='Point'?171:197,365)>200)
 for(let y=0;y<1200;y+=10)assert(!a(0,y)&&!a(421,y))
 if(name==='Point')assert(a(163,15)>150)
 gestures.add(crypto.createHash('sha256').update(arm).digest('hex'))
}
assert.equal(scenes.size,4);assert.equal(gestures.size,4)
console.log('PASS four event scenes, four transparent hand gestures and pivots')
const cardPrints=new Map()
for(const [,name] of catalog.matchAll(/class (\w+)\(\):EiCard\(/g)){
 const digest=crypto.createHash('sha256').update(files[name+'.ctex'].subarray(52)).digest('hex')
 assert(!cardPrints.has(digest),name+' duplicates '+cardPrints.get(digest))
 cardPrints.set(digest,name)
}
assert.equal(cardPrints.size,88)
console.log('PASS 88 unique card illustrations')
assert(files['Storm87.ctex'])
assert(cards['RAIDEN_MOD_STORED_CARD.displayName'].includes('{StoredName}'))
assert(catalog.includes('87=>s.StoredCount')&&catalog.includes('SyncBadge<Storm87>(c,87)'))
assert(src.includes('StoredCount=>stored==null?0:1')&&src.includes('s.stored=null'))
assert(!fs.readFileSync('Visual.cs','utf8').includes('Resources'))
assert(fs.readFileSync('Status.cs','utf8').includes('HoverTipFactory.FromCard(card)'))
console.log('PASS stored card badge linkage and native preview')

for(const id of [86,87])for(const plus of [false,true])for(const used of [false,true]){
 const state={used,eye:0,counter:0},result=[0,0,0]
 const body=src.split('case '+id+':')[1].split('break;')[0].replaceAll('await ','')
 new Function('s','N','Block','Draw','Charge',body)(state,(a,b)=>plus?b:a,...result.map((_,i)=>v=>result[i]+=v))
 assert.deepEqual([...result,state.eye,state.counter],id===86?[plus?12:9,2,0,plus?7:5,0]:[plus?18:14,0,used?(plus?3:2):0,0,3])
}
console.log('PASS both new Ancient cards, base/plus before and after slash')
// Run the live case bodies with deterministic substitutes for combat commands.
const soloCases=src.split('\n').filter(x=>/case (30|41|72|75|82):/.test(x)).join('\n').replaceAll('await ','').replace('bool attack','let attack')
const solo=eval('(i,t,StoreOne)=>{switch(i){'+soloCases+'}}')
const spare=eval('()=>'+src.split('int SpareEyes=>')[1].split(';')[0].replace('Math.Clamp(s.eye-1,0,2)','Math.min(2,Math.max(0,s.eye-1))'))
assert(src.includes('return m.Triggers+m.SpareEyes;'))
const returnBody=src.split('int extraDraw=')[1].split('if(s.shadow>0)')[0].replaceAll('await ','').replace('CreatureCmd.GainBlock(Me,s.butterfly,ValueProp.Unpowered,null)','Block(s.butterfly)').replace('CardPileCmd.Draw(c,extraDraw,Owner)','Draw(extraDraw)')
const CardType={Skill:1,Attack:2,Power:3}
const retrieve=eval('(card)=>{let extraDraw='+returnBody+'}')
const protect=eval('()=>{'+src.split('\n').find(x=>x.includes('if(s.armorHits>0)')).replace('await CreatureCmd.GainBlock(Me,3,ValueProp.Unpowered,null)','Block(3)')+'}')
const nextTurn=eval('()=>{'+src.split('\n').find(x=>x.includes('s.followUp=s.tigerNext;'))+'}')
for(up of [false,true]){
 for(let eye=0;eye<=9;eye++)for(let hits=0;hits<=10;hits++){
  s={eye};let spent=spare()
  assert.equal(eye-spent,eye===0?0:Math.max(1,eye-2))
  let newDamage=(up?22:16)+(hits+spent)*(up?7:5)
  if(hits>=7)assert(newDamage<=(up?22:16)+hits*(up?9:7))
 }
 for(let incoming of [true,false])for(let counter of [0,1,5])for(let dead of [true,false]){
  s={counter};damage=0;solo(30,{Monster:{IntendsToAttack:incoming},IsDead:dead})
  const spent=Number(!incoming&&!dead&&counter>0)
  assert.deepEqual([s.counter,damage],[counter+Number(incoming)-spent,(up?12:9)+6*spent])
 }
 s={triggers:0,eye:0,armorHits:0};draws=blocked=0
 solo(41);assert.deepEqual([draws,s.armorHits],[0,0])
 s.triggers=1;solo(41);solo(41);assert.deepEqual([draws,s.armorHits],[2,4])
 blocked=0;for(let i=0;i<5;i++)protect();assert.deepEqual([blocked,s.armorHits],[12,0])
 let stores=0;const store=()=>{stores++;return true}
 blocked=0;solo(72,null,store);assert.deepEqual([stores,blocked],[0,0])
 s.returned={};solo(72,null,store);assert.deepEqual([stores,blocked],[1,6])
 for(let Type of [1,2,3]){
  s={craneDraw:1,butterflyDraw:0,butterfly:0,followUp:0,tiger:0,counter:0};solo(75,null,store);solo(82)
  s.tigerNext=s.tiger;nextTurn();blocked=draws=0;retrieve({Type})
  const amount=up?9:6
  assert.deepEqual([draws,s.craneDraw,blocked,s.followUp],[2,0,Type===1?amount:0,(up?12:8)+(Type===2?amount:0)])
  nextTurn();assert.deepEqual([s.tigerNext,s.followUp],[0,0])
 }
}
assert(src.includes('if(s.stored!=null||Owner.PlayerCombatState!.Hand.Cards.Count==0)return false'))
assert(src.includes('if(!s.firstCounter){')&&src.includes('s.firstCounter=true;s.tigerNext=s.tiger;'))
assert(src.includes('int bonus=s.followUp;s.followUp=0;'))
console.log('PASS solo builds: eye surplus, armor, storage, butterfly, riposte and delayed damage')
