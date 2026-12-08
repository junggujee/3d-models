import math
from PIL import Image, ImageDraw, ImageFont
R,W,SR=8.4,2.2,7.2
def star(k): a=2*math.pi*(k%5)/5; return (math.sin(a)*SR, math.cos(a)*SR)
def pattern(w):
    if w<2:
        off=0 if w==0 else math.pi/4
        return [(0,0,math.sin(off+k*math.pi/2)*R, math.cos(off+k*math.pi/2)*R) for k in range(4)]
    L=[(*star(k),*star(k+2)) for k in range(5)]
    return L+[(0,0,*star(k)) for k in range(5)]
delays={0:[0]*4,1:[0,.39,.26,.13],2:[0]*10}
font=ImageFont.truetype('unity/Assets/Resources/Fonts/NanumMyeongjo.ttf',22)
S=21; P=420; img=Image.new('RGB',(P*3,P+70),(18,16,26)); d=ImageDraw.Draw(img)
titles=['① 내려찍기 → 십자 (동시)','② 휘두르기 → 대각선 (0→0.39초 차례)','③ 크게 → 별 (변5+갈래5 동시)']
for w in range(3):
    ox=w*P+P//2; oy=P//2+50
    d.ellipse((ox-9*S,oy-9*S,ox+9*S,oy+9*S),outline=(70,70,110))
    for i,(ax,az,bx,bz) in enumerate(pattern(w)):
        a=(ox+ax*S,oy-az*S); b=(ox+bx*S,oy-bz*S)
        t=delays[w][i]; col=(255,int(230-300*t),int(120-250*t) if t<.4 else 0)
        d.line([a,b],fill=(90,75,20),width=int(W*S)); d.line([a,b],fill=col,width=4)
        if w==1: d.text(((a[0]+b[0])/2+6,(a[1]+b[1])/2),f"{t:.2f}s",fill=(255,255,255),font=font)
    d.polygon([(ox,oy-14),(ox-8,oy+8),(ox+8,oy+8)],fill=(80,200,255))
    d.text((w*P+14,10),titles[w],fill=(255,220,120),font=font)
img.save('previews/oribeon_patterns.png')
