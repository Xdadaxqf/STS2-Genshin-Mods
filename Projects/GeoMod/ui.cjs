const fs=require('fs'),sizes=require('./obj/sizes.json'),cache={};
function pixels(name){return cache[name]??=fs.readFileSync('obj/'+name+'.bgra')}
function texture(name,x,y,w,h,W=w,H=h,portrait=false){
 const b=Buffer.alloc(52+W*H*4),raw=pixels(name),stride=sizes[name][0];
 b.write('GST2');[1,W,H,0,0xffffffff,0,0,0,0,W+65536*H,0,5].forEach((v,i)=>b.writeUInt32LE(v,4+i*4));
 const samples=Math.min(4,Math.ceil(w/W));
 for(let j=0;j<H;j++)for(let i=0;i<W;i++){
  let p=52+4*(j*W+i),a=0,r=0,g=0,blue=0;
  for(let m=0;m<samples;m++)for(let n=0;n<samples;n++){
   const xx=x+Math.floor((i+(m+.5)/samples)*w/W),yy=y+Math.floor((j+(n+.5)/samples)*h/H);
   if(xx<0||xx>=stride||yy<0||yy>=sizes[name][1])continue;
   const q=4*(yy*stride+xx),v=raw[q+3];
   a+=v;r+=raw[q+2]*v;g+=raw[q+1]*v;blue+=raw[q]*v;
  }
  if(a){b[p]=r/a;b[p+1]=g/a;b[p+2]=blue/a;b[p+3]=a/(samples*samples)}
  if(portrait){
   // Match the clipped corners of the top bar slot. Its frame supplies the border.
   const dx=Math.min(i+.5,W-i-.5),dy=Math.min(j+.5,H-j-.5);
   const coverage=Math.min(1,Math.max(0,(dx+dy-W*.18)*.707+.5));
   b[p+3]=Math.round(b[p+3]*coverage);
  }
 }
 return b;
}
// Group disconnected ink strokes by their atlas cell, then center each symbol.
function split(name,cols,rows){
 const [w,h]=sizes[name],raw=pixels(name),seen=new Uint8Array(w*h);
 const groups=Array.from({length:cols*rows},()=>[]);
 for(let i=0;i<w*h;i++){
  if(seen[i]||raw[i*4+3]<64)continue;
  let queue=[i],x=0,y=0;seen[i]=1;
  for(const p of queue){
   x+=p%w;y+=Math.floor(p/w);
   for(const q of [p-1,p+1,p-w,p+w])if(!seen[q]&&raw[q*4+3]>=64){seen[q]=1;queue.push(q)}
  }
  if(queue.length<22)continue;
  groups[Math.floor(y/queue.length*rows/h)*cols+Math.floor(x/queue.length*cols/w)].push(queue);
 }
 return groups.map((group,k)=>{
  const key=name+k,b=Buffer.alloc(raw.length);let l=w,t=h,r=0,d=0;
  for(const part of group)for(const p of part){
   const x=p%w,y=Math.floor(p/w);
   l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);d=Math.max(d,y);
   for(const q of [p,p-1,p+1,p-w,p+w])if(q>=0&&q<w*h)b.writeUInt32LE(raw.readUInt32LE(q*4),q*4);
  }
  if(r-l<80||d-t<80)throw Error(key);
  const side=Math.ceil(Math.max(r-l,d-t)*1.08),n=name==='Vials'?128:96;
  sizes[key]=[w,h];cache[key]=b;
  const result=texture(key,Math.floor((l+r-side)/2),Math.floor((t+d-side)/2),side,side,n,n);
  delete cache[key];return result;
 });
}
const vials=split('Vials',4,2),status=split('Status',4,4),powers=split('Badges',5,5);
exports.vial=i=>vials[i];
exports.term=i=>status[i];
exports.pack=add=>{
 for(let i=0;i<20;i++)add('Badge'+String(i+1).padStart(2,'0')+'.ctex',powers[i]);
 add('TrialSeal.ctex',texture('TrialSeal',0,0,...sizes.TrialSeal,192,192));
 add('Face.ctex',texture('Revised',833,550,515,515,192,192,true));
 add('portrait.tscn',fs.readFileSync('portrait.tscn'));
 add('Doze.ctex',texture('Doze',0,0,...sizes.Doze));
 add('Camp.ctex',texture('Camp',0,0,...sizes.Camp));
 add('Visitor.ctex',texture('Visitor',0,0,512,1024));
 add('GeoStar.ctex',texture('GeoStar',0,0,...sizes.GeoStar,512,512));
 add('WarPose.ctex',texture('Warrior',0,0,...sizes.Warrior));
 add('PatronPose.ctex',texture('Scholar',0,0,...sizes.Scholar));
 ['Point','Fist','Paper','Vee'].forEach((v,i)=>{
  const ink=texture('Visitor',[511,770,1038,1321][i],0,214,1024,280,1200);
  const arm=Buffer.alloc(52+422*1200*4);
  ink.copy(arm,0,0,52);arm.writeUInt32LE(422,8);arm.writeUInt32LE(422+1200*65536,40);
  for(let y=0;y<1200;y++)ink.copy(arm,52+(422*y+71)*4,52+y*1120,52+(y+1)*1120);
  add(v+'.ctex',arm);
 });
};
exports.eventArt=id=>texture(id,0,0,...sizes[id]);
