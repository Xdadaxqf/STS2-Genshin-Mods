// Match the native 1000 x 760 illustration viewport with an exact 25:19 crop.
module.exports=(b,w,h,tex)=>{
 const scale=Math.floor(Math.min(w/25,h/19)),W=25*scale,H=19*scale
 const left=Math.floor((w-W)/2),top=Math.floor((h-H)/2)
 return tex(W,H,(x,y)=>{
  const p=8+4*((y+top)*w+x+left)
  return [b[p+2],b[p+1],b[p],255]
 })
}
