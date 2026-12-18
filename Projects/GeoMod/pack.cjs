// Godot 4 PCK v3, uncompressed RGBA8 CompressedTexture2D.
const fs=require('fs'),crypto=require('crypto');
function art(id,n){
 let w=n<93?320:128,h=n<93?240:128,b=Buffer.alloc(52+w*h*4);
 b.write('GST2');[1,w,h,0,0xffffffff,0,0,0,0,w+h*65536,0,5].forEach((x,i)=>b.writeUInt32LE(x,4+i*4));
 const icon=n>=93,seed=(n+7)*13,pi=Math.PI;
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
 let u=(x-w/2)/h,v=y/h-.5,r=Math.hypot(u,v),a=Math.atan2(v,u),t=seed%7;
 let rgb=[24+t*3,23+t,38+t*2],alpha=icon&&r>.49?0:255;
 let gold=[244,183,79],light=[255,234,164];
 if(r<.32)rgb=[98+t*12,57+t*4,31];
 if(Math.abs(r-.365)<.005||Math.abs(r-.45)<.009||Math.abs(r-.41)<.025&&Math.sin(24*a)>.92)rgb=gold;
 if(!icon){
 if(Math.hypot(u-.23,v+.19)<.104)rgb=light;
 for(let j=0;j<3;j++)if(v>.06+j*.105+.09*Math.cos(u*10+seed+j)+.03*Math.sin(31*u+j))rgb=[82-j*29,61-j*20,55-j*13];
 }
 let count=3+n%5,f=2*pi/count,ang=a+seed*.1,dx=r*Math.cos(Math.round(ang/f)*f-ang),dy=r*Math.sin(Math.round(ang/f)*f-ang);
 if(Math.abs(dx-.19)/.178+Math.abs(dy)/.068<1)rgb=dy>0?gold:[180,97,40];
 if(Math.abs(u)+Math.abs(v)<.12)rgb=light;
 if(Math.abs(u)+Math.abs(v)<.072)rgb=[30,29,37];
 if(id==='Warden'&&((v>-.04&&v<.41&&Math.abs(u)<.09+.43*v)||(Math.hypot(u,v+.105)<.106)))rgb=Math.abs(u)<.04&&v<-.05?light:[29,31,46];
 let p=52+(y*w+x)*4; b[p]=rgb[0];b[p+1]=rgb[1];b[p+2]=rgb[2];b[p+3]=alpha;
 }return b;
}
module.exports=(loc,assets)=>{
 let entries=[],offset=0;
 function add(path,data){
 let name=Buffer.from('GeoMod/'+path),size=(name.length+4)&~3,row=Buffer.alloc(size+40);row.writeUInt32LE(size);name.copy(row,4);row.writeUInt32LE(offset,size+4);row.writeUInt32LE(data.length,size+12);crypto.createHash('md5').update(data).digest().copy(row,size+20);
 let pad=Buffer.alloc((-data.length)&15);entries.push({row,data,pad});offset+=data.length+pad.length}
 for(let lang of ['zhs','eng'])for(let [k,v] of Object.entries(loc))add('localization/'+lang+'/'+k+'.json',Buffer.from(JSON.stringify(v)));
 require('./minticons.cjs').pack(add,()=>art('status',120));
 const atlas=require('./atlas.cjs');
 add('Zhongli.ctex',atlas(0,0,1254,1254));
 add('Warden.ctex',atlas(342,0,270,270));
 const portraits=require('./portraits.cjs');
 assets.forEach((id,n)=>add(id+'.ctex',n<93?portraits.texture(id):n<111?require("./extras.cjs").relic(n-93):require("./ui.cjs").vial(n-111)));
 require("./ui.cjs").pack(add);
 require('./extras.cjs')(add);
 for(const id of [...require('./encounters.json').map(row=>row[0]),'NorthBank','MintVault'])add(id+'.ctex',require('./ui.cjs').eventArt(id));
 for(const id of Object.keys(require('./voices.json')))add('voice/'+id+'.mp3',fs.readFileSync('obj/'+id+'.mp3'));
 let h=Buffer.alloc(112),cnt=Buffer.alloc(4);h.write('GDPC');[3,4,5,1,2,112,0,112+offset].forEach((x,i)=>h.writeUInt32LE(x,4+i*4));cnt.writeUInt32LE(entries.length);
 fs.writeFileSync('GeoMod.pck',Buffer.concat([h,...entries.flatMap(e=>[e.data,e.pad]),cnt,...entries.map(e=>e.row)]));
};







