// Local sword bloom, clipped at the two foreground finger contours in source coordinates.
module.exports=function bloom(x,y,col){
 if(x<1217||x>1285||y<375||y>405)return col
 const line=pts=>{
  for(let i=1;i<pts.length;i++){
   let [u,v]=pts[i-1],[a,b]=pts[i]
   if(x<=a)return v+(x-u)*(b-v)/(a-u)
  }
  return pts.at(-1)[1]
 }
 let top=line([[1217,390],[1230,388],[1250,380],[1270,375],[1274,377],[1285,385]])
 let edge=line([[1217,402],[1233,404],[1240,399.6],[1250,395],[1260,391.5],[1271,387.7],[1285,383]])
 const sat=z=>Math.max(0,Math.min(1,z))
 const a=sat((x-1217)/3)*sat((y-top+1)/2)*sat(edge+0.65-y)*sat((1285-x)/2)
 const k=sat((x-1229)/48)
 const shadow=0.87*Math.exp(-Math.pow((edge-y-1.0)/1.05,2))*sat((x-1234)/6)
 return [255-6*k-32*shadow,255-11*k-147*shadow,255-6*k-94*shadow,255].map((c,i)=>Math.round(col[i]*(1-a)+c*a))
}


