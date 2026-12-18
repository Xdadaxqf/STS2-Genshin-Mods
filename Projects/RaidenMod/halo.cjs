const fs=require("fs"),z=require("zlib");
const S=2,W=288*S,pi=Math.PI,tau=2*pi,R=104;
function chunk(name,data){
 let buf=Buffer.alloc(12+data.length);buf.writeUInt32BE(data.length);buf.write(name,4);
 data.copy(buf,8);buf.writeUInt32BE(z.crc32(buf.subarray(4,-4)),buf.length-4);return buf
}
function paint(level){
 const n=W*W,field=new Float32Array(n);
 const pos=(a,r=R)=>[Math.sin(a)*r,-Math.cos(a)*r];
 function flare([x,y],s,l,stretch=1,a=0){
  x=x*S+W/2;y=y*S+W/2;s*=S;
  const c=Math.cos(a)/s,h=Math.sin(a)/s,b=Math.ceil(s*stretch*3);
  for(let j=Math.max(0,Math.floor(y-b));j<=Math.min(W-1,y+b);j++)
   for(let i=Math.max(0,Math.floor(x-b));i<=Math.min(W-1,x+b);i++){
    let u=i-x,v=j-y;
    field[j*W+i]+=l*Math.exp(-.5*(((u*c+v*h)/stretch)**2+(u*h-v*c)**2))
   }
 }
 const power=a=>((a/tau*9+9)%9<level?1:.22);
 // diffuse electric corona
 for(let i=0;i<180;i++){
  let a=i*tau/180,f=power(a);
  flare(pos(a),13,.023*(.38+f));
  flare(pos(a),4,.043*(.35+f))
 }
 for(let i=0;i<9;i++){
  let mid=tau*(i+.5)/9,f=i<level?1:.16;
  for(let k=0;k<11;k++){
   let a=mid+(k-5)*tau/99,t=Math.abs(a-pi);
   if(t>pi-.332||Math.min(t,Math.abs(t-2*pi/3))<.137)continue;
   let v=.57+.32*Math.cos(k*.98+i*1.7)+.15*Math.sin(k*13.91);
   let p=pos(a,R+Math.sin(12*a)*.95);
   flare(p,.54+v*.82,1.95*f,1.42,a);flare(p,3,.34*f);
   flare(pos(a+.021,R-3-v*2),.44,.74*f,1.7,a);
  }
  if(i!==4){
   let p=pos(mid);flare(p,1.68,2.1*f);flare(p,5,.45*f);
  }
 }
 function crest(x,y,s,f){
  flare([x,y],12,.4*f);flare([x,y],5,.61*f);
  for(let j=0;j<3;j++){
   for(let k=0;k<=36;k++){
    let t=k/36,a=t*1.87+j*tau/3,r=s*(.4+.55*t);
    let p=[x+Math.sin(a)*r,y-Math.cos(a)*r];
    flare(p,s*(.19-.154*t),(.22+.5*t)*f)
   }
  }
  flare([x,y],1.1,1.25*f)
 }
 for(let a of [pi/3,pi,5*pi/3]){
  let f=.26+.74*power(a),[x,y]=pos(a);
  crest(x,y,8.4,f);
  for(let k=0;k<65;k++){
   let t=k*tau/65;
   flare([x+11*Math.cos(t),y+11*Math.sin(t)],.48,f*(.21+.17*Math.cos(3*t)))
  }
  for(let d of [-1,1]){
   let b=a+.164*d;
   flare(pos(b),1.55,f*2,1.7,b);flare(pos(b),6,.32*f)
  }
 }
 // twin tapered eyelids. White-violet central triskelion
 const e=level===9?1.25:.78;
 for(let d of [-1,1])for(let j=-104;j<=104;j++){
  let x=j*.45,t=Math.abs(x)/47,y=-R+d*15*Math.exp(-((x/17)**2));
  let p=[x,y],w=.38+1.05*Math.exp(-(((Math.abs(x)-19)/8)**2));
  flare(p,w,e*(1-t**3)*.48);flare(p,3.4,.016*e*(1-t))
 }
 crest(0,-R,9,e);flare([0,-R],18,.26);
 for(let d of [-1,1]){flare([d*26,-R],1,1.7,8);flare([d*26,-R],5,.55);flare([0,-R+d*19],.8,1.5,1.8,pi/2)}
 for(let i=0;i<112;i++){
  let a=i*2.39996;flare(pos(a,R+Math.sin(i*81)*10),.34+.32*Math.sin(i)**2,.7*power(a))
 }
 const data=Buffer.alloc(W*(W*4+1));
 for(let j=0;j<n;j++){
  let q=field[j],u=Math.min(1,Math.max(0,(q-.13)/1.1)),v=Math.min(1,Math.max(0,(q-.6)/1.45)),p=j*4+Math.floor(j/W)+1;
  data[p]=94+146*u+15*v;data[p+1]=43+95*u+117*v;data[p+2]=255;data[p+3]=255*(1-Math.exp(-q*1.62));
 }
 let head=Buffer.alloc(13);head.writeUInt32BE(W);head.writeUInt32BE(W,4);head[8]=8;head[9]=6;
 return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',head),chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))])
}
fs.mkdirSync('Halo',{recursive:true});
for(let i=0;i<=9;i++)fs.writeFileSync('Halo/charge'+i+'.png',paint(i))
