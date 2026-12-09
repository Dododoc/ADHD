"""Bake moving paper and noodle surfaces from the photographed source pixels.
Image coordinates are top-left; flight depths and hinge lengths are in scene units.
"""
import numpy as np
from PIL import Image, ImageFilter


def pack_joint(role, first, second):
    def channel(v):
        return np.uint32(np.rint(2048+2047*np.clip(v,-1,1)))
    return np.uint32(role) | channel(first)<<8 | channel(second)<<20


def photo_samples(rng, weights, count):
    eligible=np.flatnonzero(weights>.001)
    density=weights.ravel()[eligible]
    picked=rng.choice(eligible,count,replace=False,p=density/density.sum())
    return np.divmod(picked,weights.shape[1])


def noodle_lift(rng,source):
    im=Image.open(source).convert('RGB').resize((960,960),Image.Resampling.LANCZOS)
    rgb=np.asarray(im,dtype=float)/255
    y,x=np.mgrid[:960,:960]/960
    # Below the lip keep only the suspended curls, then taper them into the supplied Korean bowl.
    half=np.interp(y,[0,.41,.53,.593,1],[.11,.095,.080,.053,.053])
    keep=(y<.38)|((abs(x-.493)<half)&(y<.593))
    strength=np.maximum(0,rgb.max(axis=2)-.06)*keep
    iy,ix=photo_samples(rng,strength**.95,19500)
    u=(ix+rng.random(len(ix)))/960; v=(iy+rng.random(len(ix)))/960
    metal=(u>.593)|(v<.132)
    weight=np.where(metal,1,np.clip((.59-v)/.41,0,1))
    # The raised pose is the reference pose; tendrils remain anchored at the broth.
    tag=pack_joint(np.where(metal,149,150),weight,0)
    px=.494+(u-.486)*.39
    py=.647+(v-.59)*.52
    luminance=rgb[iy,ix] @ [.27,.62,.11]
    z=9.90-.20*np.sin(np.pi*np.clip((u-.40)/.20,0,1))-.08*luminance
    # Separate chopsticks have different depth at the free ends.
    z+=np.where(metal,.24*(u-.5)+.05*np.sign(v-(.34-.31*u)),0)
    ink=rgb[iy,ix]**.85
    ink=np.where(metal[:,None],ink*1.08,ink*.97)
    return [(px,py,z,ink,.40+.23*luminance,weight,tag)]


def calendar(rng,first,following):
    parts=[]
    for index,path in enumerate([first,following]):
        im=Image.open(path).convert('RGB').resize((900,900),Image.Resampling.LANCZOS)
        rgb=np.asarray(im,dtype=float)/255
        lum=rgb @ [.27,.62,.11]
        y,x=np.mgrid[:900,:900]/900
        ring=(((x-.313)/.024)**2+((y-.145)/.074)**2<1)|(((x-.684)/.025)**2+((y-.145)/.074)**2<1)
        sheet=(x>.162)&(x<.833)&(y>.125)&(y<.823)&~ring
        print_area=(x>.298)&(x<.70)&(y>.27)&(y<.742)
        letters=sheet&print_area&(lum<.46)
        paper=sheet&~letters
        fine=np.abs(lum-np.asarray(im.convert('L').filter(ImageFilter.GaussianBlur(2.3)))/255)
        perimeter=np.minimum.reduce([x-.162,.833-x,y-.125,.823-y])
        margin=np.exp(-np.maximum(0,perimeter)/.008)
        regions=[(paper,151+2*index,.036+.22*margin+fine*2,10500),
                 (letters,152+2*index,.36+1.3*(1-lum),5400)]
        if index==0: regions.append((~sheet,128,np.maximum(0,lum-.055)**1.15+1.7*fine,9500))
        for mask,role,weights,count in regions:
            iy,ix=photo_samples(rng,mask*weights,count)
            u=(ix+rng.random(count))/900; v=(iy+rng.random(count))/900
            px=.639+(u-.50)*.269;py=.515+(v-.50)*.475
            depth=12.45+.24*(v-.14)+.09*index
            if role==128: depth+=.16-.42*np.exp(-((v-.13)/.096)**2)
            bound=np.clip((v-.13)*.475*12.45/1.96/2.4,-1,1)
            tag=pack_joint(role,bound,u-.5)
            tex=rgb[iy,ix]; value=lum[iy,ix]
            if role in (152,154):
                # Translate the dark letterpress to well-separated light grains on black.
                tex=(.75+.38*(1-value))[:,None]*np.array([1,.84,.69])
            elif role in (151,153):
                tex=tex*(.25+.60*margin[iy,ix]+1.3*fine[iy,ix])[:,None]
            else: tex=tex**.72
            edge=np.clip(.33+.6*margin[iy,ix]+1.5*fine[iy,ix],0,1)
            parts.append((px,py,depth,tex,np.full(count,.51),edge,tag))
    return parts
