const fs=require('fs'),assert=require('assert');
const sizes=JSON.parse(fs.readFileSync('obj/sizes.json','utf8').replace(/^\uFEFF/,''));
const raw=new Map(),seen=new Set();
const aux={Pillar17:['Pillar',14],Pillar18:['Pillar',8],GeoStrike:['Star',16],GeoGuard:['Spear',16],Core:['Pact',12],Rise:['Pact',13],Ward:['Pact',14],Meteor:['Star',15]};
const revisions={"Rock":["Pillar04","Pillar08","Pillar09","Pillar10","Pillar12","Pillar13","Pillar14","Pillar16","Jade03","Jade04","Jade07","Jade14","Jade16","Link02","Link06","Link08"],"Sky":["Star02","Star04","Star05","Star08","Star12","Spear06","Spear08","Spear10","Spear11","Spear13","Pact01","Pact02","Pact05","Pact07","Pact08","Link12"]};
for(const [sheet,ids] of Object.entries(revisions))ids.forEach((id,i)=>aux[id]=[sheet,i+1]);
const limits={Pillar:16,Jade:16,Spear:15,Star:14,Pact:11,Link:13};
function rect(id){
 if(id==='PeakRain'||id==='StarCall'){
  const [W,H]=sizes.Ancients,slot=id==='PeakRain'?1:2;
  return {sheet:'Ancients',slot,x:(slot-1)*W/2+4,y:4,w:W/2-8,h:H/2-8,W,H};
 }
 if(id==='Link10'){
  const [W,H]=sizes.Crown,w=Math.min(W,Math.round(H*.7)),h=Math.min(H,Math.round(W/.7));
  return {sheet:'Crown',slot:1,x:Math.floor((W-w)/2),y:Math.floor((H-h)/2),w,h,W,H};
 }
 const replacement=['Jade01'].indexOf(id);
 if(replacement>=0){
  const [W,H]=sizes.Revised;
  return {sheet:'Revised',slot:replacement+1,x:(replacement%2)*W/2+5,y:Math.floor(replacement/2)*H/2+5,w:W/2-10,h:H/2-10,W,H};
 }
 const [,set,num]=id.match(/^([A-Za-z]+)(\d+)$/)||[];
 const [sheet,slot]=aux[id]||[set,Number(num)];
 assert(sheet&&slot>=1&&slot<=16&&(aux[id]||slot<=limits[sheet]),id);
 assert(!(sheet==="Link"&&slot>13)&&!(sheet==="Pact"&&slot>14),"Unused concept tile");
 const [W,H]=sizes[sheet],col=(slot-1)%4,row=Math.floor((slot-1)/4);
 const inset=4;
 const x=Math.round(W*col/4)+inset,y=Math.round(H*row/4)+inset;
 const w=Math.round(W*(col+1)/4)-inset-x,h=Math.round(H*(row+1)/4)-inset-y;
 assert(w>235&&h>175&&x+w<=W&&y+h<=H);
 return {sheet,slot,x,y,w,h,W,H};
}
function texture(id){
 const {sheet,slot,x,y,w,h,W,H}=rect(id);
 const key=sheet+slot;assert(!seen.has(key),'duplicated tile '+key);seen.add(key);
 const data=Buffer.alloc(52+4*w*h);data.write('GST2');
 [1,w,h,0,0xffffffff,0,0,0,0,w+65536*h,0,5].forEach((v,i)=>data.writeUInt32LE(v,4+i*4));
 if(!raw.has(sheet))raw.set(sheet,fs.readFileSync('obj/'+sheet+'.bgra'));
 const pixels=raw.get(sheet);assert.equal(pixels.length,W*H*4);
 for(let j=0;j<h;j++)for(let i=0;i<w;i++){
  const a=4*((y+j)*W+x+i),d=52+4*(j*w+i);
  data[d]=pixels[a+2];data[d+1]=pixels[a+1];data[d+2]=pixels[a];data[d+3]=255;
 }
 return data;
}
module.exports={rect,texture};

