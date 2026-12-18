const fs=require('fs'),assert=require('assert/strict'),cards=require('./content.json').cards
const lists=[
 ['彼岸重击',[7,10,11,12,8,18,19,17,23,25,26,10],[10,11,7,19,25,26]],
 ['血梅留香',[27,28,29,30,27,36,37,39,43,44,46,30],[28,30,36,37,43,44]],
 ['幽灵夜游',[47,48,49,54,51,56,57,59,63,65,66,48],[48,49,56,57,63,65]]]
const tuned=process.argv[2]!=="baseline"
const decks=lists.map(([name,extra,ups],r)=>[1,2,3].map(a=>{
 let used=new Set()
 const ids=[...Array(4-a).fill(1),2,2,2,3,4,5,...extra.slice(0,4*a)]
 return ids.map(id=>{const u=ups.slice(0,a*2).includes(id)&&!used.has(id);used.add(id);return {id,u}})
}))
function run(r,act,seed,start,mode,energy=3){
 let random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)
 function shuffle(a){for(let i=a.length-1;i>0;i--){let k=Math.floor(random()*(i+1));[a[k],a[i]]=[a[i],a[k]]}return a}
 let draw=shuffle([...decks[r][act-1]]),discard=[],hand=[],hp=start,shield=0,used=false,flower=0,str=0,dmg=0,heal=0,turn=0,peak=0,opening=0
 let base=mode==="boss"||mode==="ramp"?360:[55,100,165][act-1],double=['double','boss','ramp'].includes(mode),target=mode==='fixed'?1e6:double?Math.ceil(base*1.8):base
 const powers=Array(88).fill(0),steps=mode==='fixed'?6:20
 const half=()=>hp<=40,hat=()=>{if(!used&&half()&&hp>0){used=true;shield+=8}}
 function pull(n){while(n--&&hand.length<10){if(!draw.length){draw=shuffle(discard);discard=[]}if(draw.length)hand.push(draw.pop())}}
 while(turn<steps&&hp>0&&dmg<target){
  turn++;shield=0;hat()
  let red=false;let prev=dmg,budget=energy,dance=half()?powers[23]:0,paid=false,attacks=0,ex=0,exg=0,temp=0,courage=false,petals=false
  let attack=mode==='fixed'?10:[8,12,16][act-1]+(double?2:0)
  if(mode==="ramp")attack+=4*Math.floor((turn-1)/4);let incoming=turn%4===2?0:turn%4===0?attack+4:attack
  let plate=double&&turn>1?Math.max(0,2*Math.max(1,Math.floor(base/100))-(turn-2)):0
  function damage(n){const saved=Math.min(n,plate);plate-=saved;dmg+=n-saved}
  function burn(tick){if(!flower)return;damage((half()?6:4)+powers[43]);if(tick&&!--flower){damage(powers[39]);if(!petals&&powers[46]){shield+=powers[46];flower=3}petals=true}}
  function ghost(u){(hand.length>=10?discard:hand).push({id:6,u})}
  function exhaust(id,eth=false){if(!ex++)str+=powers[63];if(id===6){if(exg++<2)damage(powers[57]);if(eth)damage(powers[65])}}
  pull(5);if(powers[56])ghost(powers[56]===2)
  let loops=0
  while(hand.length&&dmg<target){
   assert(++loops<=30)
   const danger=incoming-shield,need=danger>0
   function score({id,u}){
    const c=cards[id-1];if((id===23?(tuned?1:2):c.cost)>budget)return -1
    if(id===3)return !dance&&hp>3&&(hp<=43||!flower)&&hand.some(x=>cards[x.id-1].type==='攻击'&&cards[x.id-1].cost<=budget)?110:-1
    if((id===8||id===12)&&hp<=2)return -1
    if(id===6)return need&&!dance?-1:78
    if(id===5)return flower&&hp<=74?68:!flower?-1:4
    if(id===44)return flower?84:-1
    if(id===37&&flower===1)return 91
    if(c.type==='能力')return turn<=(mode==='fixed'?4:8)?(hp<=danger?52:85):5
    if([2,11,12,28,29,48,54].includes(id))return need?(id===2?58:id===12&&hp<9?30:90):id===28&&!flower?60:id===48?54:-1
    if(id===30&&flower&&need)return 94
    if(id===25&&dance)return 89
    if([4,27].includes(id)&&!flower)return 79
    if(id===51&&ex)return 72
    if(id===1)return 15
    return 62+(u?4:0)
   }
   let best=-1,idx=-1;hand.forEach((o,i)=>{let s=score(o);if(s>best){best=s;idx=i}})
   if(idx<0)break
   let obj=hand.splice(idx,1)[0],{id,u}=obj,c=cards[id-1],n=(a,b)=>u?b:a
   budget-=(id===23?(tuned?1:2):c.cost);assert(budget>=0)
   if([3,8,12].includes(id)){hp-=id===3?3:2;hat();if(!paid)shield+=powers[18];paid=true}
   let isAttack=c.type==='攻击',buff=isAttack&&dance>0,first=true
   if(isAttack){attacks++;if(buff){dance--;if(tuned&&!red&&powers[23]){shield+=powers[23]===1?5:7;red=true}}if(half()&&!courage){courage=true;temp=powers[19]}}
   function hit(x){damage(x+str+temp+(buff&&half()&&first?4:0));first=false}
   if(c.type==='能力'){
    powers[id]=({18:n(5,8),19:n(2,3),23:n(1,2),26:n(1,2),36:n(4,6),39:n(12,17),43:tuned?n(4,6):n(3,5),46:n(5,8),56:n(1,2),57:n(3,5),63:n(1,2),65:n(4,6)})[id];assert(powers[id]);continue
   }
   switch(id){
    case 1:hit(6);break;case 2:shield+=5;break;case 3:dance=Math.min(3,dance+2);break
    case 4:hit(7);flower=3;break
    case 5:hit(10);if(flower){let h=Math.min(80-hp,6-heal,half()?6:3);heal+=h;hp+=h}break
    case 6:hit(n(4,6));break
    case 7:hit(n(8,11)+(half()?4:0));break
    case 8:hit(13);break
    case 10:hit(n(4,5));hit(n(4,5));if(half())shield+=n(3,5);break
    case 11:shield+=n(7,10);if(half())pull(1);break
    case 12:shield+=12;break
    case 17:hit(17+(paid?6:0));break
    case 25:if(tuned&&buff)shield+=n(8,11);for(let j=0;j<(buff?4:3);j++)hit(n(9,11));break
    case 27:hit(5);if(flower)hit(6);else flower=3;break
    case 28:shield+=n(5,8);flower=3;break
    case 29:shield+=6+(flower?4:0);break
    case 30:hit(n(6,9));if(flower)shield+=5;break
    case 37:hit(n(5,8));burn(true);break
    case 44:for(let j=0;j<n(2,3);j++)burn(false);break
    case 47:hit(6);ghost(false);break
    case 48:shield+=n(5,8);ghost(false);break
    case 49:ghost(true);ghost(u);break
    case 51:hit(7);if(ex)hit(5);break
    case 54:shield+=7+(hand.some(x=>x.id===6)?4:0);break
    case 59:hit(10);ghost(false);ghost(false);break
    case 66:hit(14);for(let j=0;j<Math.min(4,ex);j++)hit(4);break
    default:throw Error(id)
   }
   if(buff)flower=3
   if([5,6,44].includes(id))exhaust(id);else discard.push(obj)
  }
  if(dmg<target){
   if(half()&&attacks>=2)str+=powers[26]
   if(flower){shield+=powers[36];burn(true)}
   for(const o of hand)if(o.id===6){shield+=o.u?6:4;exhaust(6,true)}else if(o.id!==3)discard.push(o)
   hand=hand.filter(o=>o.id===3)
   if(dmg<target){hp=Math.max(0,hp-Math.max(0,incoming-shield));hat()}
  }
  peak=Math.max(peak,dmg-prev);if(turn===1)opening=dmg;assert(heal<=6)
 }
 return {win:+(dmg>=target),hp,dmg,turn,peak,opening}
}
const out=[],N=1000
for(let mode of ['fixed','normal','double','boss','ramp'])for(let energy of ['double','boss','ramp'].includes(mode)?[3,4]:[3])for(let start of [80,40])for(let act=mode==="boss"||mode==="ramp"?3:1;act<=3;act++)for(let r=0;r<3;r++){
 const rows=Array.from({length:N},(_,i)=>run(r,act,170123+i*7919,start,mode,energy))
 const avg=k=>+(rows.reduce((n,x)=>n+x[k],0)/N).toFixed(3)
 out.push({mode,energy,start,act,route:lists[r][0],win:avg('win'),hp:avg('hp'),turn:avg('turn'),dmg:avg('dmg'),peak:avg('peak'),open:avg('opening')})
}
fs.writeFileSync(tuned?'balance.json':'baseline.json',JSON.stringify({N,decks,out},null,2))
for(let o of out.filter(x=>x.mode==='fixed'&&x.start===80||x.act===3&&x.mode!=='normal'&&(x.route==='彼岸重击'||x.start===80)))console.log(o.mode,o.energy,o.start,o.act,o.route,o.win,o.hp,o.turn,o.dmg)
