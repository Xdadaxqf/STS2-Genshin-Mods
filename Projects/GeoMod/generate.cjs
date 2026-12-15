const fs=require('fs'),assert=require('assert');
const lines=f=>fs.readFileSync(f+'.tsv','utf8').trim().split(/\r?\n/);
let out='namespace GeoMod;\n',loc={cards:{},relics:{},potions:{},characters:{}},assets=[],pool,i,counts={},pot=false;
function label(table,id,name,desc){
 let key='GEO_MOD_'+table.slice(0,-1).toUpperCase()+'_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase();
 loc[table][key+'.title']=name;loc[table][key+'.description']=require('./glossary.cjs').mark(id,desc);
 if(table==='relics')loc[table][key+'.flavor']='岩庭 · '+name;
 assets.push(id);
}
const text={hit:'造成@点伤害',aoe:'对全体造成@点伤害',times:'共攻击@次',pillar:'生成@根岩脊',block:'获得@格挡',pulse:'全部岩脊共鸣@次',charge:'获得@岩能',draw:'抽@张牌',collapse:'摧毁全部岩脊，每根对全体造成@伤害',cap:'本场岩脊上限增加@',per:'每根岩脊追加@伤害',base:'本场每根岩脊伤害增加@',grow:'每轮共鸣后岩脊伤害永久提高@（本场）',auto:'回合结束额外共鸣@轮',jade:'获得@玉璋',bash:'造成玉璋值@%的伤害',shatter:'消耗全部玉璋，造成其@%的伤害',double:'玉璋翻倍',energy:'获得@能量',armor:'每回合获得@玉璋',thorn:'玉璋吸收攻击时反击受击前玉璋的@%',compound:'回合结束玉璋增长@%',wave:'对全体造成玉璋值@%的伤害',bonus:'每次获得玉璋额外获得@点',fallen:'对全体造成@伤害，本回合石化的目标受到三倍伤害',gather:'每根岩脊获得1岩能',stun:'石化目标，跳过一次行动',cost:'天星消耗降至@岩能',flare:'本回合天星伤害翻倍',climb:'每次天星后本场天星伤害提高@',income:'每回合获得@岩能',stance:'获得@枪势',poise:'每回合获得@枪势',echo:'枪术攻击额外执行一轮',steady:'枪势不再减半',chain:'每打出一张枪术牌（含本牌），结算后获得@枪势',pact:'契约：本回合累计打出@张牌，否则失去8生命',gold:'获得@金币',debt:'下回合少1能量',punish:'本场每完成一份契约追加@伤害',wealth:'每@金币使攻击每段增伤1',patron:'每回合前两份完成的契约各提供1能量并抽2张',convert:'消耗全部金币获得等量玉璋',crown:'本场共鸣次数、玉璋、枪术段数、天星与契约奖励翻倍。每回合额外2能量并抽2张',gift:'每回合获得@能量',choose:'选择升岩或守玉',meteor:'消耗所需岩能，对全体造成@伤害并石化，共鸣一次（本次最多返还消耗减1）',pardon:'本回合违约免罚',boost:'本回合玉璋和岩元素伤害翻倍'};
function describe(ops){
 return ops.filter(x=>!['retain','exhaust','ethereal'].includes(x)).map(op=>{
 let [,k,a,b]=op.match(/^([a-z]+)(\d+)(?:\/(\d+))?$/);assert(text[k],op);
 return text[k].replace('@',b?'{IfUpgraded:show:'+b+'|'+a+'}':a)
 }).join('。')+'。'
}
for(let line of lines('cards')){
 if(line.startsWith('#')){let [_,p,...n]=line.split(' ');pool=p;i=0;counts[p]=n.map(Number);continue}
 let [name,cost,t,...ops]=line.split(' ');i++;
 let id=pool==='Special'?['GeoStrike','GeoGuard','Core','Rise','Ward','Meteor'][i-1]:pool+String(i).padStart(2,'0');
 let rar=pool==='Special'?(i<3?'Basic':'Token'):['Common','Uncommon','Rare'][counts[pool].findIndex(n=>n>0)];
 if(pool!=='Special')counts[pool][['Common','Uncommon','Rare'].indexOf(rar)]--;
 let [a,b=a]=cost.split('/'),type=({M:'Attack',A:'Attack',P:'Power'})[t]||'Skill',target=({M:'AllEnemies',A:'AnyEnemy',T:'AnyEnemy'})[t]||'Self';
 label('cards',id,name,(pool==='Spear'?'枪术。':'')+describe(ops));
 out+='[RegisterCard(typeof(Strata))]\npublic sealed class '+id+'():GeoCard('+a+','+b+',CardType.'+type+',CardRarity.'+rar+',TargetType.'+target+',"'+pool+'","'+ops.join(' ')+'");\n';
}
for(let v of Object.values(counts))assert(v.every(n=>n===0));
for(let line of lines('items')){
 if(line.startsWith('#')){pot=true;continue}
 let [id,name,r,...desc]=line.split(' '),op=desc.join(' ');
 label(pot?'potions':'relics',id,name,pot?describe(desc):op);
 out+=pot?'[RegisterPotion(typeof(Flasks))]\npublic sealed class '+id+'():Vial(PotionRarity.'+r+',"'+op+'");\n':'[RegisterRelic(typeof(Seals))]\npublic sealed class '+id+'():SealBase(RelicRarity.'+r+')'+(id==='Heart'?' { }':' ;')+'\n'
}
for(let [k,v] of Object.entries({title:'岩庭守约人',titleObject:'岩庭守约人',description:'铸岩为脊，护玉成璋。\\n集满10岩能使天星降临。',unlockText:'已解锁',pronounSubject:'他',pronounObject:'他',pronounPossessive:'他的',possessiveAdjective:'他的',cardsModifierTitle:'岩庭',cardsModifierDescription:'岩庭守约人的卡牌',goldMonologue:'契约已成。',eventDeathPrevention:'岩庭庇护',aromaPrinciple:'山石'}))loc.characters['GEO_MOD_CHARACTER_WARDEN.'+k]=v;
assert.equal(assets.length,117);out+=require('./glossary.cjs').compile(loc);out+=require('./events.cjs')(loc);
fs.writeFileSync('Catalog.g.cs',out.replace('Heart():SealBase(RelicRarity.Starter) { }','Heart:HeartLogic { }'));
fs.mkdirSync('Localization',{recursive:true});
for(let [k,v] of Object.entries(loc))fs.writeFileSync('Localization/'+k+'.json',JSON.stringify(v,null,2));
require('./pack.cjs')(loc,assets);





