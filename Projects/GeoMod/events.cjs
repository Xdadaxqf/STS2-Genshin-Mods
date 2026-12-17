const events=require('./encounters.json');
module.exports=loc=>{
 const texts=loc.events={},classes=[];
 for(const [id,title,intro,a,b,c,leave] of events){
  const stem='GEO_MOD_EVENT_'+id.toUpperCase();
  texts[stem+'.title']=title;
  texts[stem+'.pages.INITIAL.description']=intro;
  const options=[a,b,c,['离开',0,'Leave','',leave]].map(([verb,price,type,item,result],idx)=>{
   const key='ROUTE'+idx,base=stem+'.pages.INITIAL.options.'+key;
   const obj=type==='Leave'?'':loc[type.toLowerCase()+'s']['GEO_MOD_'+type.toUpperCase()+'_'+item.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()+'.title'];
   if(type!=='Leave'&&!obj)throw Error(item);
   texts[base+'.title']=verb;
   texts[base+'.description']=type==='Leave'?'不取走任何东西。':(price?'支付[gold]'+price+'[/gold]金币，':'')+({Relic:'获得遗物',Card:'将一张牌加入牌组：',Potion:'获得药水'})[type]+'[gold]'+obj+'[/gold]。';
   texts[stem+'.pages.'+key+'.description']=result;
   return type==='Leave'?'Leave("'+key+'")':type+'Choice<'+item+'>("'+key+'"'+(price?','+price:'')+')';
  });
  const [gold,paid,rest,healed]=[
 [
  "整理钟绳",
  "守钟人付了工钱。你走远后，山里又响了一声。",
  "听钟",
  "余音散去，肩上的酸痛也松了几分。"
 ],
 [
  "帮忙添柴",
  "匠人用钳子从炉边夹起钱袋，放进你手里。",
  "烤火",
  "炉火烘干了湿衣，你的手指渐渐暖和起来。"
 ],
 [
  "帮忙看摊",
  "挑担人回来时，把卖星光的零钱分给了你。",
  "沐浴星光",
  "一小片星光融进伤口，留下淡淡的暖意。"
 ],
 [
  "清点货物",
  "掌柜在簿上画了个勾，结清了工钱。",
  "借宿",
  "柜台后的客房里，你睡了个好觉。"
 ]
][events.findIndex(row=>row[0]===id)]
  for(const [key,label,desc,end] of [['GOLD',gold,'获得35金币。',paid],['REST',rest,'回复8点生命。',healed]]){
   const base=stem+'.'+'pages.INITIAL.options.'+key
   texts[base+'.title']=label
   texts[base+'.description']=desc
   texts[stem+'.'+'pages.'+key+'.description']=end
  }
  classes.push('[RegisterSharedEvent]\npublic sealed class '+id+':RoadEvent {\n protected override IReadOnlyList<MegaCrit.Sts2.Core.Events.EventOption> WardenOptions()=>['+options.join(',')+'];\n}');
 }
 for(const [key,reason] of Object.entries({EMPTY:'金币不足。',OWNED:'你已经拥有这件遗物。',FULL:'药水栏已满。'}))texts['GEO_MOD_LOCK_'+key+'.description']=reason;
 return classes.join('\n')+'\n';
};
