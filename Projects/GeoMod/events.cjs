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
  classes.push('[RegisterSharedEvent]\npublic sealed class '+id+':RoadEvent {\n protected override IReadOnlyList<MegaCrit.Sts2.Core.Events.EventOption> GenerateInitialOptions()=>['+options.join(',')+'];\n}');
 }
 for(const [key,reason] of Object.entries({EMPTY:'金币不足。',OWNED:'你已经拥有这件遗物。',FULL:'药水栏已满。'}))texts['GEO_MOD_LOCK_'+key+'.description']=reason;
 return classes.join('\n')+'\n';
};
