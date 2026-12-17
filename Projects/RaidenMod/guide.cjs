const fs=require("fs")
const groups=[
["起始牌组","74 生命 · 3 能量 · 每回合抽 5 张","打击和防御各 4 张，神变·恶曜开眼和薙刀术各 1 张。无想的一刀由初始遗物提供，带有消耗与虚无，不占抽牌。"],
["愿力拔刀","留到满轮，还是提前斩杀？","优先拿百眼之愿和雷罚，靠格挡等敌人露出破绽。给首领挂上易伤，再以满轮一刀收尾。愿力快满时，先拔刀再打充能牌。"],
["雷眼连携","同一回合，多出几次手","用神变·恶曜开眼起手，接燕返与追电。雷眼只看攻击牌张数，三连击也只触发一次。遇到限制出牌次数的敌人，改用高费攻击攒愿力。"],
["一心净土","把好牌留给未来的自己","净土能跨回合寄存一张牌。先存雷罚，下回合取回，接无想的一刀。也能把防御留到敌人重击那一轮。"],
["将军御守","读懂敌人的意图，借力反击","看见多段攻击就叠反制和格挡。敌人蓄力时用整军备战，碰到单次重击用御前试合。反击不需要出牌，能把能量留给防守。"]]

const {cards:pool,relics,events,outcomes}=require('./data.json')
pool.push(...require("./expansion.json").map(x=>x.slice(1,4)))
const cards=[pool.slice(0,5)]
for(let k=0;k<4;k++)cards.push([...pool.slice(49+k*9,58+k*9),...pool.slice(37+k*3,40+k*3),...pool.slice(5+k*8,13+k*8)])
const combos=[
'先打出余愿不灭，在3到8愿力时拔刀，用格挡接下敌人的攻击，再用断月为下一刀攒愿力。',
'双霆触发雷眼后，雷铠能额外提供反制。最后用万雷归寂把本回合的追击次数转化为群体伤害。',
'用纸鹤寄愿寄存梦见双影。下回合先用镜中月抽牌，再打出减费后的梦见双影。',
'千手叠加反制，回风薙按层数增伤。常道恢弘让你在反击时为下一回合准备雷眼和能量。']
groups.slice(1).forEach((row,i)=>row[2]=combos[i])
const target='obj/'
const image=(k,i)=>'data:image/png;base64,'+fs.readFileSync('obj/Illustrations/'+k+i+'.png').toString('base64')
const imgs={}
for(const [key,items] of Object.entries({card:pool,relic:relics,event:events})){
 items.forEach(([name],i)=>{
  const src='obj/Illustrations/'+key+i+'.png'
  if(key==='card')imgs[name]=image(key,i)
  fs.mkdirSync('obj/PNG/'+key,{recursive:true})
  fs.copyFileSync(src,'obj/PNG/'+key+'/'+String(i+1).padStart(2,'0')+'-'+name.split(' ·')[0]+'.png')
 })
}
let html=`<!doctype html><html lang="zh"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>一心净土 · 巴尔泽布</title>
<style>
*{box-sizing:border-box}body{margin:auto;background:#131021;color:#f6f0ff;font:16px/1.8 "Microsoft YaHei",sans-serif;max-width:1160px;padding:3vw}header{display:grid;grid-template-columns:55% 45%;align-items:center;background:radial-gradient(ellipse at 77% 47%,#58377d,transparent 51%)}img{width:100%;max-height:660px;object-fit:contain}h1{font: bold clamp(38px,6vw,80px) serif;margin:16px 0}h2{margin:40px 0 8px;color:#ead5a8}b,small{color:#cfb1ff}small{letter-spacing:2px}p{margin:6px 0 14px;color:#dad3ec}button{font:inherit;padding:6px 14px;border-radius:24px;background:#262037;border:1px solid #514368;color:white;cursor:pointer;margin:3px}button.on{background:#dbc3ff;color:#180e32}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(235px,100%),1fr));gap:12px}article{background:#211b32;border:1px solid #3a3050;padding:16px;border-radius:10px}h3{margin:0 0 6px;font-size:18px}i{float:right;font-style:normal;color:#f2cc8e}nav{position:sticky;top:0;background:#131021ed;padding:10px 0}em{color:#8ef7cb;font-style:normal}footer{margin-top:36px;border-top:1px solid #574670;padding:18px 0;color:#ae9fc9}@media(max-width:690px){header{display:flex;flex-direction:column-reverse}img{height:45vh}button{font-size:14px;padding:4px 8px}body{padding:5vw}}
</style><header><div><small>杀戮尖塔 Ⅱ　 /　模组图鉴　 01</small><h1>巴尔泽布</h1><b>雷电影　 ·　 一心净土</b><p>「这一刀里，有多少人的愿望？」</p>
<h2>九格愿力，一次抉择</h2>每实际花费 1 点出牌能量，点亮命轮一格。跨回合保留，最多 9 格。达到 3 格时自动获得 0 费衍生牌无想的一刀，每回合限打一次。满手牌时会在出牌后尝试补发。<p>3 至 8 格时，清空愿力，对单体造成每格 3 点伤害。9 格时，对全体造成 36 点伤害，返还 1 点能量并抽 1 张牌。拔刀算打出攻击牌，可以触发雷眼。</p><small>74 生命　 /　 3 能量　 /　 10 张初始卡</small></div><img alt="雷电影持刀全身像" src="data:image/png;base64,${fs.readFileSync('Ei.png').toString('base64')}"></header>
<section><article><h3>雷眼 · 追击</h3>每打出一张攻击牌后消耗1层，对原目标追击4点。群攻或目标死亡时随机追击一名存活敌人。层数跨回合保留，追击不触发追击。</article><article><h3>净土 · 寄存</h3>将一张非复制手牌移出手牌区（无想的一刀除外），下回合抽牌后取回，当回合减1费，最低为0。只有一个位置，满手时等空位。减费后按实付积攒愿力。</article><article><h3>反制 · 格挡</h3>本轮每完全格挡一段敌方攻击，消耗1层，对攻击者造成6点伤害。剩余层数跨回合保留。反击不触发雷眼。</article></section>
<h2>三回合试刀</h2><p>只用初始牌，假设单个敌人无格挡，抽牌顺序如下。每轮花满3费。</p>
<section><article><b>第一轮　0 → 4</b><br>开眼 → 薙刀术 → 防御<br>10 格挡，8 + 4 伤害，剩1层雷眼。现在拔刀可再打16点。</article><article><b>第二轮　4 → 7</b><br>打击 → 防御 → 防御<br>10 格挡，6 + 4 伤害。若敌人还剩21点生命，现在就能结束战斗。</article><article><b>第三轮　7 → 9 → 0 → 1</b><br>防御 → 打击 → 拔刀 → 打击<br>5 格挡，6 + 36 + 6 伤害。拔刀后抽1张，打完仍有1点能量。</article></section>
<h2>卡牌图鉴 · 85 种　<small>点击插画放大</small></h2><nav>${['全部',...groups.map(x=>x[0]),'只看新增','查看升级'].map((n,i)=>'<button onclick="pick('+i+')">'+n+'</button>').join('')}</nav><main></main>
<h2>专属遗物 · 08</h2><section>${relics.map(([n,d],i)=>'<article><img class="relic" src="'+image('relic',i)+'" alt="'+n+'"><h3>'+n+'</h3>'+d+'</article>').join('')}</section>
<h2>专属事件 · 04</h2><p>队伍中有雷电影时可遇到。其他队友可独立选择35金币、回复8点生命或离开。已持有的遗物、无法支付或缺少目标的选项置灰。展开选项下的结局可阅读后续剧情。</p>${events.map(([n,d,...a],i)=>'<img class="scene" alt="'+n+'" src="'+image('event',i)+'"><h3>'+n+'</h3><p>'+d+'</p><section>'+a.map((t,j)=>'<article><b>'+t.split('｜')[0]+'</b><br>'+t.split('｜')[1]+'<details><summary>查看结局</summary>'+outcomes[i][j]+'</details></article>').join('')+'</section><br>').join('')}
<h2>精简牌组后的两条循环</h2><p>以下假设每次都能抽回另一张牌，且敌人没有限制出牌和抽牌。</p><p>本回合拔刀后，从1点能量和0愿力开始。穿鸟居支付1费并额外获得2愿力，抽到留灯。留灯消耗3愿力，回复1能量并抽回穿鸟居。</p><p>本回合先触发两次雷眼，留1点能量。两张电光一指交替打出，每张支付1费、返1费、抽1张。启动后不再需要雷眼层数。</p><footer>一心净土　 /　流派扩展版 0.5.0 · 四系扩展　 ·　 数值待实战验证。临时复制带有虚无与消耗。愿力在支付时增加，再结算牌面。所有战斗资源在战斗结束后清空。</footer>
<script>const pictures=${JSON.stringify(imgs)};const groups=${JSON.stringify(groups)},cards=${JSON.stringify(cards)}
let filter=0,up=false,fresh=false
function pick(k){if(k===7)up=!up;else if(k===6){fresh=!fresh;if(filter===1)filter=0}else{filter=k;if(k===1)fresh=false}
document.querySelectorAll('button').forEach((b,i)=>b.classList.toggle('on',i===filter||i===6&&fresh||i===7&&up))
document.querySelector('main').innerHTML=groups.map(([n,s,d],i)=>(fresh&&!i)||filter&&filter!==i+1?'':'<h2>'+n+'</h2><b>'+s+'</b><p>'+d+'</p><section>'+cards[i].slice(0,fresh?9:cards[i].length).map(([name,c,e],j)=>'<article><img class="picture" alt="'+name+'" src="'+pictures[name]+'"><i>'+c[0]+' 费</i><small>'+({攻:'攻击',技:'技能',能:'能力'})[c[1]]+' · '+(i&&j<9?'新增 · ':'')+({普:'普通',罕:'罕见',稀:'稀有',基:'基础',衍:'衍生'})[c[2]]+'</small><h3>'+name+(up&&c[2]!=='衍'?' +':'')+'</h3>'+e.replace(/(\\d+)\\/(\\d+)/g,(_,a,b)=>up?'<em>'+b+'</em>':a)+'</article>').join('')+'</section>').join('')}
pick(0)</script></html>`

html=html .replace('</style>',`
 details{margin-top:10px;color:#e5cdff}summary{cursor:pointer;color:#ffe1a5}.scene{margin-top:22px;max-height:440px;display:block;cursor:zoom-in;object-fit:contain;background:#191328;border-radius:16px}article .picture{display:block;object-fit:cover;width:calc(100% + 32px);height:auto;aspect-ratio:4/3;border-radius:10px 10px 0 0;margin:-16px -16px 13px;cursor:zoom-in}
 article .relic{display:block;width:136px;height:136px;object-fit:contain;margin:auto;cursor:zoom-in}
 dialog{width:fit-content;max-width:90vw;padding:12px;border:1px solid #9673cf;border-radius:14px;background:#151025;color:white;text-align:center}
 dialog::backdrop{background:#080411da}dialog img{display:block;height:auto;width:min(72vw,580px);max-height:73vh;object-fit:contain}
 </style>`)
 .replace('卡牌图鉴 · 37 种','卡牌图鉴 · 37 种　<small>点击插画放大</small>')
 .replace('</html>',`<dialog id="zoom"><img><b></b>　<button>关闭</button></dialog>
 <script>const z=document.getElementById("zoom");z.onclick=()=>z.close();document.addEventListener("click",e=>{if(!e.target.matches(".picture,.relic,.scene"))return;z.querySelector("img").src=e.target.src;z.querySelector("b").textContent=e.target.alt;z.showModal()})</script></html>`)
fs.writeFileSync(target+'Raiden-0.5.0.html',html)


