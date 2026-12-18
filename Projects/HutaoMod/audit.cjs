const fs=require('fs'),assert=require('node:assert/strict'),crypto=require('crypto')
const {cards}=require('./content.json'),{ids}=require('./catalog.cjs')
const p=fs.readFileSync('HutaoMod.pck'),dir=p.readUInt32LE(32),num=p.readUInt32LE(dir),files=new Map()
for(let j=0,q=dir+4;j<num;j++){
 const len=p.readUInt32LE(q),name=p.subarray(q+4,q+4+len).toString().replace(/\0+$/,'')
 q+=4+len
 let start=p.readUInt32LE(q)+112, data=p.subarray(start,start+p.readUInt32LE(q+8))
 assert.equal(crypto.createHash('md5').update(data).digest('hex'),p.subarray(q+16,q+32).toString('hex'),name)
 assert.ok(!files.has(name));files.set(name,data);q+=36
}
const art=new Set(),loc=JSON.parse(files.get('HutaoMod/localization/zhs/cards.json'))
for(let [i,c] of cards.entries()){
 let key='HUTAO_MOD_CARD_'+ids[i].replace(/([a-z])([A-Z])/g,'$1_$2').toUpperCase()
 assert.equal(c.name,loc[key+'.title'])
 let tex=files.get('HutaoMod/'+ids[i]+'.ctex')
 assert.equal(tex.readUInt32LE(8)*19,tex.readUInt32LE(12)*25)
 art.add(crypto.createHash('sha256').update(tex).digest('hex'))
}
assert.equal(art.size,87)
for(let [r,n] of Object.entries({普通:36,罕见:27,稀有:17,初始:5,衍生:1,远古:1}))assert.equal(cards.filter(c=>c.r==r).length,n)
console.log(num+' PCK files OK | 87 unique 25:19 cards | 80 reward cards | localization OK')

const veil=files.get('HutaoMod/ButterflyVeil.ctex')
assert.equal(veil.readUInt32LE(8)*19,veil.readUInt32LE(12)*25)
assert(!art.has(crypto.createHash('sha256').update(veil).digest('hex')))
assert.equal(loc['HUTAO_MOD_CARD_BUTTERFLY_VEIL.title'],'蝶隐')
for(const n of ['VeilProgress','VeilStock','VeilGuard'])assert(files.has('HutaoMod/'+n+'.ctex'))
console.log('88th card token and 3 status icons OK')
