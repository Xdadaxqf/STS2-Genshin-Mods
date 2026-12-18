const fs=require('fs')
const lines=file=>fs.readFileSync(file+'.txt','utf8').trim().split(/\r?\n/).map(x=>x.split('|'))
module.exports=(loc,put)=>{
 const relics=['PlumHat','RedBeads','WhitePin','EarlyVase','SpringBell','LaughingPurse','HomaStaff','TwinPaper','ParlorSeal','ReturnKey','GoldenHat']
 lines('relics').forEach(([title,_,description,flavor],i)=>put('relics',relics[i],{title,description,flavor}))
 loc.events={}
 lines('events').forEach(([title,act,intro,...options],i)=>{
  const data={title,'pages.INITIAL.description':intro}
  for(let key of ['SPECIAL','PUBLIC','LEAVE']){
   const base='pages.INITIAL.options.'+key
   data[base+'.title']=options.shift().split(' · ').pop()
   data[base+'.description']=options.shift()
   data['pages.'+key+'.description']=options.shift()
  }
  if(i===1){
   let clues=['第三声很轻。枝条忽然抬起，地上多了一个白窝。','第三声很脆。两圈水纹碰在一起，水缸边缘露出一线黑。','第三声有点闷。雪上多了一串脚印，走到墙边就断了。']
   let names=['梅枝卸雪','薄冰开裂','猫儿落地']
   names.forEach((v,j)=>{
    data['pages.CLUE'+j+'.description']=clues[j]
    data['pages.INITIAL.options.SOUND'+j+'.title']=v
    data['pages.INITIAL.options.SOUND'+j+'.description']='认定这是第三声的来源。'
    data['pages.WRONG'+j+'.description']='「再听听，是'+v+'。」胡桃在雪上画了个鬼脸。'
   })
   data['pages.RIGHT.description']='「耳朵真灵！」她摇了摇铃铛。这回，第四声谁都听见了。'
  }
  if(i===4)for(let route of ['SPECIAL','PUBLIC'])data['pages.INITIAL.options.'+route+'.description']+='预计结算后生命为 {Life}。'
  Object.assign(loc.events,{HT_BALANCE:'需要至少 3 张攻击、3 张技能和 1 张能力牌。',HT_HIGH:'只有高于半血才能借出生命。',HT_LOW:'只有低于半血才能接受治疗。'})
  if(i===4){
   for(const [k,t,d,end] of [
    ['MATCH','与倒影重合','恰好半血。生命不变，获得归途钥匙。','两个影子合在一起，手心多了一枚温热的钥匙。'],
    ['STILL','在门槛上坐一会儿','恰好半血。获得 3 点最大生命。','你们挨肩坐着，直到门框长高了一截。'],
    ['GUEST','把多出的影子剪下','生命降至 {Life}，每失去 1 点生命获得 2 金币，最多 80 金币。本次共 {Gold} 金币。','剪下的影子落地，变成了叮当作响的铜钱。']
   ]){
    data['pages.INITIAL.options.'+k+'.title']=t
    data['pages.INITIAL.options.'+k+'.description']=d
    data['pages.'+k+'.description']=end
   }
  }
  put('events',['LostLetter','SnowChime','PaperPair','OldLedger','BeyondDoor'][i],data)
 })
 Object.assign(loc.events,{'HT_HP':'生命不足。','HT_MAX':'最大生命不足。','HT_GOLD':'金币不足。','HT_CARD':'牌组中没有符合条件的牌。','HT_FULL':'生命已满。','HT_OWNED':'已拥有这件遗物。','HT_COPY':'选择一张普通牌进行复制。'})
}


