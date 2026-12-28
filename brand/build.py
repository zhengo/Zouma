from pathlib import Path
from PIL import Image,ImageDraw
import re,struct,io
ink='#102B3A'
mint='#22D5B5'
amber='#FFB156'
# 64-unit master. Poll, muzzle, eye, joint and mane.
parts=[(mint,'5,19 16,8 37,8 46,2 45,14 61,30 54,41 38,34 30,42 49,42 39,54 7,54 29,27 37,27 43,31 34,19'),(mint,'2,33 10,23 26,23 18,33'),(amber,'0,46 7,37 15,37 8,46'),(ink,'39,19 45,20 43,24')]
def vector(theme):
 return ''.join('<polygon fill="'+theme.get(c,c)+'" points="'+p+'"/>' for c,p in parts)
def store(name,body,w=64,h=64):
 Path('brand/'+name+'.svg').write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">'+body+'</svg>',encoding='utf8')
store('zouma',vector({}))
store('zouma-ink',vector({mint:ink,amber:ink,ink:'#FFFFFF'}))
store('zouma-app',f'<rect width="64" height="64" rx="14" fill="{ink}"/><g transform="translate(5 7) scale(.88)">'+vector({})+'</g>')
store('lockup',vector({})+'<g fill="#FFFFFF" font-family="Microsoft YaHei UI, sans-serif" font-weight="bold"><text x="76" y="45" font-size="38">走马</text><text x="164" y="44" font-size="33" letter-spacing="1.2" font-family="Arial,sans-serif">ZOUMA</text></g>',305)
def raster(n,bg=True):
 s=16 if n<=64 else 4
 m=n*s
 im=Image.new('RGBA',(m,m))
 d=ImageDraw.Draw(im)
 if bg:d.rounded_rectangle((0,0,m-1,m-1),radius=m*.22,fill=ink)
 for c,p in parts:
  d.polygon([tuple((float(v)*.88+a)*m/64 for a,v in zip([5,7],q.split(','))) for q in p.split()],fill=c)
 return im.resize((n,n),Image.Resampling.LANCZOS)
raster(1024).save('brand/zouma-app.png')
raster(512,False).save('brand/zouma.png')
sizes=[16,20,24,32,40,48,64,128,256]
raster(256).save('src/Zouma.ico',sizes=[(s,s) for s in sizes],append_images=[raster(n) for n in sizes[:-1]])
im=Image.new('RGB',(16,16),'white')
i=raster(16)
im.paste(i,mask=i.getchannel('A'))
im.quantize(colors=256).save('src/Zouma010.bmp')
f=Path('src/Theme.xaml')
t=f.read_text(encoding='utf8')
logo='<ControlTemplate x:Key="Logo" TargetType="Control"><Viewbox><Canvas Width="64" Height="64">'+''.join(f'<Polygon Fill="{c}" Points="{p}"/>' for c,p in parts)+'</Canvas></Viewbox></ControlTemplate>'
f.write_text(re.sub('<ControlTemplate x:Key="Logo".*?</ControlTemplate>',logo,t),encoding='utf8')


