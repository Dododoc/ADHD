from PIL import Image, ImageFilter
import numpy as np


def sculpt_shell(image, mask, u, v, rng):
    """Infer front and rear relief using local silhouette thickness.
    The rolling disc erosion field preserves holes between disconnected props.
    """
    h,w=image.height,image.width
    thumbnail=(max(32,round(208*w/max(h,w))),max(32,round(208*h/max(h,w))))
    lum=image.convert('L').resize(thumbnail,Image.Resampling.BOX)
    field=np.asarray(lum.filter(ImageFilter.MaxFilter(3)))>8
    if not np.isscalar(mask):
        local=Image.fromarray(np.uint8(mask*255)).resize(thumbnail,Image.Resampling.BOX)
        field &= np.asarray(local)>32
    binary=Image.fromarray(field.astype(np.uint8)*255)
    binary=binary.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
    distance=np.zeros(field.shape,dtype=float)
    for _ in range(22):
        distance+=np.asarray(binary)/255
        binary=binary.filter(ImageFilter.MinFilter(3))
    distance=Image.fromarray(distance.astype('float32')).resize((w,h),Image.Resampling.BILINEAR)
    inside=np.clip(np.asarray(distance)[v,u]/18,0,1)
    shell=np.sqrt(inside*(2-inside))
    # Opaque-facing samples dominate; fewer low-lit grains describe the reverse.
    rear=rng.random(len(u))<.21
    signed=np.where(rear,.82,-1)*shell
    shade=np.where(rear,.57,1.0)*(.86+.14*shell)
    return signed,1-np.sqrt(inside),shade


def bowed_figure(img):
    # Cut the back-facing figure directly from the supplied artwork, including hood and shoes.
    from PIL import ImageDraw
    outline=[(47,254),(44,217),(49,176),(56,145),(68,109),(81,88),(96,76),(108,69),
             (138,71),(141,51),(148,36),(167,25),(186,24),(202,33),(213,50),(215,67),
             (210,86),(201,95),(223,103),(241,111),(255,112),(270,122),(278,136),
             (276,150),(265,155),(277,197),(295,242),(288,255),(279,263),(286,268),
             (297,272),(307,284),(328,293),(337,300),(331,309),(306,312),(270,306),
             (239,300),(208,298),(186,294),(153,297),(111,292),(82,287),(61,274)]
    mask=Image.new('L',img.size)
    ImageDraw.Draw(mask).polygon([((250+x)*img.width/1672,(435+y)*img.height/941) for x,y in outline],fill=255)
    return Image.composite(img,Image.new('RGB',img.size),mask).crop(mask.getbbox())
