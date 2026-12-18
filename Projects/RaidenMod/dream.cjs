module.exports=(loc,assets)=>{
 ;(loc.acts??={})['RAIDEN_DREAM.title']='须臾百梦'
 let k='RAIDEN_MOD_MONSTER_DREAM_SHOGUN'
 ;(loc.monsters??={})[k+'.name']='雷电将军'
 for(let [id,v] of Object.entries({CUT:'薙草之稻光',WARD:'永恒之誓',BOLT:'断绝',RISE:'恶曜初现',STORM:'雷刃乱舞',HAND:'巨掌镇压',CALL:'追念之花',END:'最终祸津',BREAK:'结界破雷',AWAKE:'祸津御建鸣神命',A:'百年',B:'二百年',C:'三百年',D:'四百年',E:'五百年',F:'须臾百梦',STOP:'意志相承'}))loc.monsters[k+'.moves.'+id+'.title']=v
 let e='RAIDEN_MOD_ENCOUNTER_DREAM_DUEL'
 ;(loc.encounters??={})[e+'.title']='祸津御建鸣神命'
 loc.encounters[e+'.loss']='雷光落尽，水面重归平静。'
}
