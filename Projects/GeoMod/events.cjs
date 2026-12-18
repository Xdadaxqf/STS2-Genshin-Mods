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
  const guest=[
 [
  [
   "GOLD",
   "听清第四响",
   "移除一张基础牌。",
   "最后一声回音带走了旧习。"
  ],
  [
   "REST",
   "重系钟绳",
   "恢复10点生命。",
   "钟绳不再磨手了。"
  ],
  [
   "LEAVE",
   "继续赶路",
   "不拿取任何东西。",
   "你走回了同伴身边。"
  ]
 ],
 [
  [
   "GOLD",
   "熔铸旧甲",
   "升级一张技能牌。",
   "匠人把最后一枚铆钉敲平。"
  ],
  [
   "REST",
   "拆卖铜扣",
   "获得54金币。",
   "铜扣一颗也没剩下。"
  ],
  [
   "LEAVE",
   "继续赶路",
   "不拿取任何东西。",
   "你走回了同伴身边。"
  ]
 ],
 [
  [
   "GOLD",
   "买下北斗",
   "支付35金币，升级一张牌。",
   "星光留在了牌面上。"
  ],
  [
   "REST",
   "接住流星",
   "获得3点最大生命。",
   "一点星火没入掌心。"
  ],
  [
   "LEAVE",
   "继续赶路",
   "不拿取任何东西。",
   "你走回了同伴身边。"
  ]
 ],
 [
  [
   "GOLD",
   "替人押镖",
   "失去5点生命，获得96金币。",
   "你顶着箭雨把镖送到了。"
  ],
  [
   "REST",
   "物归原主",
   "获得24金币并恢复6点生命。",
   "失主请你吃了一碗热面。"
  ],
  [
   "LEAVE",
   "继续赶路",
   "不拿取任何东西。",
   "你走回了同伴身边。"
  ]
 ]
]
  for(const [key,label,desc,end] of guest[events.findIndex(row=>row[0]===id)]){
   const base=stem+'.'+'pages.INITIAL.options.'+key
   texts[base+'.title']=label
   texts[base+'.description']=desc
   texts[stem+'.'+'pages.'+key+'.description']=end
  }
  classes.push('[RegisterSharedEvent]\npublic sealed class '+id+':RoadEvent {\n protected override IReadOnlyList<MegaCrit.Sts2.Core.Events.EventOption> WardenOptions()=>['+options.join(',')+'];\n}');
 }
 for(const [key,reason] of Object.entries({GUEST:'没有符合条件的牌，或金币、生命不足。',EMPTY:'金币不足。',OWNED:'你已经拥有这件遗物。',FULL:'药水栏已满。'}))texts['GEO_MOD_LOCK_'+key+'.description']=reason;
 return classes.join('\n')+'\n';
};
