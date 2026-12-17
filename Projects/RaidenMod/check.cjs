const fs=require('fs'),assert=require('assert'),crypto=require('crypto')
const b=fs.readFileSync('RaidenMod.pck'),u=i=>b.readUInt32LE(i)
let p=u(32),n=u(p),files={}
p+=4
for(let i=0;i<n;i++){
 let l=u(p),name=b.toString('utf8',p+4,p+4+l).replace(/\0/g,'').slice(10)
 p+=l+4
 let start=112+u(p),buf=b.subarray(start,start+u(p+8))
 assert(crypto.createHash('md5').update(buf).digest().equals(b.subarray(p+16,p+32)),name)
 files[name]=buf;p+=36
}
let powers=JSON.parse(files['localization/zhs/powers.json'])
let src=fs.readFileSync('Combat.cs','utf8'),catalog=fs.readFileSync('Catalog.cs','utf8')
for(let [,id] of catalog.matchAll(/class (Storm\d+)\(/g)){
 assert(files[id+'.ctex']&&powers['RAIDEN_MOD_POWER_'+id.toUpperCase()+'.title'],id)
}
for(let [,id,k] of catalog.matchAll(/class (\w+)\(\):EiCard\((\d+),\d,CardType.Power/g))assert(files['Storm'+k+'.ctex'],id)
console.log(n,'entries verified',Object.keys(powers).length/3,'statuses')
let s={charge:0,used:true,triggers:2},energy=1,draws=0,damage=0,up=false
const N=(a,b)=>up?b:a,Charge=v=>s.charge=Math.min(9,s.charge+v),Draw=v=>draws+=v,Hit=v=>damage+=v,Owner={},PlayerCmd={GainEnergy:v=>energy+=v}
let cases=src.split('\n').filter(x=>/case (42|51|53|62):/.test(x)).join('\n').replaceAll('await ','')
let play=eval('(i)=>{switch(i){'+cases+'}}')
for(let pair of [[51,53],[62,62]]){
 draws=damage=0
 for(let i=0;i<1000;i++){
  for(let id of pair){
   let cost=+catalog.match(new RegExp('EiCard\\('+id+',(\\d)'))[1]
   assert(energy>=cost);energy-=cost;Charge(cost);if(id===53)assert(s.charge>=3)
   let prev=draws;play(id);assert.equal(draws,prev+1)
  }
  assert.equal(energy,1);assert.equal(draws,2*(i+1))
 }
 console.log(pair,draws,damage,energy)
}
for(up of [false,true])for(let t of [0,5,6,100]){damage=0;s.triggers=t;play(42);assert.equal(damage,up?14+5*t:10+4*t)}
console.log('damage passed')

