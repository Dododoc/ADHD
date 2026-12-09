"""Source-pixel sampling for faint ink, textured surfaces and the shopping-list insert."""
import numpy as np
from PIL import Image, ImageFilter


def coverage_weights(lum, local):
    # A shadow is eligible only where the reference itself carries signal.
    # Sublinear midtone response reserves points for unlit fabric, fur and paper.
    body=np.maximum(0,lum-.009)**.92
    detail=np.minimum(.38,np.abs(lum-local))
    return np.where(lum>.014,.72*body+1.45*detail,0)


def draw_pixels(rng,weights,count):
    flat=weights.ravel()
    ids=np.flatnonzero(flat>.0004)
    if not ids.size:
        raise ValueError("No source pixels inside the object mask")
    density=flat[ids]
    chosen=rng.choice(ids,min(count,len(ids)),replace=False,p=density/density.sum())
    if len(chosen)<count:
        # A narrow hook may contain fewer distinct pixels than its point budget.
        extra=rng.choice(ids,count-len(chosen),p=density/density.sum())
        chosen=np.concatenate((chosen,extra))
    return chosen


def camping_list(rng,source):
    image=Image.open(source).convert('RGB')
    image.thumbnail((1000,1200),Image.Resampling.LANCZOS)
    rgb=np.asarray(image,dtype=float)/255
    h,w=rgb.shape[:2]
    y,x=np.indices((h,w),dtype=float)
    x/=w; y/=h
    lum=rgb @ [.27,.62,.11]
    local=np.asarray(image.convert('L').filter(ImageFilter.GaussianBlur(3)),dtype=float)/255
    # Ink is dark in the photograph. Map actual strokes to light grains on a dimmer page.
    writing=(x>(.168+.15*y))&(x<.68)&(y>.149)&(y<.824)
    near_paper=np.asarray(image.convert('L').filter(ImageFilter.MaxFilter(17)))>135
    ink=writing*near_paper*np.clip((.46-lum)/.23,0,1)
    metal=np.maximum(np.clip((x-(.685+.20*(y-.1)))/.035,0,1),np.clip((.094+.15*y-x)/.034,0,1))
    weights=coverage_weights(lum,local)*(.22+.77*metal)+ink*.90
    iy,ix=np.divmod(draw_pixels(rng,weights,53000),w)
    u=(ix+rng.random(len(ix)))/w; v=(iy+rng.random(len(iy)))/h
    scribble=ink[iy,ix]
    metal=metal[iy,ix]
    base=rgb[iy,ix]**.79
    base*=(.26+.52*metal)[:,None]
    color=base*(1-scribble[:,None])+scribble[:,None]*np.array([.93,.81,.68])
    # Registration of ink to the page is important; reserve the thicker relief for metal.
    depth=13.3+.45*(.5-v)-.26*(u-.5)-metal*(.06+.13*lum[iy,ix])
    width=.263
    return (.236+(u-.5)*width,.649+(v-.5)*width*h/w*16/9,depth,color,
            .28+.21*lum[iy,ix]+.07*scribble,np.clip(.22+2.4*np.abs(local[iy,ix]-lum[iy,ix]),0,1),np.full(len(u),128,dtype=np.uint32))
