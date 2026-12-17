const labels={};
exports.labels=labels;
exports.generate=(badges,describe)=>{
 let classes='',cases='';
 for(const [i,{id,name,ops}] of badges.entries()){
  const cls='Badge'+String(i+1).padStart(2,'0'),key='GEO_MOD_POWER_'+cls.toUpperCase();
  const op=ops[0].match(/^[a-z]+/)[0];
  const counter=['grow','climb'].includes(op)?op:'';
  const desc=({grow:'每轮共鸣后提高岩脊伤害。数字显示本场由此累计增加的伤害。',climb:'每次天星后提高天星伤害。数字显示本场累计增加的伤害。',steady:'回合结束时枪势不再减半。',cap:'本场战斗的岩脊上限已提高。',wealth:'根据当前金币提高每段攻击伤害。',chorus:'每根岩脊共鸣时攻击所有敌人，仍只获得1岩能。',cost:'天星仍需满20岩能才能打出，实际消耗10岩能。'})[op]||describe(ops).replace(/\{IfUpgraded:show:(\d+)\|(\d+)\}/g,'$2（升级后$1）');
  labels[key+'.title']=name;
  labels[key+'.description']=labels[key+'.smartDescription']=desc;
  classes+='[RegisterPower] public sealed class '+cls+'():AbilityBadge("'+counter+'");\n';
  cases+='   '+id+' => AddBadge<'+cls+'>(c,card),\n';
 }
 return classes+'public abstract partial class HeartLogic {\n Task ShowBadge(PlayerChoiceContext c,CardModel card)=>card switch {\n'+cases+'   _=>Task.CompletedTask\n };\n}\n';
};
