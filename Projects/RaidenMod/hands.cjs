// Native pointing pivot (163,10); all four wrists meet at the same height.
// Fit each painted silhouette, leaving transparent margins just like GeoMod.
const fs=require('fs')
module.exports=(assets,tex)=>{
 const raw=fs.readFileSync('obj/hands.raw'),w=raw.readUInt32LE(),h=raw.readUInt32LE(4)
 if(w!==1254||h!==1254)throw Error('Hand sheet has changed, recheck gesture pivots')
 const edges=[0,314,625,940,1254],centers=[163,474,779,1092]
 for(const [i,name] of ['Point','Rock','Paper','Scissors'].entries()){
  const cx=i===0?163:197,top=i===0?31:14,scale=1190/(h-top)
  const arm=tex(422,1200,(x,y)=>{
   const u=Math.round(centers[i]+(x-cx)/scale),v=Math.round(top+(y-10)/scale)
   if(u<edges[i]||u>=edges[i+1]||v<0||v>=h)return [0,0,0,0]
   let p=8+4*(v*w+u)
   if(raw[p+3]<24)return [0,0,0,0]
   return [raw[p+2],raw[p+1],raw[p],raw[p+3]]
  })
  assets.set('Arm'+name+'.ctex',arm)
 }
}

