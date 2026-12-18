// Audit isolated one-card results against the authored upgrade values.
const fs=require('fs'),assert=require('assert');
const log=fs.readFileSync(process.argv[2]||'Output/test.log','utf8').split(/\r?\n/);
const combo=(process.argv[3]?fs.readFileSync(process.argv[3],'utf8').split(/\r?\n/):log).filter(l=>l.startsWith('[Combo]'));
const tsv=fs.readFileSync('Projects/GeoMod/cards.tsv','utf8').trim().split(/\r?\n/);
const map={};let family,i;
for(const row of tsv){
 if(row.startsWith('#')){family=row.split(' ')[1];i=0;continue}
 if(family!=='Special')map[family+String(++i).padStart(2,'0')]=row.split(' ');
}
const values=['费用','单目标伤害','格挡','玉璋','岩能','手牌增加','能量增加','金币','枪势','履约'];
const results=[['流派','卡牌','升级',...values]];
let errors=0;
for(const line of log.filter(l=>l.startsWith('[Sweep]'))){
 const [,id,u,...actual]=line.split(' ');
 const [title,cost,type,...effects]=map[id];
 const val=n=>+n.split('/')[+u]||+n.split('/')[0];
 const ops={};
 for(const op of effects){const m=op.match(/^([a-z]+)([\d/]+)$/);if(m)ops[m[1]]=val(m[2])}
 let dmg=0,jade=15,cap=3,pillars=1,charge=0,gold=150;
 const attack=n=>dmg+=Math.floor(Math.floor(n)*1.2)*(ops.times||1);
 for(const [key,n] of Object.entries(ops)){
  switch(key){
   case 'hit':case 'aoe':case 'fallen':attack(n);break;
   case 'pillar':{const extra=Math.max(0,pillars+n-cap);charge+=extra;dmg+=5*extra;pillars+=n-extra;}break;
   case 'cap':cap+=n;break;
   case 'xpulse':case 'pulse':dmg+=5*pillars*n;charge+=pillars*n;break;
   case 'per':case 'collapse':attack(n*pillars);break;
   case 'impact':dmg+=n;break;
   case 'charge':charge+=n;break;
   case 'gather':charge+=pillars;break;
   case 'jade':jade+=n;break;
   case 'shatter':dmg+=Math.floor(jade*n/100);jade=0;break;
   case 'bash':case 'wave':attack(jade*n/100);break;
   case 'double':jade*=2;break;
   case 'gold':gold+=n;break;
   case 'convert':jade+=Math.floor(gold*6/100);break;
  }
 }
 const expected=[cost==='X'?0:val(cost),dmg,ops.block||0,jade,Math.min(20,charge),(ops.draw||0)+(charge>=20?1:0),(ops.energy||0)+(ops.battery?Math.min(pillars,ops.battery):0),gold,(ops.stance||0)+(ops.chain||0),0];
 expected.forEach((n,j)=>{if(n!==+actual[j]){errors++;console.log(title,u,values[j],actual[j],'expected',n)}});
 results.push([id.replace(/\d+$/,''),title,u,...actual]);
}
console.log(results.length-1,'runs',errors,'mismatches',combo.filter(l=>l.includes('PASS')).length,'combo passes');
if(results.length===175){
 fs.writeFileSync('Tests/sweep.csv','\ufeff'+results.map(r=>r.join(',')).join('\r\n'));
 fs.writeFileSync('Tests/combo.txt',combo.join('\n'));
 assert.equal(new Set(results.map(r=>r.slice(0,3).join('/'))).size,175);
 assert.equal(errors,0);assert(combo.includes('[Combo] finished'));assert(!combo.some(l=>/FAIL|ERROR/.test(l)));
}else process.exitCode=1;


