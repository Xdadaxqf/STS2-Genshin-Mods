const terms=require('./terms.json');
const tags=Object.fromEntries(Object.entries(terms).map(([k,[word]])=>[word,k]));
Object.assign(tags,{'违约':'Pact','契约奖励':'Pact','持盾':'Jade','护盾':'Jade','岩能量':'Energy'});
const pattern=new RegExp(Object.keys(tags).sort((a,b)=>b.length-a.length).join('|'),'g');
const map={};
exports.mark=(id,desc)=>{
 let seen=new Set();
 const display=desc.replace(pattern,word=>{seen.add(tags[word]);return '[gold]'+word+'[/gold]'});
 if(seen.size)map[id]=[...seen];
 return display;
};
exports.compile=loc=>{
 for(const [id,[title,desc]] of Object.entries(terms)){
  loc.cards['GEO_MOD_TERM_'+id+'.title']=title;
  loc.cards['GEO_MOD_TERM_'+id+'.description']=desc;
 }
 return 'internal static partial class Terms {\n internal static readonly Dictionary<string,string[]> Keys=new(){\n'+Object.entries(map).map(([id,words])=>'  ["'+id+'"]='+JSON.stringify(words)+',').join('\n')+'\n };\n}\n';
};
