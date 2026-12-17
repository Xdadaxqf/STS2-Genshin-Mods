const fs=require('fs'),crypto=require('crypto');module.exports=(loc,assets)=>{
 let entries=[],offset=0;
 function add(path,data){
 let name=Buffer.from('RaidenMod/'+path),size=(name.length+4)&~3,row=Buffer.alloc(size+40);row.writeUInt32LE(size);name.copy(row,4);row.writeUInt32LE(offset,size+4);row.writeUInt32LE(data.length,size+12);crypto.createHash('md5').update(data).digest().copy(row,size+20);
 let pad=Buffer.alloc((-data.length)&15);entries.push({row,data,pad});offset+=data.length+pad.length}
 for(let lang of ['zhs','eng'])for(let [k,v] of Object.entries(loc))add('localization/'+lang+'/'+k+'.json',Buffer.from(JSON.stringify(v)));
 assets.forEach((data,name)=>add(name,data)); let h=Buffer.alloc(112),cnt=Buffer.alloc(4);h.write('GDPC');[3,4,5,1,2,112,0,112+offset].forEach((x,i)=>h.writeUInt32LE(x,4+i*4));cnt.writeUInt32LE(entries.length);
 fs.writeFileSync('RaidenMod.pck',Buffer.concat([h,...entries.flatMap(e=>[e.data,e.pad]),cnt,...entries.map(e=>e.row)]));
};







