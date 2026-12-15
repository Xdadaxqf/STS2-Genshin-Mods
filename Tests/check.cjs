const fs=require('fs'),assert=require('assert'),crypto=require('crypto');
process.chdir(__dirname+'/../Projects/GeoMod');
const code=fs.readFileSync('Catalog.g.cs','utf8'),engine=fs.readFileSync('Actions.cs','utf8');
const rows=code.split('\n').filter(s=>s.includes(':GeoCard('));
assert.equal(rows.length,91);
let sums=[0,0,0];
for(let [family,counts] of Object.entries({Pillar:[4,7,5],Jade:[4,7,5],Star:[3,6,5],Spear:[4,7,4],Pact:[2,5,4],Link:[3,6,4]})){
 ['Common','Uncommon','Rare'].forEach((r,i)=>{
 let n=rows.filter(x=>x.includes('"'+family+'"')&&x.includes('CardRarity.'+r+',')).length;
 assert.equal(n,counts[i],family+r);sums[i]+=n});
}
assert.deepEqual(sums,[20,38,27]);
for(let l of rows.concat(code.split('\n').filter(s=>s.includes(':Vial(')))){
 for(let [,k] of l.split('"').at(-2).matchAll(/([a-z]+)\d+/g))assert(engine.includes('case "'+k+'"'),k)
}
const p=fs.readFileSync('GeoMod.pck');
let off=p.readUInt32LE(32),num=p.readUInt32LE(off);off+=4;
assert.equal(num,126);
for(let i=0;i<num;i++){
 let len=p.readUInt32LE(off);off+=4;
 let key=p.toString('utf8',off,off+len).replaceAll('\0','');off+=len;
 let start=112+p.readUInt32LE(off),end=start+p.readUInt32LE(off+8);
 assert(crypto.createHash('md5').update(p.subarray(start,end)).digest().equals(p.subarray(off+16,off+32)),key);
 off+=36;
}
assert.equal(off,p.length);
console.log('PASS: 85 reward cards, 6 special, effect handlers, 126 PCK entries');
