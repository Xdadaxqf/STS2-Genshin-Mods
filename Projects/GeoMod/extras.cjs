const fs=require('fs'),sizes=require('./obj/sizes.json');
const names=['Energy','Pillar','Jade','Stance','Pact','Done','Star','Crown','Pulse','Stun','Spear','Core','Rise','Ward','Geo','ImperialHeart'];
function sheet(name,slot){
 const [W,H]=sizes[name],raw=fs.readFileSync('obj/'+name+'.bgra');
 const n=slot===undefined?1:4,w=Math.floor(W/n),h=Math.floor(H/n),x=Math.round((slot%4||0)*W/n),y=Math.round(Math.floor((slot||0)/4)*H/n);
 const buf=Buffer.alloc(52+w*h*4);buf.write('GST2');
 [1,w,h,0,0xffffffff,0,0,0,0,w+h*65536,0,5].forEach((v,i)=>buf.writeUInt32LE(v,4+i*4));
 for(let j=0;j<h;j++)for(let i=0;i<w;i++){
 let a=4*((j+y)*W+i+x),d=52+4*(j*w+i);
 buf[d]=raw[a+2];buf[d+1]=raw[a+1];buf[d+2]=raw[a];buf[d+3]=raw[a+3];
 }return buf;
}
function relic(slot){
 const [W,H]=sizes.Relics, raw=fs.readFileSync('obj/Relics.bgra');
 const x=[151,423,697,975,1250][slot%5]-134,y=[162,443,705,980][Math.floor(slot/5)]-134;
 const w=268,b=Buffer.alloc(52+w*w*4);b.write('GST2');
 [1,w,w,0,0xffffffff,0,0,0,0,w+w*65536,0,5].forEach((v,i)=>b.writeUInt32LE(v,4+i*4));
 for(let j=0;j<w;j++)for(let i=0;i<w;i++){
  const s=4*((y+j)*W+x+i),d=52+4*(j*w+i);
  b[d]=raw[s+2];b[d+1]=raw[s+1];b[d+2]=raw[s];b[d+3]=raw[s+3];
 }
 return b;
}
module.exports=add=>{
 for(let key of Object.keys(require('./terms.json'))){
 let i=names.indexOf(key);if(i<0)throw Error(key);
 add('Tip'+key+'.ctex',require('./ui.cjs').term(i));
 }
 add('ImperialHeart.ctex',relic(18));
 add('Back.ctex',sheet('Back'));
 add('Emperor.ctex',sheet('Emperor'));
 add('Poster.ctex',sheet('Poster'));
 add('select.tscn',fs.readFileSync('select.tscn'));
};
module.exports.relic=relic;
