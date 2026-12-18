const fs=require('fs'),assert=require('assert');
const lines=f=>fs.readFileSync(f+'.tsv','utf8').trim().split(/\r?\n/);
let out='namespace GeoMod;\n',loc={cards:{},relics:{},potions:{},characters:{}},assets=[],pool,i,counts={},pot=false;
function label(table,id,name,desc){
 let key='GEO_MOD_'+table.slice(0,-1).toUpperCase()+'_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase();
 loc[table][key+'.title']=name;loc[table][key+'.description']=require('./glossary.cjs').mark(id,desc);
 if(table==='relics')loc[table][key+'.flavor']='岩庭 · '+name;
 assets.push(id);
}
const text={chorus:'本场战斗中，每根岩脊的共鸣攻击所有敌人',xpulse:'全部岩脊共鸣X@次',battery:'每根岩脊获得1能量，最多@点',impact:'立即召唤天星砸向全体，造成@点伤害并晕眩所有敌人',hit:'造成@点伤害',aoe:'对全体造成@点伤害',times:'共攻击@次',pillar:'生成@根岩脊',block:'获得@格挡',pulse:'全部岩脊共鸣@次',charge:'获得@岩能',draw:'抽@张牌',collapse:'摧毁全部岩脊，每根对全体造成@伤害',cap:'本场岩脊上限增加@',per:'每根岩脊追加@伤害',base:'本场每根岩脊伤害增加@',grow:'每轮共鸣后岩脊伤害永久提高@（本场）',auto:'回合结束额外共鸣@轮',jade:'获得@玉璋',bash:'造成玉璋值@%的伤害',shatter:'消耗全部玉璋，造成其@%的伤害',double:'玉璋翻倍',energy:'获得@能量',armor:'每回合获得@玉璋',thorn:'玉璋吸收攻击时反击受击前玉璋的@%',compound:'回合结束玉璋增长@%',wave:'对全体造成玉璋值@%的伤害',bonus:'每次获得玉璋额外获得@点',fallen:'对全体造成@伤害，处于石化的目标受到三倍伤害',gather:'每根岩脊获得1岩能',stun:'石化目标，施加1层缩小',cost:'天星消耗降至@岩能',flare:'本回合天星伤害翻倍',climb:'每次天星后本场天星伤害提高@',income:'每回合获得@岩能',stance:'获得@枪势',poise:'每回合获得@枪势',echo:'枪术攻击额外执行一轮',steady:'枪势不再减半',chain:'每打出一张枪术牌（含本牌），结算后获得@枪势',assault:'契约：本回合打出2张攻击牌（含本牌）',balance:'契约：本回合打出攻击牌和技能牌各1张（含本牌）',commerce:'契约：本回合金币发生变化或完成另一份契约',craft:'契约：本回合打出2张技能牌（含本牌）',pact:'契约：本回合累计打出@张牌，否则失去8生命',gold:'获得@金币',debt:'下回合少1能量',punish:'本场每完成一份契约追加@伤害',wealth:'每@金币使攻击每段增伤1',patron:'每回合前两份完成的契约各提供2能量并抽2张',convert:'获得相当于当前金币6%的玉璋（向下取整），不消耗金币',crown:'进入岩王帝君形态。本场共鸣次数、玉璋、枪术段数、天星与契约奖励翻倍。每回合额外2能量并抽2张',gift:'每回合获得@能量',choose:'选择升岩或守玉加入手牌，费用为1',meteor:'消耗所需岩能，对全体造成@伤害并石化，共鸣一次（本次最多返还消耗减1）',pardon:'本回合违约免罚',boost:'本回合玉璋和岩元素伤害翻倍'};
function describe(ops){
 return ops.filter(x=>!['retain','exhaust','ethereal'].includes(x)).map(op=>{
 let [,k,a,b]=op.match(/^([a-z]+)(\d+)(?:\/(\d+))?$/);assert(text[k],op);
 if(k==='xpulse')return '全部岩脊共鸣{IfUpgraded:show:X+1|X}次';
 return text[k].replace('@',b?'{IfUpgraded:show:'+b+'|'+a+'}':a)
 }).join('。')+'。'
}
const badges=[];
for(let line of lines('cards')){
 if(line.startsWith('#')){let [_,p,...n]=line.split(' ');pool=p;i=0;counts[p]=n.map(Number);continue}
 let [name,cost,t,...ops]=line.split(' ');i++;
 let id=pool==='Special'?['GeoStrike','GeoGuard','Core','Rise','Ward','Meteor','PeakRain','StarCall'][i-1]:pool+String(i).padStart(2,'0');
 let rar=pool==='Special'?(i<3?'Basic':'Token'):['Common','Uncommon','Rare'][counts[pool].findIndex(n=>n>0)];
 if(pool!=='Special')counts[pool][['Common','Uncommon','Rare'].indexOf(rar)]--;
 if(id==='Star13'||id==='Pillar18')rar='Uncommon';
 if(id==='PeakRain'||id==='StarCall')rar='Ancient';
 
 if(id==='Spear01'||id==='Star01')out+='[RegisterArchaicToothTranscendence(typeof('+(id==='Spear01'?'PeakRain':'StarCall')+'))]\n';
 if(t==='P')badges.push({id,name,ops});
 let [a,b=a]=(cost==='X'?'0':cost).split('/'),type=({M:'Attack',A:'Attack',P:'Power'})[t]||'Skill',target=({M:'AllEnemies',A:'AnyEnemy',T:'AnyEnemy'})[t]||'Self';
 label('cards',id,name,((pool==='Spear'||id==='PeakRain')?'枪术。':'')+describe(ops));
 out+='[RegisterCard(typeof(Strata))]\npublic sealed class '+id+'():GeoCard('+a+','+b+',CardType.'+type+',CardRarity.'+rar+',TargetType.'+target+',"'+(id==='PeakRain'?'Spear':id==='StarCall'?'Star':pool)+'","'+ops.join(' ')+'")'+(cost==='X'?' { protected override bool HasEnergyCostX=>true; }':';')+'\n';
}
for(let v of Object.values(counts))assert(v.every(n=>n===0));
for(let line of lines('items')){
 if(line.startsWith('#')){pot=true;continue}
 let [id,name,r,...desc]=line.split(' '),op=desc.join(' ');
 label(pot?'potions':'relics',id,name,pot?describe(desc):op);
 out+=pot?'[RegisterPotion(typeof(Flasks))]\npublic sealed class '+id+'():Vial(PotionRarity.'+r+',"'+op+'");\n':'[RegisterRelic(typeof(Seals))]\npublic sealed class '+id+'():SealBase(RelicRarity.'+r+')'+(id==='Heart'?' { }':' ;')+'\n'
}
for(let [k,v] of Object.entries({title:'钟离',titleObject:'钟离',description:'铸岩为脊，护玉成璋。\\n集满20岩能使天星降临。',unlockText:'已解锁',pronounSubject:'他',pronounObject:'他',pronounPossessive:'他的',possessiveAdjective:'他的',cardsModifierTitle:'岩庭',cardsModifierDescription:'钟离的卡牌',goldMonologue:'契约已成。',eventDeathPrevention:'岩庭庇护',aromaPrinciple:'山石'}))loc.characters['GEO_MOD_CHARACTER_WARDEN.'+k]=v;
assert.equal(assets.length,121);loc.relics['GEO_MOD_RELIC_IMPERIAL_HEART.title']='帝君之心';loc.relics['GEO_MOD_RELIC_IMPERIAL_HEART.description']=require('./glossary.cjs').mark('ImperialHeart','开战获得30玉璋、2岩脊。每回合获得3岩能及地心。持盾时攻击增伤20%。');loc.relics['GEO_MOD_RELIC_IMPERIAL_HEART.flavor']='磐岩犹在，契约长存。';out+=require('./glossary.cjs').compile(loc);out+=require('./events.cjs')(loc);
out+=require('./powers.cjs').generate(badges.sort((a,b)=>Number(a.id==='Pillar17')-Number(b.id==='Pillar17')),describe);
fs.writeFileSync('Catalog.g.cs',out.replace('public sealed class Heart()', '[RegisterTouchOfOrobasRefinement(typeof(ImperialHeart))] public sealed class Heart()').replace('Heart():SealBase(RelicRarity.Starter) { }','Heart:HeartLogic { }'));
loc.powers={'GEO_MOD_POWER_PETRIFIED.title':'石化','GEO_MOD_POWER_PETRIFIED.description':'施加时附加1层缩小。星陨对该目标造成三倍伤害。该目标回合结束时移除。','GEO_MOD_POWER_PETRIFIED.smartDescription':'受到星陨的伤害变为三倍。回合结束时移除。'};
require('./gold.cjs')(loc);fs.mkdirSync('Localization',{recursive:true});
Object.assign(loc.powers,require("./powers.cjs").labels);
loc.rest_site_ui={
 'OPTION_GEO_TRIAL.name':'试炼之契',
 'OPTION_GEO_TRIAL.description1':'一阶 · 磐石｜敌人入场时生命上限与当前生命增加35%（向上取整）。\n战后每人额外选牌1次（普通战牌池）。全队共享，消耗选择者的营火行动。',
 'OPTION_GEO_TRIAL.description2':'二阶 · 兵锋｜保留一阶。敌人入场时获得2点力量和5层覆甲（联机提高）。\n战后每人再加2组选牌和1件随机遗物，共额外选牌3次。全队共享，消耗选择者的营火行动。',
 'OPTION_GEO_TRIAL.description3':'三阶 · 磨损｜保留前两阶。开战时全队获得1层虚弱和2层易伤。\n战后每人再得1瓶随机药水，普通战、精英战、首领战分别多得30、60、100金币。全队共享，消耗选择者的营火行动。'
};
Object.assign(loc.relics,{
 'GEO_MOD_RELIC_TRIAL_SEAL.title':'试炼之契',
 'GEO_MOD_RELIC_TRIAL_SEAL.description':'全队累积生效。每人独享战后追加奖励。\n一阶：敌人生命与上限+35%。额外选牌1次。\n二阶：敌人获得2点力量、5层覆甲（联机提高）。再加2次选牌和1件随机遗物。\n三阶：全队开战获得1层虚弱、2层易伤。再加1瓶随机药水及普通战30、精英战60、首领战100金币。\n额外选牌按普通战稀有度生成。无战利品时不追加。',
 'GEO_MOD_RELIC_TRIAL_SEAL.flavor':'“旅行者，前面的家伙怎么又变厉害了？”'
});
for(let [k,v] of Object.entries(loc))fs.writeFileSync('Localization/'+k+'.json',JSON.stringify(v,null,2));
require('./pack.cjs')(loc,assets);











