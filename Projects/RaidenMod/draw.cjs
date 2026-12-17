const fs=require('fs')
const palettes={gold:'fff7c9 f5b25a 9f462f',steel:'ffffff b9c7fb 655984',light:'ffffff e3bbff a964ff',lilac:'ffc7ff a57afa 533396',purple:'be85ff 633399 28194c',night:'414777 1e143d 100b22',rose:'fff7f2 ffa6bc df477d',red:'ffb38d cd3759 67123d',jade:'dcffbb 72d5b2 166b79',ocean:'7dfcff 297bac 122451',pink:'fff4dc e677b9 8d357a',sky:'0f1435 5b3296 fda2a7',redsky:'18092f 8d2056 ffbf70',deep:'100d2f 34105f a26aea'}
const attr=(f,key)=>palettes[f]?`<Path.${key}><LinearGradientBrush StartPoint="0.18,0" EndPoint="0.76,1">${palettes[f].split(' ').map((c,i)=>`<GradientStop Color="#${c}" Offset="${i/2}"/>`).join('')}</LinearGradientBrush></Path.${key}>`:''
const ink='211435',white='fff6ff'
const p=(d,f,s=ink,w=3)=>`<Path Data="${d}" StrokeLineJoin="Round" StrokeStartLineCap="Round" StrokeEndLineCap="Round" StrokeThickness="${w}" ${f&&!palettes[f]?'Fill="#'+f+'"':''} ${s&&!palettes[s]?'Stroke="#'+s+'"':''}>${attr(f,'Fill')}${attr(s,'Stroke')}</Path>`
const line=(d,s=white,w=2)=>p(d,null,s,w)
const g=(v,x=0,y=0,r=0,scale=1,a=1)=>`<Canvas Opacity="${a}"><Canvas.RenderTransform><TransformGroup><ScaleTransform ScaleX="${scale}" ScaleY="${scale}"/><RotateTransform Angle="${r}"/><TranslateTransform X="${x}" Y="${y}"/></TransformGroup></Canvas.RenderTransform>${v}</Canvas>`
const e=(x,y,rx,ry,f,s=ink,w=3)=>p(`M${x-rx} ${y}a${rx} ${ry} 0 1 0 ${2*rx} 0a${rx} ${ry} 0 1 0 ${-2*rx} 0Z`,f,s,w)
const rep=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('')
const star=(x,y,r=8,c=white)=>g(p('M0 -12Q1 -1 9 0Q1 1 0 12Q-1 1 -9 0Q-1 -1 0 -12Z',c,null),x,y,0,r/12)
const blossom=(x,y,r=1,t=0)=>g(rep(5,i=>g(p('M0 1 Q-14 -11 -6 -20L0 -17L6 -20Q14 -9 0 1Z','rose','842956',1)+line('M0 0L1 -10','fff4e6',1),0,0,72*i))+e(0,0,4,4,'gold','983755',1),x,y,t,r)
const cord=(x,y,z=1)=>g(p('M0 0Q-5 37 -39 46L-16 48L-22 57Q5 49 5 8Q15 46 36 47L29 40L45 42Q15 23 9 1Z','red')+e(4,3,12,7,'gold')+e(4,11,9,4,'gold'),x,y,0,z)
const swirl=rep(3,i=>g(p('M-7 -19C-4 -40 35 -34 34 5 Q29 -8 13 -7 C0 -6 -10 -10 -7 -19Z',white,null),0,0,i*120))
const sword=p('M-10 52Q-16 -68 2 -174Q25 -96 10 52Z','lilac')+line('M-8 49 Q-15 -67 2 -166',white,4)+line('M3 -139 L5 -63L-2 -50L6 -31L-3 7L4 39','f4ecff',3)+p('M-8 51L-9 142H10L8 51Z','night')+rep(5,i=>g(p('M0 0L7 7L0 14L-7 7Z','red','f9c985',1),0,66+14*i))+p('M-12 136L12 136L10 150Q0 158 -10 150Z','gold')+p('M-9 60C-45 72 -49 42 -26 40L-11 43L0 30L12 43C57 32 40 75 10 60L0 70Z','gold')+e(0,51,11,11,'purple','fff6c9',2)+star(0,51,9)
const leaf=p('M0 0Q-43 -35 -16 -76Q15 -49 0 0Z','jade')+line('M-1 -3L-14 -54','eaffc0')
const icons=[]
icons.push(g(sword,119,133,43,.92)+star(174,56,13)+star(98,150,9))
icons.push(g(leaf,121,202,-30,1.25)+g(leaf,120,203,67,1.45)+g(leaf,117,217,96,1.1)+line('M111 226Q157 134 120 62','1c2955',10)+line('M111 226Q157 134 120 62','97e39c',4)+g(rep(6,i=>g(p('M0 0Q-32 -20 -5 -69L2 -60L8 -68Q32 -30 0 0Z','lilac')+line('M0 0Q8 -22 0 -46','ffe2ff'),0,0,i*60+12)),120,91)+e(120,91,23,23,'purple','fee697',3)+star(120,91,21)+blossom(176,113,.9)+star(66,46,9))
icons.push(line('M212 24L126 168',ink,10)+line('M212 24L126 168','ffc67a',5)+['jade','steel','rose'].map((f,i)=>e(161+i*21,106-34*i,23,22,f)+e(154+i*21,98-34*i,7,4,white,null)).join('')+p('M69 60H135V89C138 112 176 110 176 148V211Q172 235 102 235Q31 235 31 211V148C31 110 69 115 69 89Z','steel')+p('M40 144Q108 159 168 140V209Q101 233 40 210Z','rose','fff9dd',3)+p('M60 52Q102 45 144 52V73Q104 82 60 73Z','red')+line('M68 54L68 71M78 54L78 71M88 54L88 71M98 54L98 71','ffb785',3)+e(104,178,35,36,'gold')+blossom(104,179,1.44)+line('M84 91Q84 114 57 127L52 145',white,7))
icons.push(p('M59 189Q32 129 94 70L93 94Q103 39 166 30L159 45L223 12Q227 114 164 146L180 146Q148 183 105 170L117 183Q97 202 59 189Z','night')+line('M27 231Q132 115 207 36','c9b3ff',6)+line('M82 166L85 118M113 132L122 78M138 104L153 62M99 146L152 132M157 82L192 64','9f86e3',3)+cord(65,185,1.04)+e(76,177,11,10,'gold')+star(182,48,10))
icons.push(g(p('M-15 -98C-124 -95 -146 88 -13 100L-26 75L3 65L-10 26L-28 21L-28 -25L-1 -26L-20 -48L8 -77Z M-58 -54Q-90 -12 -57 49Q-40 0 -58 -54Z','gold')+line('M-31 -84C-119 -53 -105 70 -33 85','fff5bd',5)+p('M26 -87Q98 -70 96 2L62 -13L45 4L17 -19L34 -44L17 -56Z','gold')+p('M19 32L55 22L65 57L40 72Z','gold')+line('M14 -19L33 -45L17 -56','fff7cc',4)+star(84,-48,14),132,124,26))
icons.push(g(p('M-42 -106H42V58L0 38L-42 58Z','gold')+p('M-35 -98H35V44L0 26L-35 44Z','fff1d3','b8645a',2)+line('M-33 21Q-14 -27 23 -43L24 -84M7 -35L-14 -61','673248',4)+blossom(12,-39,1.31)+blossom(-17,-64,.8)+blossom(-13,1,.66)+e(0,17,6,6,'night','daa054',2)+line('M0 17V64','b12154',6)+cord(-4,60,1.05),130,117,18))
icons.push(p('M128 225C45 173 5 119 27 64L68 30L106 36L128 60L152 32L204 39L233 88L215 142Z','purple')+p('M64 43L32 86L37 125L69 159L54 114L73 90L113 79L96 51Z M156 44L148 79L184 96L207 126L225 86L198 51Z M88 168L127 213L179 161L127 180Z','gold')+e(128,120,53,50,'gold')+e(128,120,42,40,'100e27','5d336b',6)+rep(8,i=>g(e(0,-47,4,4,'fff8dd',null),128,120,i*45))+line('M131 59L111 77L132 86 M81 124L49 133L59 152 M172 153L179 171L152 190','fbddff',4)+star(193,63,10))
icons.push(cord(124,176,1.14)+g(rep(4,i=>g(p('M-34 -54L-54 -88L-10 -74L0 -99L10 -74L54 -88L34 -54Z','gold'),0,0,i*90))+e(0,0,79,79,'gold')+e(0,0,64,64,'purple','fff6bd',4)+g(swirl,0,0,0,1.42)+star(45,-46,16),128,107,0,.93))
function save(name,cells,cols,rows,size){
 const inner=cells.map((s,i)=>`<Canvas Width="256" Height="256" ClipToBounds="True" Canvas.Left="${i%cols*256}" Canvas.Top="${Math.floor(i/cols)*256}">${s}</Canvas>`).join('')
 fs.writeFileSync('obj/'+name+'.xaml',`<Canvas xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Width="${cols*size}" Height="${rows*size}"><Canvas><Canvas.RenderTransform><ScaleTransform ScaleX="${size/256}" ScaleY="${size/256}"/></Canvas.RenderTransform>${inner}</Canvas></Canvas>`)
}
save('04',icons,4,2,384)

