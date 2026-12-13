"""Compose independent subjects, reference fragments and folded depth surfaces for UpperProjection."""
from pathlib import Path
import struct
from thought_actions import action_rig
from thought_sampling import camping_list, coverage_weights, draw_pixels
from thought_point_models import calendar, noodle_lift
from thought_relief import sculpt_shell, bowed_figure

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# Hero center (top-left UV), width and depth; then reference guide, center, width, depth.
# The nearer supporting prop passes first; the main subject remains readable in the midground.
LAYOUT = {
    'Feline': ((.33,.53,.48,10.5), [(3,.81,.79,.31,7.1),(4,.74,.34,.28,15),(2,.51,.69,.13,18)]),
    'Bricks': ((.48,.60,.40,11.2), [(0,.28,.44,.39,14),(3,.71,.24,.22,18),(1,.12,.73,.30,7)]),
    'Tent': ((.30,.64,.46,10), [(1,.74,.80,.27,7),(4,.77,.39,.29,14),(3,.52,.43,.16,21)]),
    'Ramen': ((.59,.60,.46,10), [(1,.22,.48,.23,14),(2,.17,.83,.32,7)]),
    'Memo': ((.65,.59,.43,10), [(0,.20,.58,.31,8),(2,.45,.32,.18,18)]),
    'Calendar': ((.32,.51,.36,10), [(0,.74,.61,.35,14),(2,.63,.24,.25,18),(1,.14,.81,.20,7)]),
    'Music': ((.34,.65,.46,10), [(1,.73,.48,.35,14),(2,.83,.83,.23,7)]),
    'Table': ((.59,.58,.49,10), [(1,.17,.70,.28,7),(2,.36,.39,.18,17)]),
    'Phone': ((.33,.53,.38,10), [(1,.77,.73,.27,7),(2,.68,.31,.20,15)]),
    'Meat': ((.61,.64,.48,10), [(2,.26,.36,.29,17),(1,.15,.76,.32,7)]),
    'Fire': ((.44,.62,.39,10), [(1,.18,.45,.30,15),(2,.81,.67,.31,7.6)]),
    'Smoke': ((.62,.46,.38,11), [(1,.18,.73,.31,7),(0,.38,.68,.18,15)]),
    'Sale': ((.35,.62,.41,10.5), [(2,.76,.31,.33,15),(0,.81,.76,.29,7)]),
    'Solitude': ((.34,.56,.37,10), [(1,.85,.45,.21,14)]),
    'Family': ((.63,.56,.50,10.8), [(0,.16,.71,.32,7.3),(1,.37,.67,.20,16)]),
}

def hanwoo_grains(source):
    """Sample the open lines of the Hanwoo drawing into the exhibition's XYZ space."""
    rng = np.random.default_rng(91017)
    luminance = np.asarray(source, dtype=np.float32)[:, :, :3] @ [.27, .62, .11] / 255.
    y, x = np.nonzero(luminance > .11)
    light = luminance[y, x]
    # Retain one sample per small cell on the actual wall. Dense contours should
    # read as broken lines rather than a continuous, brightly lit surface.
    w = x.max() - x.min()
    u = (x - (x.min() + x.max()) * .5) / w
    v = (y - (y.min() + y.max()) * .5) / w
    cells = np.floor(u * 452) + 1024 * np.floor(v * 452)
    order = np.argsort(-light * rng.uniform(.6, 1, len(x)))
    chosen = order[np.unique(cells[order], return_index=True)[1]]
    u, v, light = u[chosen], v[chosen], light[chosen]
    n = len(u)
    # Shoulder, flank, cheek and the far pair of legs sit on different planes.
    flank = np.maximum(0, 1-((u+.085)/.295)**2-((v+.074)/.151)**2)
    cheek = np.maximum(0, 1-((u-.377)/.094)**2-((v+.102)/.118)**2)
    far = (v>.047) & (((u>-.30)&(u<-.21)) | ((u>.044)&(u<.10)))
    z = 15.5 - .86*np.sqrt(flank) - .42*np.sqrt(cheek) + .62*far + rng.normal(0,.10,n)
    scatter = rng.normal(0, .0015, (2, n)) * (1 + 5*rng.random(n)**7)
    strength = (.24 + .53*light) * rng.uniform(.58, 1.06, n)
    return (.284 + .294*u + scatter[0], .362 + (.294*v + scatter[1])*16/9, z,
            strength[:,None]*[1.,.84,.68], .35+.34*light, .58+.37*light, 128, 15.5)


def compose(name, reference, hero, guides, origin):
    if name in ('Ramen','Sale'):
        return supplied_scene(name,hero.with_name(name+'Reference.png'),hero.parent)
    rng = np.random.default_rng(317 + sum(map(ord,name)))
    records = []
    def emit(x,y,z,rgb,radius,edge,tag=128,rest_depth=0):
        visible=(x>=0)&(x<=1)&(y>=0)&(y<=1)
        def quant(v,n):
            return np.uint32(np.rint(np.clip(v,0,1)*n))
        packed=np.zeros((len(x),4),dtype='<u4')
        packed[:,0]=quant(x,65535)|(quant(1-y,65535)<<16)
        c=quant(rgb,255)
        packed[:,1]=c[:,0]|(c[:,1]<<8)|(c[:,2]<<16)|(quant(radius,255)<<24)
        packed[:,2]=(quant((z-4)/48,65535)<<8)|(quant(edge,255)<<24)|quant(rest_depth/48,255)
        packed[:,3]=tag
        records.append(packed[visible])

    def sample(img,mask,placement,count,is_hero=False,exposure=1.0):
        im=np.asarray(img,dtype=float)/255
        h,w=im.shape[:2]
        lum=im @ [.27,.62,.11]
        blur=np.asarray(img.convert('L').filter(ImageFilter.GaussianBlur(2)),dtype=float)/255
        ridge=np.maximum(0,lum-blur)
        weights=mask*(np.maximum(0,lum-.024)**1.4+2.6*ridge**1.14)
        indices=np.flatnonzero(weights>.001)
        if not len(indices): raise ValueError('Empty subject in '+name)
        probs=weights.flat[indices]
        # Sampling within a source texel gives independent XYZ grains even on thin details.
        ink=None
        if is_hero and name in ('Memo','Calendar'):
            yy,xx=np.mgrid[:h,:w]
            if name=='Calendar':
                face=((xx/w-.5)/.234)**2+((yy/h-.575)/.233)**2<1
            else:
                face=(xx/w>.42)&(xx/w<.70)&(yy/h>.22)&(yy/h<.67)
            ink=face*np.clip((blur-lum-.035)*3.6,0,1)
        if name=='Meat':
            chosen=rng.choice(indices,count,p=probs/probs.sum())
        else:
            density=coverage_weights(lum,blur)
            if ink is not None:
                density+=2.9*ink
            chosen=draw_pixels(rng,mask*density,count)
        y,x=np.divmod(chosen,w)
        ys,xs=np.divmod(indices,w)
        xmin,xmax=np.percentile(xs,[.15,99.85])
        ymin,ymax=np.percentile(ys,[.15,99.85])
        u=(x+rng.random(count)-(xmin+xmax)/2)/max(1,xmax-xmin)
        v=(y+rng.random(count)-(ymin+ymax)/2)/max(1,ymax-ymin)
        cx,cy,width,depth=placement
        height=width*(ymax-ymin)/max(1,xmax-xmin)*16/9
        if height>.82:
            width*=.82/height
            height=.82
        contour=np.clip(ridge[y,x]*3.6,0,1)
        relief=(.18*u+.22*v+.40*(u*u+v*v)-.29*blur[y,x])
        z=depth+relief*(1.4 if is_hero else .85)
        shell, rim, shade = sculpt_shell(img,mask,x,y,rng)
        thickness=min(1.38,depth*width*.34)
        z+=shell*thickness
        contour=np.clip(.82*rim+.18*contour,0,1)
        rgb=im[y,x]**.86*shade[:,None]
        if is_hero:
            # Map the photographed material onto the ink range of the reference stipple.
            rgb*=.57/max(.16,np.percentile(rgb.max(axis=1),86))
        else: rgb*=1.18
        if ink is not None:
            stroke=ink[y,x,None]
            rgb=rgb*(1-.50*face[y,x,None])*(1-stroke)+stroke*np.array([.96,.84,.73])
        r=np.clip(.33+lum[y,x]*.47+rng.uniform(-.10,.10,count),.19,.88)
        tag=128
        if is_hero:
            tag=(hero_weights(name,x/w,y/h) if name=='Feline' else
                 action_rig(name,x/w,y/h,width*w/max(1,xmax-xmin),height*h/max(1,ymax-ymin)))
        if name=='Solitude' and is_hero:
            # The nape and shoulders settle forward; the seated hips stay anchored.
            bend=np.clip((.54-y/h)/.43,0,1)
            tag=np.uint32(143)|(np.uint32(np.rint(2048+145*bend))<<8)|(np.uint32(np.rint(2048-330*bend))<<20)
        emit(cx+u*width,cy+v*height,z,rgb*exposure,r,contour,tag,depth)

    img=Image.open(reference).convert('RGB').resize((1400,788),Image.Resampling.LANCZOS)
    primary,props=LAYOUT[name]
    if name=='Solitude':
        hero_img=bowed_figure(img)
    else:
        with Image.open(hero) as source:
            hero_img=source.convert('RGB')
        if name=='Phone':
            hero_img.thumbnail((960,960),Image.Resampling.LANCZOS)
        else:
            hero_img=hero_img.resize((840,840),Image.Resampling.LANCZOS)
    sample(hero_img,1,primary,57000,True)
    if name=='Calendar':
        for part in calendar(rng,hero.with_name('DeskCalendar.png'),hero.with_name('DeskCalendarNext.png')):
            emit(*part)
    if name=='Meat':
        with Image.open(hero.with_name('Hanwoo.png')) as cow_image:
            emit(*hanwoo_grains(cow_image))
    inserts={('Tent',4):'CampChair',('Bricks',0):'BrickCastle',('Bricks',3):'BrickPlane'}
    for guide,cx,cy,width,z in props:
        if (name in ('Memo','Calendar') and guide==0) or (name=='Meat' and guide==2):
            continue
        insert=inserts.get((name,guide))
        if insert:
            with Image.open(hero.with_name(insert+'.png')) as photo:
                photo=photo.convert('RGB')
                photo.thumbnail((1000,900),Image.Resampling.LANCZOS)
                if insert=='BrickCastle':
                    cx,cy,width=.196,.37,.247
                sample(photo,1,(cx,cy,width*.92,z),26500,exposure=.66)
            continue
        polygon=guides[guide][2]
        mask=Image.new('L',img.size)
        ImageDraw.Draw(mask).polygon([(u*img.width,v*img.height) for u,v in polygon],fill=255)
        alpha=np.asarray(mask.filter(ImageFilter.GaussianBlur(3.2)),dtype=float)/255
        sample(img,alpha**2,(cx,cy,width,z),18500)
    # A small piece of the reference horizon occupies the far end of the central sightline.
    gy,gx=np.mgrid[0:img.height,0:img.width]
    dist=((gx/img.width-origin[0])/.17)**2+((gy/img.height-origin[1])/.17)**2
    sample(img,np.maximum(0,1-dist)**2,(.50,.50,.24,38),13500)

    # Retain the reference's distant shelves, tree lines and ground textures in a
    # continuous envelope around the newly placed subjects. Leave holes for props
    # already extracted so a silhouette never appears twice in the same space.
    mask=Image.new('L',img.size,255)
    draw=ImageDraw.Draw(mask)
    for _,_,polygon in guides:
        draw.polygon([(u*img.width,v*img.height) for u,v in polygon],fill=0)
    if name=='Memo':
        draw.rectangle((0,.29*img.height,.405*img.width,img.height),fill=0)
        draw.rectangle((.43*img.width,.54*img.height,.86*img.width,img.height),fill=0)
    if name=='Solitude':
        draw.polygon([(u*img.width,v*img.height) for u,v in
                      [(.17,.79),(.172,.64),(.204,.536),(.236,.534),(.244,.486),(.265,.485),
                       (.279,.518),(.276,.558),(.316,.586),(.313,.631),(.327,.726),(.345,.768),
                       (.355,.799),(.317,.802),(.20,.795)]],fill=0)
    environment=np.asarray(mask.filter(ImageFilter.GaussianBlur(11)),dtype=float)/255
    backing=np.asarray(img,dtype=float)/255
    luminance=backing @ [.27,.62,.11]
    importance=environment**3*np.maximum(0,luminance-.035)**1.38
    indices=rng.choice(importance.size,67000,p=importance.ravel()/importance.sum())
    yy,xx=np.divmod(indices,img.width)
    u=(xx+rng.random(len(xx)))/img.width-origin[0]
    v=(yy+rng.random(len(xx)))/img.height-origin[1]
    radial=np.sqrt((1.4*u)**2+v*v)
    spread=.91+.42*radial
    bx=.5+spread*u+.027*np.sin(7*v)*radial
    by=.5+spread*v+.043*np.sin(9*u+v)*radial
    z=39-22*np.minimum(1,radial)+2.1*np.sin(4*u+3*v)
    rgb=backing[yy,xx]**.84*.93
    emit(bx,by,z,rgb,.39+.18*np.minimum(1,luminance[yy,xx]),.32)
    # Three open, folded sheets bracket the sightline. Crossings have real depth,
    # while paired grain rows describe the curvature on the darker side of each fold.
    phase=rng.uniform(-1,1)
    for sheet,(a,b) in enumerate([(-.72,.49),(.67,.44),(.13,-.73)]):
        n=32000 if sheet<2 else 23000
        s=rng.random(n)
        lane=rng.integers(0,84,n)
        v=(lane+rng.normal(0,.22,n))/84-.5
        span=.012+1.45*s**1.23
        wave=np.sin(s*5.6+phase+sheet*1.5)
        x=.5+span*(a+.34*v+.16*wave)+.35*span*v*np.cos(sheet+.5)
        y=.5+span*(b+.74*v+.28*np.sin(6.1*s+sheet+v*2.6+phase)+.043*np.sin(14*s+5*v+phase))
        z=45-39*s**.72+2.6*v+1.1*wave
        crest=(.5+.5*np.cos(9*v+4*s+sheet))**3
        edge_fade=np.maximum(0,1-(2*v)**4)
        grain_band=(.45+.55*np.cos(lane*.89)**4)
        light=(.13+.37*crest)*edge_fade*grain_band*rng.uniform(.52,1.08,n)
        rgb=light[:,None]*np.array([1,.79,.61])
        emit(x,y,z,rgb,.27+.17*crest,.32+.48*crest)
    cloud=np.concatenate(records)
    rng.shuffle(cloud)
    return b'GRN3'+struct.pack('<HH',32768,32768)+cloud.tobytes()

def hero_weights(name,x,y):
    # The generated plate shows the shoulder at (.45,.50), with the paw touching
    # the feather at (.79,.32). Skin the complete connected limb with a soft shoulder.
    along=np.clip((x-.44)/.34,0,1)
    axis=.505-.55*(x-.44)
    arm=np.clip(1-(np.abs(y-axis)-.045)/.047,0,1)*along**1.45
    feather=(x>.793)&(y<.37)
    weight=np.where(feather,np.clip(y/.33,0,1),arm)
    role=np.where(feather,2,1)
    return np.uint32(128+role) | (np.uint32(np.rint(weight*255))<<8)


def supplied_scene(name, reference, elements):
    """Place the supplied artwork at rest in its original framing; encode per-prop depth and action."""
    rng=np.random.default_rng(601+sum(map(ord,name)))
    im=Image.open(reference).convert('RGB').resize((1680,945),Image.Resampling.LANCZOS)
    color=np.asarray(im,dtype=float)/255
    lum=color @ [.27,.62,.11]
    smooth=np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(2.4)),dtype=float)/255
    ridge=np.maximum(0,lum-smooth)
    weights=coverage_weights(lum,smooth)
    budget=243000
    if name=='Sale':
        # Exclude the old foreground notebook and pen in their original camera projection.
        keep=Image.new('L',im.size,255)
        outline=[(.003,.39),(.041,.348),(.216,.423),(.269,.594),(.287,.59),(.389,.863),
                 (.374,.882),(.356,.858),(.169,.955),(.132,.921),(.081,.747),(.055,.661),(.015,.505)]
        ImageDraw.Draw(keep).polygon([(x*im.width,y*im.height) for x,y in outline],fill=0)
        weights*=np.asarray(keep)/255
        budget-=35000
    index=draw_pixels(rng,weights,budget)
    iy,ix=np.divmod(index,im.width)
    x=(ix+rng.random(len(ix)))/im.width
    y=(iy+rng.random(len(iy)))/im.height
    z=37-22*np.minimum(1,np.hypot(1.34*(x-.5),y-.46)) - 5*np.maximum(0,y-.5)
    role=np.full(len(x),128,dtype=np.uint32)
    def prop(vertices,depth):
        mask=Image.new('L',im.size)
        ImageDraw.Draw(mask).polygon([(u*im.width,v*im.height) for u,v in vertices],fill=255)
        inside=np.asarray(mask)[iy,ix]>0
        bx,by=x[inside],y[inside]
        ux=(bx-.5*(bx.min()+bx.max()))/(.5*np.ptp(bx))
        uy=(by-.5*(by.min()+by.max()))/(.5*np.ptp(by))
        thickness=np.sqrt(np.maximum(0,1-ux*ux))*np.sqrt(np.maximum(0,1-uy*uy))
        side=np.where(rng.random(len(bx))<.18,.65,-1)
        z[inside]=depth+side*thickness*.90+.24*(by-.5)-.14*lum[iy[inside],ix[inside]]
        return inside
    if name=='Ramen':
        prop([(.33,.64),(.35,.59),(.42,.55),(.53,.54),(.62,.56),(.665,.64),(.64,.73),(.59,.86),(.55,.92),(.44,.92),(.38,.83)],10)
        prop([(.20,.54),(.28,.52),(.325,.57),(.315,.67),(.29,.69),(.29,.72),(.21,.72)],13)
    else:
        cart=prop([(.43,.58),(.565,.535),(.57,.49),(.646,.49),(.65,.52),(.621,.55),(.592,.72),(.595,.81),(.443,.84),(.44,.78)],10.4)
        role[cart]=146
        prop([(.624,.824),(.65,.648),(.856,.68),(.83,.893)],11.5)
        prop([(.73,.662),(.768,.348),(.975,.303),(.922,.797),(.853,.799),(.865,.676)],13)
    def pack(x,y,z,rgb,radius,edge,tag):
        def q(v,n): return np.uint32(np.rint(np.clip(v,0,1)*n))
        c=q(rgb,255)
        return np.column_stack([q(x,65535)|(q(1-y,65535)<<16),c[:,0]|(c[:,1]<<8)|(c[:,2]<<16)|(q(radius,255)<<24),
            (q((z-4)/48,65535)<<8)|(q(edge,255)<<24),tag]).astype('<u4')
    # The source highlights are more saturated than the installed point palette.
    rgb=color[iy,ix]**.85
    rgb*=.64/max(.12,np.percentile(rgb.max(axis=1),90))
    grains=pack(x,y,z,rgb,.33+.46*lum[iy,ix],np.clip(3.4*ridge[iy,ix],0,1),role)
    if name=='Sale':
        grains=np.concatenate([grains,pack(*camping_list(rng,elements/'SaleList.png'))])
    if name=='Ramen':
        pieces=[pack(*part) for part in noodle_lift(rng,elements/'Ramen.png')]
        grains=np.concatenate([grains,*pieces])
    rng.shuffle(grains)
    return b'GRN3'+struct.pack('<HH',32768,32768)+grains.tobytes()
