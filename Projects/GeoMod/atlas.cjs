const raw=require('fs').readFileSync('obj/atlas.bgra');
module.exports=(x,y,w,h)=>{
 const b=Buffer.alloc(52+4*w*h);b.write('GST2');
 [1,w,h,0,0xffffffff,0,0,0,0,w+h*65536,0,5].forEach((v,i)=>b.writeUInt32LE(v,4+i*4));
 for(let j=0;j<h;j++)for(let i=0;i<w;i++){
  const src=4*((y+j)*1254+x+i),dst=52+4*(j*w+i);
  b[dst]=raw[src+2];b[dst+1]=raw[src+1];b[dst+2]=raw[src];b[dst+3]=raw[src+3];
 }
 return b;
};
