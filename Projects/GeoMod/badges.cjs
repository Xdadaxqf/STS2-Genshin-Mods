// Original silhouettes, rendered as RGBA8 textures at twice display size.
const shapes={
 Energy:['ffba33','17,1 5,18 14,18 11,31 28,11 19,11 23,1'],
 Pillar:['db893e','2,26 2,15 8,11 8,24 11,24 11,5 18,1 22,5 22,20 25,12 30,10 30,27 15,30'],
 Jade:['46e1bd','16,1 29,6 27,20 22,26 16,30 10,26 5,20 3,6','16,7 21,14 16,23 11,14'],
 Stance:['ff6949','1,28 16,13 13,10 30,1 23,19 20,16 5,31'],
 Pact:['d38af5','3,2 23,2 23,7 28,7 28,28 8,28 8,23 3,23','9,9 19,9 19,12 9,12'],
 Done:['9bea72','1,15 6,11 13,18 26,3 31,8 13,29'],
 Star:['fff08a','16,0 20,11 31,16 20,20 16,31 11,20 0,16 11,11'],
 Stun:['a5bce0','1,16 9,4 23,2 31,16 25,26 9,29'],
 Crown:['ffcf47','1,6 10,14 16,2 22,14 31,6 27,26 5,26'],
 Pulse:['ff9e5b','0,14 8,14 12,3 19,22 22,14 31,14 31,18 25,18 19,31 12,13 10,18 0,18']
};
module.exports=(id,b)=>{
 let [color,...paths]=shapes[({Spear:'Stance',Core:'Star',Rise:'Pillar',Ward:'Jade',Geo:'Pulse'})[id]||id];
 const polys=paths.map(path=>path.split(' ').map(v=>v.split(',').map(Number)));
 function inside(poly,x,y){
  let on=false;
  for(let i=0,j=poly.length-1;i<poly.length;j=i++){
   let [u,v]=poly[i],[a,c]=poly[j];
   if((v>y)!=(c>y)&&x<(a-u)*(y-v)/(c-v)+u)on=!on;
  }return on;
 }
 let rgb=Buffer.from(color,'hex');
 for(let i=0;i<128*128;i++){
  let x=i%128/4,y=Math.floor(i/128)/4,p=52+i*4;
  let fill=inside(polys[0],x,y),line=!fill&&[[1,0],[-1,0],[0,1],[0,-1]].some(([a,c])=>inside(polys[0],x+a,y+c));
  let dark=line||(polys[1]&&inside(polys[1],x,y));
  for(let j=0;j<3;j++)b[p+j]=dark?28:Math.min(255,rgb[j]*(x+y<29?1:0.76)+(y<10?36:0));
  b[p+3]=fill||line?255:0;
 }return b;
};
