const fs=require('fs'),{cards}=require('./content.json'),{out,N,decks}=require('./balance.json'),old=require('./baseline.json').out
const file='../../outputs/',names=out.slice(0,3).map(x=>x.route)
const modeNames={normal:'常规单体',double:'双层单体',boss:'双层长战',ramp:'双层长战加压'}
const tables=(titles,rows)=>'<div class="table"><table><thead><tr>'+titles.map(x=>'<th>'+x+'</th>').join('')+'</tr></thead><tbody>'+rows.map(row=>'<tr>'+row.map(v=>'<td>'+v+'</td>').join('')+'</tr>').join('')+'</tbody></table></div>'
const pct=v=>(v*100).toFixed(1)+'%'
let html=`<!doctype html><html lang=zh-CN><meta charset=utf-8><meta name="viewport" content="width=device-width,initial-scale=1"><title>胡桃 0.7.0 · 构筑测试</title><style>
body{margin:0;background:#211923;color:#f2e6d6;font:16px/1.7 system-ui,"Microsoft YaHei"}main{max-width:970px;margin:auto;padding:34px 6% 100px}header{border-top:5px solid #f18269;padding:20px 0}h1{font:600 clamp(27px,5vw,46px) serif;margin:12px 0}h2{margin-top:38px;font-size:22px;color:#ffbc85}small,p{color:#dccacc}small{letter-spacing:1px}.table{overflow:auto}table{width:100%;border-collapse:collapse;white-space:nowrap;font-variant-numeric:tabular-nums}td,th{text-align:right;padding:10px 12px;border-bottom:1px solid #553947}td:first-child,th:first-child{text-align:left}th{background:#432634;color:#ffc08e}strong{color:#ffb49c}article{padding:18px 23px;background:#342430;border-radius:12px;margin-top:14px}select{font:inherit;background:#412c3a;color:#ffddbd;padding:5px;border:1px solid #9c6369;border-radius:6px;margin:3px 9px 10px 0} summary{cursor:pointer;color:#ffcea9}details{padding:9px 0}td b{display:inline-block;background:#eb8976;height:6px;margin-right:8px;border-radius:6px}</style><main>
<header><small>往生堂　／　胡桃 0.7.0　　•　　游戏 0.115.0</small><h1>双层「渴求强者」下的三条路线</h1>
<strong>优先幽灵夜游。重击要给自己留出压血空间，血梅更适合敌方成长慢的战斗。</strong>
<p>以下是指定卡组与出牌规则下的单体模拟。每组 1,000 个固定洗牌种子。达标率只表示在 20 回合内击破测试目标的比例，不能推算真实通关率。</p></header>
<h2>01　切换战斗条件</h2>
<select id="mode"><option value="boss">双层长战 · 648 血</option><option value="ramp">双层长战加压</option><option value="double">双层单体</option><option value="normal">常规单体</option></select>
<select id="act"><option value="3">第三幕</option><option value="2">第二幕</option><option value="1">第一幕</option></select>
<select id="hp"><option value="80">80 血进场</option><option value="40">40 血进场</option></select>
<select id="energy"><option value="3">每回合 3 能量</option><option value="4">每回合 4 能量</option></select>
<div id="result"></div><p id="note"></p><small>平均剩余生命计入死亡样本，平均回合计至击破、死亡或超时。旧版列为相同策略下的 0.6.0 对照。</small>
<h2>02　三幕成长曲线</h2><p>统一为每回合 3 能量，单个高血量目标，六回合承受 10、0、10、14、10、0 点攻击。表内为六回合平均总伤害，括号内为平均剩余生命。</p>`
html+=tables(['路线与进场血量','第一幕','第二幕','第三幕'],[80,40].flatMap(h=>names.map(route=>[route+' · '+h,...out.filter(x=>x.mode==='fixed'&&x.route===route&&x.start===h).map(x=>x.dmg.toFixed(1)+'（'+x.hp.toFixed(1)+'）')])))
html+='<h2>03　构筑与调整</h2><p>每幕加入四张牌，删除一张打击，升级两张牌。只使用初始遗物。点开查看第三幕卡组，＋表示升级。</p>'
names.forEach((route,i)=>{html+='<details><summary>'+route+'</summary>'+decks[i][2].map(x=>cards[x.id-1].name+(x.u?'＋':'')).join('、')+'</details>'})
html+=`<article>赤团开时降到 1 费，每回合首次消耗蝶舞获得 5／7 格挡。胡家枪法·绝消耗蝶舞后额外获得 8／11 格挡。灼灼其华每次灼烧额外伤害提高至 4／6。安神秘法按实际回复扣除每战 6 点额度。</article>
<h2>04　游戏内模型检查</h2>
<p>使用本机五条悟 1.0.0 与 RitsuLib 0.6.23。在隔离测试局连续调用两次营火选项，读取层数 2，再对指定原始生命的假人调用强化结算。下表固定强化前生命，未叠加真实多人敌人的额外基础生命。</p>`
html+=tables(['原生命','双层生命','力量','单人覆甲','双人覆甲','四人覆甲'],[[55,99,2,2,6,14],[165,297,2,2,6,14],[360,648,2,6,18,42]])
html+=`<p>第二层没有额外行动。测试中初始力量为 2，此后给假人额外施加 2 力量，读数为 4。长战加压另设每四回合增加 4 点攻击作为压力上界示例，不代表每个首领都按此成长。</p>
<p>多人测试覆盖三幕四人座位轮换、翻转还原、地图生成、首领与远古存取、五个事件的独立选择、两名胡桃的花期与净化、付血、治疗额度和小幽灵归属。采用本地多玩家对象及单机网络服务，未测试跨设备投票、延迟、断线重连、新宿或完整跑图。</p>
<h2>05　如何理解这些数字</h2>
<p>常规目标 55／100／165 血，双层目标 99／180／297 血。敌人四回合循环为攻击、休息、攻击、攻击加 4，常规攻击为 8／12／16，双层加 2。双层单体初始覆甲 2，长战初始覆甲 6，首次攻击前无格挡，之后按每回合减少 1 处理。加压档从第五回合起逐段增加攻击。</p>
<p>每回合抽五张，按固定优先级出牌，优先处理致命攻击、能力与防守。对局不含药水、商店、随机遗物、额外奖励、营火机会成本、敌方多段、召唤、净化及阶段转换。策略不会规划后续牌序，尤其容易低估需要留费的重击。每幕独立重置生命，卡牌可用性由预设样本决定。</p>
<p>零费排查覆盖 87 种卡的费用与消耗关键词。13 种含升级后零费的牌中，12 种带消耗，蝶引来生可重复但每次付 3 生命且不抽牌。单卡检查覆盖付血下限、零费幽灵、攻击减费消耗与跨回合清除、重复安神治疗。外部免消耗、复制与减费组合仍需另测。</p>
<script>const rows=${JSON.stringify(out)},base=${JSON.stringify(old)},table=${tables.toString()},percent=${pct.toString()};
const [m,a,h,e]=document.querySelectorAll('select')
function update(){a.disabled=['boss','ramp'].includes(m.value);if(a.disabled)a.value='3';e.disabled=m.value==='normal';if(e.disabled)e.value='3'
let found=rows.filter(x=>x.mode===m.value&&x.start==h.value&&x.act==a.value&&x.energy==e.value)
document.querySelector('#result').innerHTML=table(['流派','旧版达标','新版达标','平均剩余生命','平均回合'],found.map(x=>[x.route,percent(base[rows.indexOf(x)].win),'<b style="width:'+x.win*65+'px"></b>'+percent(x.win),x.hp.toFixed(1),x.turn.toFixed(1)]))
document.querySelector('#note').textContent='目标生命 '+(a.disabled?648:(m.value==='normal'?[55,100,165]:[99,180,297])[a.value-1])+'。'+(m.value==='ramp'?'每四回合攻击增加 4 点。':'固定攻击节奏。')}
document.querySelectorAll('select').forEach(s=>s.onchange=update);update()</script></main></html>`
fs.writeFileSync(file+'HutaoMod-0.7.0-Balance.html',html)
const atlas=fs.readFileSync(file+'HuTao-Atlas.html','utf8')
let i=atlas.indexOf('const data=')+11,j=atlas.indexOf(', [group',i)
if(JSON.parse(atlas.slice(i,j)).length!==87)throw Error('atlas')
fs.writeFileSync(file+'HutaoMod-0.7.0-Atlas.html',(atlas.slice(0,i)+JSON.stringify(cards)+atlas.slice(j)).replaceAll('0.5.0','0.7.0'))
