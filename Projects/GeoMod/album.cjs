// A standalone catalogue, using only the actual compiled card portraits.
const fs=require('fs'),z=require('zlib'),assert=require('assert');
const path=require('path');
const loc=require('./Localization/cards.json');
const out=path.resolve(__dirname,'../../Output');
const atlas=require('./portraits.cjs');
const names={Special:'基础与衍生',Pillar:'岩脊共鸣',Jade:'玉璋护盾',Star:'天星爆发',Spear:'武神枪术',Pact:'契约经济',Link:'流派联动'};
function be(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(tag,data){
 let body=Buffer.concat([Buffer.from(tag),data]);return Buffer.concat([be(data.length),body,be(z.crc32(body))]);
}
function png(ctex){
 let w=ctex.readUInt32LE(8),h=ctex.readUInt32LE(12);
 let pix=Buffer.alloc(h*(w*4+1));
 for(let i=0;i<h;i++)ctex.copy(pix,1+i*(w*4+1),52+i*w*4,52+(i+1)*w*4);
 const header=Buffer.concat([be(w),be(h),Buffer.from([8,6,0,0,0])]);
 return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),chunk('IDAT',z.deflateSync(pix)),chunk('IEND',Buffer.alloc(0))]);
}
const cards=Array.from(fs.readFileSync('Catalog.g.cs','utf8').matchAll(/class (\w+)\(\):GeoCard\((\d+),(\d+),CardType\.(\w+),CardRarity\.(\w+),TargetType\.\w+,"(\w+)","([^"]+)"/g),([,id,cost,up,type,rarity,family,ops])=>{
 if(ops.includes('xpulse'))cost=up='X';
 const key='GEO_MOD_CARD_'+id.replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase();
 const title=loc[key+'.title'],text=loc[key+'.description'];
 const kind={Skill:'技能',Power:'能力',Attack:'攻击'}[type],rank={Ancient:'远古',Common:'普通',Uncommon:'罕见',Rare:'稀有',Basic:'基础',Token:'衍生'}[rarity];
 const extras=['exhaust','retain','ethereal'].filter(k=>ops.includes(k)).map(k=>({exhaust:'消耗',retain:'保留',ethereal:'虚无'})[k]).join(' · ');
 const description=upgraded=>text.replace(/\{IfUpgraded:show:([^|]+)\|([^}]+)\}/g,(_,a,b)=>upgraded?a:b).replaceAll('[gold]','<b>').replaceAll('[/gold]','</b>');
 assert(title&&text);
 const bytes=png(atlas.texture(id));
 return {family,html:'<article data-family="'+family+'" data-type="'+type+'" data-search="'+title+' '+text+'"><div class="pic"><img loading="lazy" alt="'+title+'" src="data:image/png;base64,'+bytes.toString('base64')+'"><em>'+cost+'</em><em class="up">'+up+'</em></div><main><small>'+names[family]+' / '+kind+' · <span class="'+rarity+'">'+rank+'</span></small><h2>'+title+'<i class="up">+</i></h2><p>'+description(false)+'</p><p class="up">'+description(true)+'</p><footer>'+extras+'</footer></main></article>'};
});
assert.equal(cards.length,93);
const body=Object.keys(names).flatMap(f=>cards.filter(c=>c.family===f).map(c=>c.html)).join('');
const html=`<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>钟离 · 卡牌图鉴</title>
<style>*{box-sizing:border-box}body{background:#131619;color:#f6e9cf;margin:0 auto;max-width:1580px;padding:32px 4%;font:16px/1.5 "Microsoft YaHei",sans-serif}h1,h2{font-family:"STZhongsong",serif}h1{font-size:36px;margin:0}header,nav{display:flex;align-items:center;gap:10px;flex-wrap:wrap}nav{position:sticky;top:0;background:#131619f7;padding:15px 0;z-index:1;margin-bottom:14px;border-bottom:1px solid #66553a}button,input,select{font:inherit;border:1px solid #736243;border-radius:6px;background:#24282c;color:#f5d99a;padding:6px 10px}button{cursor:pointer}button[aria-pressed=true]{background:#f5cb77;color:#29201b}input{width:156px}section{display:grid;grid-template-columns:repeat(auto-fill,minmax(min(252px,100%),1fr));gap:21px}article{border:1px solid #655438;border-radius:10px;overflow:hidden;background:#22252a}main{padding:14px 18px}img{display:block;width:100%;aspect-ratio:1.34;object-fit:cover}small,footer{color:#b6aea2;font-size:13px}h2{margin:6px 0;font-size:22px}p{margin:3px 0 8px}em{position:absolute;top:10px;left:10px;background:#131619ee;border:1px solid #edc477;color:#ffdc91;font:700 21px/36px Georgia;width:38px;text-align:center;border-radius:50%}.pic{position:relative}b,.Rare,i{color:#ffce6d}.Uncommon{color:#87cdef}.up,.upgraded p:not(.up),.upgraded em:not(.up){display:none}.upgraded .up{display:inline}#num{margin-left:auto;color:#ecc88a}footer{font-size:14px;color:#f1bf74}@media(max-width:680px){nav{position:static}}</style>
<header><h1>钟离 · 卡牌图鉴</h1><span id="num">93 张</span></header>
<nav><select id="family"><option value="">全部流派</option>${Object.entries(names).map(([k,v])=>'<option value="'+k+'">'+v+'</option>').join('')}</select><select id="kind"><option value="">全部类型</option><option value="Attack">攻击</option><option value="Skill">技能</option><option value="Power">能力</option></select><input id="searchBox" placeholder="搜索牌名或效果"><button id="upgrade" aria-pressed="false">查看升级效果</button></nav>
<section>${body}</section><script>
function filter(){let n=0;document.querySelectorAll('article').forEach(el=>{let d=el.dataset;el.hidden=!!((family.value&&d.family!==family.value)||(kind.value&&d.type!==kind.value)||!d.search.includes(searchBox.value.trim()));if(!el.hidden)n++});num.textContent=n+' 张'}
family.onchange=kind.onchange=searchBox.oninput=filter;
upgrade.onclick=()=>{let v=document.body.classList.toggle('upgraded');upgrade.setAttribute('aria-pressed',v);upgrade.textContent=v?'恢复基础效果':'查看升级效果'};
</script></html>`;
fs.writeFileSync(path.join(out,'钟离卡牌图鉴.html'),html);console.log('Catalogue: '+cards.length);

