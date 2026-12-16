# Makes the pictures of the Earth for version 1.6 from the NASA / GEBCO / Natural Earth files.
import sys,os,struct,zipfile,subprocess
import numpy as np
S=sys.argv[1]; R=S+"/earth16/raw/"; O=S+"/earth16/out/"; W,H=8192,4096
def load(src,depth=True):
    d=subprocess.run(["ffmpeg","-v","error","-i",src,"-vf",f"format=gray16le,scale={W}:{H}:flags=area","-f","rawvideo","-"],capture_output=True,check=True).stdout
    return np.frombuffer(d,"<u2").reshape(H,W).astype(np.float32)/257.
def blur(a,s):
    n=int(s*3+.5); k=np.exp(-.5*(np.arange(-n,n+1)/s)**2).astype(np.float32); k/=k.sum()
    out=np.zeros_like(a)
    p=np.pad(a,((0,0),(n,n)),mode="wrap")
    for i,w in enumerate(k): out+=w*p[:,i:i+W]
    p=np.pad(out,((n,n),(0,0)),mode="edge"); out=np.zeros_like(a)
    for i,w in enumerate(k): out+=w*p[i:i+H]
    return out
elev=np.maximum(load(S+"/dl16/elev/elev.jpg")*25-12,0); bath=(load(S+"/dl16/bath/bath.jpg")-255)*31.4; bath[bath>-40]=0
lat=(90-(np.arange(H)+.5)*180/H); cos=np.maximum(np.cos(np.radians(lat)),.3).astype(np.float32)[:,None]
px=111320*180/H
def shade(h):  # sunlight from the north-west: positive = lit
    gx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*px*cos); gy=np.zeros_like(h); gy[1:-1]=(h[:-2]-h[2:])/(2*px)
    return (-(gx*-.7071+gy*.7071))  # slope that falls toward the light... height grows away from the light = lit
def soft(s,gate): return np.sign(s)*np.maximum(np.abs(s)-gate,0)
def hills(h,gain):
    a=soft(shade(blur(h,.7)),.0012)*1.0+soft(shade(blur(h,2.2)),.0006)*1.5+soft(shade(blur(h,7)),.0004)*2.2
    hollow=(blur(h,1)-blur(h,9))/900.  # valleys are darker, ridges brighter
    return np.tanh(a*gain+np.clip(hollow,-.6,.6)*.45)
land=elev>0
s=hills(elev,17); w=hills(bath,5)
m=blur(land.astype(np.float32),1.0); s=s*m+w*(1-m)
green=np.clip(.5+.5*s,0,1)*255
red=np.clip(blur(elev,1)/8000,0,1)*255
l=load(S+"/dl16/lights/lights.jpg"); blue=np.clip((l-14)/(255-14),0,1); blue=blue**1.35*.95*255
np.clip(np.stack([red,green,blue],-1)+.5,0,255).astype(np.uint8).tofile(R+"info.rgb")
# lakes: filled polygons (even-odd) at 16384 x 8192, then softened so the game can draw a smooth edge at the middle value
z=zipfile.ZipFile(S+"/dl16/lakes/lakes.zip"); d=z.read("ne_10m_lakes.shp"); LW,LH=16384,8192
full=np.zeros((LH,LW),np.uint8); at=100; n=0
while at<len(d):
    size=struct.unpack(">i",d[at+4:at+8])[0]*2; r=d[at+8:at+8+size]; at+=8+size
    if struct.unpack("<i",r[:4])[0] not in(5,15,25): continue
    parts,points=struct.unpack("<2i",r[36:44]); st=list(struct.unpack(f"<{parts}i",r[44:44+4*parts]))+[points]
    p=np.frombuffer(r,"<f8",points*2,44+4*parts).reshape(-1,2)
    x=(p[:,0]+180)/360*LW; y=(90-p[:,1])/180*LH; n+=1
    X0,X1,Y0,Y1=max(int(x.min())-1,0),min(int(x.max())+2,LW),max(int(y.min())-1,0),min(int(y.max())+2,LH); mask=np.zeros((Y1-Y0,X1-X0+1),np.int32)
    for a,b in zip(st,st[1:]):
        for i in range(a,b-1):
            x0,y0,x1,y1=x[i],y[i],x[i+1],y[i+1]
            if y0==y1: continue
            lo,hi=(y0,y1) if y0<y1 else (y1,y0)
            r0,r1=int(np.ceil(lo-.5)),int(np.ceil(hi-.5))
            for q in range(r0,r1):
                c=int(np.ceil(x0+(q+.5-y0)*(x1-x0)/(y1-y0)-.5)); mask[min(max(q,Y0),Y1-1)-Y0,min(max(c,X0),X1)-X0]+=1
    full[Y0:Y1,X0:X1]|=(np.cumsum(mask,1)[:,:-1]&1).astype(np.uint8)  # lakes that are in the file twice must not cancel out
full=full.astype(np.float32)
half=(full[::2,::2]+full[1::2,::2]+full[::2,1::2]+full[1::2,1::2])/4
lakes=np.clip(blur(half,.8)*1.15,0,1)*255
(lakes+.5).clip(0,255).astype(np.uint8).tofile(R+"lakes.gray"); print("lakes",n,"share",half.mean())
