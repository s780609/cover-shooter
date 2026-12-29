# 把各個造型拼成一張 1920x1080 的遊戲畫面（只用遊戲裡做得到的疊圖，不做後製）
import math
from PIL import Image, ImageDraw, ImageFont
PPU=240; W,H=3840,2160; K=2
idx={l.split()[0]:l.split()[1:] for l in open('out/index.txt')}
def load(n):
    w,h,px,py=idx[n]; im=Image.frombytes('RGBA',(int(w),int(h)),open(f'out/{n}.rgba','rb').read()).transpose(Image.FLIP_TOP_BOTTOM)
    return im,float(px),float(py)
def px(x,y): return (W/2+x*PPU, H/2-y*PPU)
frame=Image.new('RGBA',(W,H),(0,0,0,255))
def put(n,x,y,scale=1.0,deg=0.0,alpha=1.0):
    im,pvx,pvy=load(n); s=scale
    im=im.resize((max(1,round(im.width*s)),max(1,round(im.height*s))),Image.LANCZOS)
    cx,cy=pvx*im.width,(1-pvy)*im.height
    # 繞著對位點轉：先把對位點移到大畫布中央
    R=int(math.hypot(im.width,im.height))+4; big=Image.new('RGBA',(2*R,2*R),(0,0,0,0)); big.alpha_composite(im,(round(R-cx),round(R-cy)))
    if deg: big=big.rotate(deg,resample=Image.BICUBIC)
    if alpha<1: big.putalpha(big.getchannel('A').point(lambda v:int(v*alpha)))
    X,Y=px(x,y); layer=Image.new('RGBA',(W,H),(0,0,0,0)); layer.paste(big,(round(X-R),round(Y-R))); frame.alpha_composite(layer)
def line(a,b,color,width):
    layer=Image.new('RGBA',(W,H),(0,0,0,0)); ImageDraw.Draw(layer).line([px(*a),px(*b)],fill=color,width=width*K); frame.alpha_composite(layer)
def rot(x,y,deg):
    r=math.radians(deg); return x*math.cos(r)-y*math.sin(r), x*math.sin(r)+y*math.cos(r)

put('hall',0,0)
# 敵人：遠的小、近的大
put('dealer',2.7,1.25,0.55); put('dealer',-3.4,0.75,0.65); put('guard',-0.6,1.0,0.6); put('dice',4.6,-1.7,1.0)
# 發牌機器人的瞄準線和飛過來的牌（敵人的攻擊才用冷青色）
line((-3.0,1.3),(-0.2,-2.6),(79,227,255,70),3); put('card',-1.7,-0.5,0.8)
put('table',0,-3.0,0.9)
# 主角
s=0.95; hx,hy=0,-4.25
put('hero',hx,hy,s)
aim=(2.7,2.0)                                    # 準星：瞄著發牌機器人
sh=(hx+0.47*s,hy+2.24*s); grip=(hx+0.88*s,hy+2.42*s)
ang=math.degrees(math.atan2(aim[1]-grip[1],aim[0]-grip[0]))-90
kick=rot(0,-0.07,ang); grip=(grip[0]+kick[0],grip[1]+kick[1])
# 兩節手臂：肩膀到握把
u,f=0.4*s,0.42*s; dx,dy=grip[0]-sh[0],grip[1]-sh[1]; d=math.hypot(dx,dy); dx/=d; dy/=d; reach=max(abs(u-f)+.001,min(u+f-.001,d))
al=(u*u-f*f+reach*reach)/(2*reach); side=math.sqrt(max(0,u*u-al*al)); el=(sh[0]+dx*al+dy*side, sh[1]+dy*al-dx*side)
down=lambda ax,ay: math.degrees(math.atan2(ax,-ay))
put('arm1',sh[0],sh[1],s,down(el[0]-sh[0],el[1]-sh[1])); put('smg',grip[0],grip[1],s,ang+3)
put('arm2',el[0],el[1],s,down(grip[0]-el[0],grip[1]-el[1]))
mz=rot(0,1.16*s,ang+3); mz=(grip[0]+mz[0],grip[1]+mz[1])
line(mz,aim,(255,236,170,150),3); put('flash',mz[0],mz[1],s*0.9,ang+3)
for k,(ox,oy,r) in enumerate([(0.45,0.3,40),(0.9,0.2,110),(1.3,-0.3,200)]): put('shell',grip[0]+ox,grip[1]+oy,s,r,1-0.25*k)
# 命中的火花
for k in range(7):
    a=k*0.9+0.3; line(aim,(aim[0]+math.cos(a)*0.32,aim[1]+math.sin(a)*0.32),(255,225,140,230),3)
# 介面
dr=ImageDraw.Draw(frame); F=lambda n: ImageFont.truetype('../../Assets/Resources/Fonts/NotoSansTC-Game.ttf',n*K)
gold=(242,193,78); cream=(255,241,201); wine=(150,28,60)
dr.text((36*K,30*K),'第 1 / 5 波',font=F(40),fill=cream)
dr.rounded_rectangle((1716*K,24*K,1890*K,84*K),14*K,fill=(20,12,20),outline=gold,width=2*K); dr.text((1748*K,34*K),'音效 開',font=F(30),fill=cream)
for i,(name,val,ratio,col) in enumerate([('生命',100,1.0,wine),('掩體',240,0.8,gold)]):
    y=(960+i*56)*K; dr.rectangle((50*K,y,466*K,y+38*K),fill=(20,12,20),outline=gold,width=2*K); dr.rectangle((54*K,y+4*K,(54+int(408*ratio))*K,y+34*K),fill=col)
    dr.text((66*K,y+1*K),name,font=F(26),fill=(15,10,14) if col==gold else cream); dr.text((480*K,y-2*K),str(val),font=F(32),fill=cream)
dr.text((1640*K,950*K),'18 / 24',font=F(70),fill=gold)
cx,cy=px(*aim)
for ddx,ddy,w,h in [(-30*K,0,22*K,4*K),(30*K,0,22*K,4*K),(0,-30*K,4*K,22*K),(0,30*K,4*K,22*K)]: dr.rectangle((cx+ddx-w/2,cy+ddy-h/2,cx+ddx+w/2,cy+ddy+h/2),fill=cream)
dr.ellipse((cx-4*K,cy-4*K,cx+4*K,cy+4*K),fill=cream)
full=frame.convert('RGB'); full.resize((1920,1080),Image.LANCZOS).save('mock.png')
X,Y=px(hx,hy); full.crop((int(X-900),int(Y-1250),int(X+1100),int(Y+150))).resize((1400,980),Image.LANCZOS).save('mock-hero.png'); print('ok')
