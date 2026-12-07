"""Bake the floating gallery studies from the same GRN records used by the full sculptures.

Run from Tools with Python, NumPy and Pillow. The outlines are in the 480 x 270
formation composition, y down. Each part has its own thickness and depth.
"""
from pathlib import Path
from io import BytesIO
import struct
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# (outline, roundness in picture units, front offset, draw the reverse shell)
# Preserve the gaps between objects: antialiasing a rectangular crop leaves a visible card.
PARTS = {
 'Feline': [
  ([(7,148),(13,129),(21,109),(26,85),(34,72),(44,66),(51,54),(60,46),(66,44),(69,65),(78,65),(92,52),(89,72),(96,80),(102,88),(109,95),(109,102),(104,109),(97,113),(87,117),(82,125),(83,138),(90,153),(95,171),(94,183),(88,197),(74,204),(54,204),(36,196),(20,183),(10,168)],30,0,True)],
 'Meat': [
  ([(125,115),(129,107),(137,102),(160,96),(207,84),(262,71),(286,71),(300,77),(321,96),(344,124),(352,133),(349,143),(338,154),(277,171),(198,193),(178,198),(166,193),(158,184),(129,134)],15,0,True)],
 'Memo': [
  ([(140,60),(144,53),(308,19),(317,21),(322,45),(347,161),(318,202),(183,217),(177,211)],5,0,True),
  ([(284,157),(300,141),(373,83),(381,81),(391,86),(390,93),(316,152),(286,162)],3,12,True)],
 'Bricks': [
  ([(150,181),(157,173),(174,171),(180,163),(186,160),(190,146),(196,144),(198,158),(207,160),(210,137),(197,139),(196,132),(241,84),(248,81),(283,88),(285,78),(299,77),(302,82),(301,99),(338,129),(341,139),(327,139),(327,166),(331,163),(332,149),(340,143),(347,145),(349,138),(360,140),(360,148),(369,152),(367,163),(359,165),(359,173),(375,179),(375,187),(305,207),(282,208),(154,192)],21,0,True)],
 'Phone': [
  ([(164,184),(165,177),(223,58),(233,48),(244,44),(309,42),(320,46),(324,55),(319,74),(273,197),(264,209),(254,215),(244,217),(174,204),(164,197)],6,0,True)],
 'Sale': [
  ([(140,91),(142,64),(147,57),(182,49),(189,37),(195,34),(196,25),(202,13),(212,7),(221,6),(231,13),(239,23),(247,17),(257,8),(268,7),(280,16),(281,29),(276,38),(284,44),(317,39),(327,42),(332,53),(337,81),(333,92),(260,113),(242,126),(223,120),(151,114),(139,107)],5,0,True)],
 'Ramen': [
  ([(139,129),(140,116),(147,101),(147,92),(162,85),(177,82),(182,79),(189,87),(210,80),(235,76),(273,76),(299,86),(314,99),(324,119),(327,137),(319,156),(311,174),(296,190),(277,203),(261,213),(200,215),(180,205),(164,193),(150,175),(143,155)],26,0,True),
  ([(235,69),(247,59),(259,56),(274,56),(269,69),(266,96),(260,114),(246,127),(231,125),(240,106),(244,86)],5,16,True),
  ([(241,65),(370,21),(378,22),(377,29),(244,71)],2,21,True),
  ([(239,71),(378,36),(383,39),(382,45),(242,76)],2,22,True)],
 'Beer': [
  ([(194,127),(196,119),(202,116),(209,114),(217,114),(225,115),(234,117),(243,126),(249,131),(249,141),(243,173),(241,215),(237,228),(208,231),(202,223),(199,170)],16,0,True),
  ([(270,130),(274,117),(280,108),(282,76),(281,67),(283,59),(304,58),(308,66),(306,76),(309,105),(311,119),(318,131),(320,147),(319,221),(314,230),(280,231),(271,227)],16,-3,True)],
 'Tent': [
  ([(135,174),(149,153),(199,94),(236,87),(282,71),(309,95),(346,146),(363,196),(354,204),(251,204),(227,198),(186,200),(182,177)],30,0,True)],
 'Music': [
  ([(52,179),(56,168),(71,151),(92,135),(113,123),(126,121),(131,97),(143,79),(159,72),(178,68),(239,63),(245,58),(258,59),(268,65),(285,58),(314,55),(333,62),(349,79),(357,101),(359,128),(354,148),(337,168),(312,180),(246,196),(166,210),(146,205),(132,194),(125,178),(111,187),(86,198),(71,200),(58,193)],22,0,True)]
}
def cap(x,y,cx,cy,rx,ry,tilt=0):
    return np.sqrt(np.maximum(0,1-((x-cx)/rx)**2-((y-cy-tilt*(x-cx))/ry)**2))

def shape(motif, x, y, inside, part, tone):
    if motif=='Feline':
        skull=cap(x,y,67,93,40,28,-.17); cheek=cap(x,y,67,106,32,21,-.17)
        nose=cap(x,y,97,98,13,12); neck=cap(x,y,55,151,45,55,-.20)
        ear=cap(x,y,59,65,13,22,-.7)
        return -.07*y+inside*(4+np.maximum.reduce((26*skull+5*cheek,15*nose,32*neck,15*ear)))+2*tone
    if motif=='Meat':
        base=4+(148-y)*.22+(x-230)*.035
        cuts=np.maximum.reduce([cap(x,y,cx,cy,rx,ry,.34) for cx,cy,rx,ry in [(189,149,32,31),(217,138,35,33),(250,129,38,31),(279,112,41,29)]])
        return base+inside*(4+11*cuts)+2.5*tone
    if motif=='Memo':
        return (x-235)*.10+(120-y)*.05 + (14+3.5*inside if part else 3*inside)
    if motif=='Phone': return .16*(x-240)+.065*(130-y)+3*inside
    if motif=='Sale': return 4*np.sin((x-140)/197*np.pi)+3*inside
    if motif=='Ramen':
        return (36*cap(x,y,232,140,96,75) + .22*(y-116) if part==0 else 20+6*inside)
    if motif=='Bricks':
        return 17*inside + np.where(y<134,8-abs(y-109)*.25,10+(x-265)*.07)
    if motif=='Tent': return inside*16+np.maximum(0,1-abs(x-207)/84)*15+(y-100)*.12
    return PARTS[motif][part][1]*inside
def bake(motif,path):
    b=path.read_bytes(); stride={b'GRN1':12,b'GRN2':16}[b[:4]]
    a=np.frombuffer(b[4:],np.uint8).reshape(-1,stride)
    uv=a[:,:4].copy().view('<u2').astype(float)/65535
    x,y=uv[:,0]*480,(1-uv[:,1])*270
    ix=np.int32(np.clip(x*2,0,959));iy=np.int32(np.clip(y*2,0,539))
    rng=np.random.default_rng(1741+sum(motif.encode()))
    parts=PARTS[motif]; cloud=[]; colors=[]; values=[]; sizes=[]; normals=[]
    def add(xx,yy,zz,cc,v,s,normal):
        normals.append(normal)
        cloud.append(np.column_stack((xx,yy,zz)));colors.append(cc);values.append(v);sizes.append(s)
    for j,(polygon,thickness,offset,back) in enumerate(parts):
        mask=Image.new('L',(960,540)); ImageDraw.Draw(mask).polygon([(2*u,2*v) for u,v in polygon],fill=255)
        cover=np.asarray(mask)[iy,ix]>0
        ind=np.flatnonzero(cover)
        xx,yy=x[ind],y[ind]
        blur=np.asarray(mask.filter(ImageFilter.GaussianBlur(thickness*.86))).astype(float)/255
        edge=blur[iy[ind],ix[ind]]
        inside=np.sqrt(np.clip((edge-.49)*1.92,0,1))
        rgb=a[ind,4:7].astype(float)/255
        value=rgb@np.array([.36,.49,.15])
        keep=np.ones(len(ind))
        if motif=='Feline':
            keep*=np.clip((207-yy)/21,0,1);keep*=np.clip((xx-4)/9,0,1)
        z=shape(motif,xx,yy,inside,j,value)
        def height(dx,dy,reverse=False):
            field=blur[np.clip(iy[ind]+dy,0,539),np.clip(ix[ind]+dx,0,959)]
            depth=np.sqrt(np.clip((field-.49)*1.92,0,1))
            h=shape(motif,xx+.5*dx,yy+.5*dy,depth,j,value)
            return h-(.8+1.72*thickness*depth) if reverse else h
        def normal(reverse=False):
            sign=-1 if reverse else 1
            return sign*np.column_stack((height(-1,0,reverse)-height(1,0,reverse),
                height(0,1,reverse)-height(0,-1,reverse), -np.ones(len(ind))))
        front_normal=normal()
        probability=np.clip((.30+.70*np.sqrt(value))*keep,0,1)
        take=rng.random(len(ind))<probability
        size=np.clip(.75+.72*value,.65,1.45)
        add(xx[take],yy[take],z[take],rgb[take],value[take],size[take],front_normal[take])
        if back:
            use=rng.random(len(ind))<(.23*probability)
            rear=z[use]-(.8+1.72*thickness*inside[use])
            add(xx[use],yy[use],rear,rgb[use]*.70,value[use]*.68,size[use]*.89,normal(True)[use])
            # A shaded, turned edge between the two sides is visible in a three-quarter view.
            use=(edge<.71)&(rng.random(len(ind))<.54*probability)
            wallz=z[use]-rng.random(np.sum(use))*(.8+1.72*thickness*inside[use])
            add(xx[use],yy[use],wallz,rgb[use]*.81,value[use]*.8,size[use]*.86,front_normal[use]*np.array([1,1,.15]))
    if motif=='Feline':
        # Whisker roots, arcs and fine tips sit at different depths in front of the profile.
        for k,(ex,ey) in enumerate([(140,85),(146,91),(142,103),(140,122),(128,129),(121,127)]):
            u=np.sort(rng.random(120));sx,sy=103-k*.52,101+.8*k
            xx=sx+u*(ex-sx); yy=sy+(ey-sy)*u-12*np.sin(np.pi*u)
            zz=8+11*np.sin(2*u+k*.24)-u*7
            v=(.64+.19*np.sin(u*np.pi))*(1-.27*u)
            add(xx,yy,zz,np.stack((v,.83*v,.63*v),axis=-1),v,.72-.29*u,np.tile([-.2,.32,-1],(len(u),1)))
    xyz=np.vstack(cloud); c=np.vstack(colors); v=np.concatenate(values); s=np.concatenate(sizes)
    # The head sits slightly off centre within its whiskers. Fit the actual subject, not the plate.
    low,high=xyz.min(0),xyz.max(0)
    xyz=(xyz-(low+high)*.5)*(2.75/max((high-low)[:2]));xyz[:,1:]*=-1
    n=min(15000,len(s)); weights=.43+.57*np.sqrt(v)
    pick=rng.choice(len(s),n,replace=False,p=weights/weights.sum())
    xyz,c,v,s=xyz[pick],c[pick],v[pick],s[pick]
    dtype=np.dtype([('xyz','<i2',(3,)),('colour','u1',(3,)),('normal','u1',(2,)),('size','u1')])
    data=np.empty(n,dtype);data['xyz']=np.rint(xyz*12000).astype(np.int16)
    data['colour']=np.rint(c*255).astype(np.uint8);normals=np.vstack(normals)[pick]
    unit=normals/np.sum(np.abs(normals),axis=1,keepdims=True)
    octa=unit[:,:2].copy(); rev=unit[:,2]<0
    octa[rev]=(1-np.abs(octa[rev,::-1]))*np.where(octa[rev]<0,-1,1)
    data['normal']=np.rint((octa*.5+.5)*255).astype(np.uint8)
    data['size']=np.rint(s*130).astype(np.uint8)
    return data
def write(root,out):
    stream=BytesIO();stream.write(b'MRG1');stream.write(struct.pack('<I',len(PARTS)))
    for name in PARTS:
        model=bake(name,root/(name+'.bytes'))
        tag=name.encode('ascii')
        stream.write(struct.pack('B',len(tag))+tag+struct.pack('<I',len(model))+model.tobytes())
    out.write_bytes(stream.getvalue())
if __name__=='__main__':
    import argparse
    default_root=Path(__file__).resolve().parents[1]/'Assets/_Project/Art/UpperProjection/Resources'
    cli=argparse.ArgumentParser();cli.add_argument('--resources',type=Path,default=default_root)
    cli.add_argument('--output',type=Path);args=cli.parse_args()
    write(args.resources/'ThoughtGrains',args.output or args.resources/'MarketMemoryReliefs.bytes')
