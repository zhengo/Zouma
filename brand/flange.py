from pathlib import Path
from math import sin,cos,pi
def grad(id,colors,diag=False):
 return '<linearGradient id="'+id+'" '+('x2="0.6" y2="1"' if diag else '')+'>'+''.join(f'<stop offset="{i/(len(colors.split())-1):.3f}" stop-color="#{c}"/>' for i,c in enumerate(colors.split()))+'</linearGradient>'
def oval(r,y=0,x=0,fill='none',stroke='none',extra=''):
 return f'<ellipse cx="{x}" cy="{y}" rx="{r}" ry="{r*.481:.2f}" fill="{fill}" stroke="{stroke}" {extra}/>'
def cyl(r,y,h,s,t,edge='#eefbff'):
 b=r*.481
 return f'<path fill="url(#{s})" d="M{-r} {y}v{h}a{r} {b} 0 0 0 {2*r} 0v{-h}Z"/>'+oval(r,y,fill='url(#'+t+')',stroke=edge,extra='stroke-width=".9"')
def pt(x,y): return f'{x:.1f},{y:.1f}'
def move(x,y,g,extra=''):return f'<g transform="translate({pt(x,y)})" {extra}>{g}</g>'
def bolt(gold):
 a='gold' if gold else 'bar'
 b='brass' if gold else 'lid'
 g=cyl(15,-91,91,a,b)
 for i in range(15):
  y=-65+i*4
  g+=f'<path d="M-15 {y} q14 16 30 2" fill="none" stroke="#132935" stroke-opacity=".58" stroke-width="2.3"/><path d="M-15 {y-1.6} q14 16 30 2" fill="none" stroke="#fff" stroke-opacity=".55" stroke-width="1.1"/>'
 g+=cyl(25,-119,26,a,b)+cyl(23,-121,2,a,b)
 for i in range(-11,12):
  x=24.6*sin(i*pi/24)
  g+=f'<path d="M{x} {-117+11.8*cos(i*pi/24)}v20" stroke="#102533" opacity=".35" stroke-width=".85"/>'
 def hx(y):return ' '.join(pt(14*cos(i*pi/3+.22),y+7*sin(i*pi/3+.22)) for i in range(6))
 g+=f'<polygon points="{hx(-121)}" fill="url(#inside)" stroke="#ffffff" stroke-width=".85"/><polygon points="{hx(-119.2)}" fill="#142835"/>'
 return g
def ring(r,inner,y,h):
 return cyl(r,y,h,'bar','lid')+oval(inner,y,fill='url(#inside)',stroke='#ffffff')+oval(inner-2,y+1,fill='#183641')
g='<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 720 610" role="img" aria-label="六孔法兰、六颗内六角圆柱头螺钉与垫片的装配示意"><defs>'
g+=grad('bar','527381 b9d1d6 719199 314955 536e7d aac9d4 f5ffff 7195a2 294457')+grad('inside','0a1c28 142c38 315161 7294a0 33495a')+grad('lid','ffffff a6c3cf dbebf0 8aafc1',True)+grad('gold','a5551d f8a531 ffd797 a9591a ffae45 ffd492 bc671a')+grad('brass','fff0b9 ffb140 e4982a',True)+grad('teal','034d51 09968e 19696c 0c3d4b 007b7a 39e6c0 148a87 113449')+grad('aqua','98fce0 48d8bd 159b93 67edcd',True)
g+='<filter id="blur" x="-50%" y="-100%" width="200%" height="300%"><feGaussianBlur stdDeviation="14"/></filter><g id="steel">'+bolt(False)+'</g><g id="seed">'+bolt(True)+'</g><g id="washer">'+ring(31,16,0,6)+'</g></defs>'
g+=oval(268,465,360,'#020f18',extra='filter="url(#blur)" opacity=".85"')
g+='<g stroke="#62b4b8" fill="none" opacity=".44" stroke-width=".9"><path d="M44 551 682 244M38 247 672 552M360 32V581" stroke-dasharray="9 6"/>'+oval(318,400,360,stroke='#62b4b8')+oval(278,355,360,stroke='#62b4b8',extra='stroke-dasharray="5 5"')+'</g>'
g+=move(360,365,cyl(165,0,78,'bar','lid')+cyl(254,12,61,'teal','aqua','#69ffe1')+cyl(254,7,55,'bar','lid')+cyl(254,1,17,'bar','lid')+cyl(250,-2,3,'bar','lid')+''.join(oval(i,-2,stroke='#507385',extra='opacity=".28" stroke-width=".6"') for i in range(116,250,4))+oval(194,-2,stroke='#174957',extra='stroke-dasharray="14 5 2 5"')+cyl(117,-24,25,'teal','aqua','#a9fff0')+oval(87,-24,fill='url(#inside)',stroke='#dfffef')+oval(81,-20,fill='url(#inside)')+oval(66,-14,fill='#0b212e'))
holes=sorted([(360+194*cos(a*pi/3+.24),363+194*.481*sin(a*pi/3+.24)) for a in range(6)],key=lambda p:p[1])
for x,y in holes:g+=oval(20,y,x,'url(#inside)','#f6ffff')+oval(16,y+1,x,'#0c2029')
for i,(x,y) in enumerate(holes):
 g+=move(x,y,'<path class="aim" stroke="#13857a" stroke-width="1.5" stroke-dasharray="5 4" d="M0 2V-105"/><g class="washer"><use href="#washer" y="-36"/></g><g class="screw"><use href="#'+('seed' if i==5 else 'steel')+'" y="-66"/></g>')
g+='<g font-family="Consolas,monospace" font-size="13" fill="#90c9cc" letter-spacing="1"><path d="M489 123h65l40-40h91M100 376H45v-54" stroke="#84c3c5" fill="none"/><circle cx="489" cy="123" r="3" fill="#FFB156"/><text x="596" y="73">6 × M6</text><text x="27" y="310">60°</text></g></svg>'
Path('brand/flange.svg').write_text(g,encoding='utf8')

