module.exports=loc=>{require('./minticons.cjs').labels(loc);
 for(const id of ['NORTH_BANK','MINT_VAULT','LEDGER']){
  let k='GEO_MOD_EVENT_'+id,ev=loc.events;
  for(const [route,name,desc,end] of [
   ['CREDIT','账单寄往北国银行','预支150金币。若赴约，第四幕需结账或接受额外挑战。','「钟离先生？公子大人给您留了信用额度。」'],
   ['PAY','如数偿还','支付200金币。公子开场获得2虚弱和2易伤。','「先生居然带钱了！」请继续选择一件物品。'],
   ['FIGHT','以武抵债','公子首阶段额外80生命。击破后恢复25生命并补满岩能。','「这正合我意。」请继续选择一件物品。'],
   ['SEAL','出示契约','累计履约10次，自动抵消一次未打断的吞天之鲸。','「契约已成。」请继续选择一件物品。'],
   ['MORE','再记一笔','获得150金币、恢复15生命。公子每阶段开局额外获得2力量。','经理默默放下笔。请继续选择一件物品。']
  ]){
   if((id==='LEDGER')!==(route==='CREDIT'))continue;
   let b=k+'.pages.INITIAL.options.'+route;ev[b+'.title']=name;ev[b+'.description']=desc;ev[k+'.pages.'+route+'.description']=end;
  }
 }
 loc.acts={'GEO_GOLD.title':'黄金屋'};
 loc.monsters={};loc.encounters={};
 const moves={AIM:'架枪瞄准',SHOT:'灼热弹丸',MISS:'哑火',LOAD:'换弹',COVER:'水幕掩护',HEAL:'紧急救援',WATER:'水弹',SWEEP:'横扫',LIFT:'举锤',HAMMER:'霹雳重锤',DENT:'失衡',IGNITE:'布刃',HIDE:'潜行',CLAIM:'追债',EXPOSE:'现身',SLASH:'撤步斩',TWIN:'水形剑',FLASH:'断流·闪',VEIL:'水幕',SURGE:'狂澜',BURST:'断流·爆',MASK:'邪眼解放',EDGE:'雷刃',RUSH:'邪眼疾驰',LOCK:'雷极锁定',BOLT:'落雷',PIERCE:'雷霆贯穿',ARMOR:'魔王武装',LAND:'魔王降临',WEAVE:'水雷交织',CUT:'尽灭闪',CALL:'深海召唤',WHALE:'吞天之鲸',BREAK:'虚脱',CHAIN:'魔王连斩',NIGHT:'星海寂灭'};
 for(const [id,title] of Object.entries({FLAME_GUARD:'火铳游击兵',TIDE_GUARD:'水铳重卫士',THUNDER_GUARD:'雷锤前锋军',DEBT_BLADE:'火之债务处理人',CHILDE:'达达利亚'})){
  const key='GEO_MOD_MONSTER_'+id;
  loc.monsters[key+'.name']=title;
  for(const [m,t] of Object.entries(moves))loc.monsters[key+'.moves.'+m+'.title']=t;
 }
 for(const [id,title] of Object.entries({MINT_GUARD:'铸币长廊',DEBT_GATE:'金库门卫',DUEL_GOLD:'公子 · 达达利亚'})){
  let k='GEO_MOD_ENCOUNTER_'+id;loc.encounters[k+'.title']=title;loc.encounters[k+'.loss']='黄金屋的门又合上了。';
 }
 function visit(id,title,intro,options){
  let k='GEO_MOD_EVENT_'+id,ev=loc.events;
  ev[k+'.title']=title;ev[k+'.pages.INITIAL.description']=intro;
  if(id==='NORTH_BANK')options.push(['REST','领取利息','获得现有金币的25%，最多120金币。','柜员在存折上盖了章。'],['GOLD','借用静室','恢复18点生命。','隔着厚重的门，算盘声渐渐远了。']);
  else options.push(['REST','试穿封甲','获得6点最大生命。','甲片随着呼吸开合。'],['GOLD','启封药箱','恢复26点生命。','药箱里还剩最后一支。']);
  for(let [route,name,desc,end] of options){
   let base=k+'.pages.INITIAL.options.'+route;
   ev[base+'.title']=name;ev[base+'.description']=desc;ev[k+'.pages.'+route+'.description']=end;
  }
 }
 visit('NORTH_BANK','北国银行 · 两份落款','「钟离先生，公子大人的信里还夹着三页作战记录。」掌柜压低了声音。「只能看一页。您看，我还想保住这份差事。」',[
 ['P1','避水珠','断流上限从5降至3。','水滴沿着纸边滑落，没留下一丝痕迹。'],
 ['P2','绝缘石','雷极每6张牌才累积1层。','紫电在石中一闪，归于沉寂。'],
 ['P3','定海印','吞天之鲸打断门槛从120降至90。每多一名存活玩家，额外所需伤害从75降至55。','鲸影旁标出一道细小的裂纹。'],
 ['CERT','出示履约记录','已履约10次。自动抵消一次未打断的吞天之鲸。','「若连契约都不守，我可就没脸再见先生了。」']]);
 visit('MINT_VAULT','封存库 · 借物有期','「借据上的归还日期是明日。」钟离提笔签字。「如此，明日还得来一趟。」',[
 ['P1','千岩旧盾','达达利亚每次变身时获得16玉璋。','旧盾内侧，仍刻着千岩军的誓言。'],
 ['P2','回音石','每阶段首次在回合开始时拥有满岩脊，额外共鸣一次。','石中响起低沉的回音。'],
 ['P3','观星盘','首次深海召唤时补满岩能。','盘中的星点静静落在鲸影之上。']]);
};


