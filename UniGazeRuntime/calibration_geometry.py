"""Testable geometry/aggregation candidates. No participant evaluation labels."""
import numpy as np

def representative(samples,method='mean',scales=None):
    a=np.asarray(samples,float)
    if a.ndim!=2 or not len(a) or not np.isfinite(a).all():raise ValueError('Invalid representative samples')
    if method=='mean' or len(a)<8:return a.mean(0),list(range(len(a)))
    if method!='trimmed':raise ValueError('Unknown aggregation')
    # Common train-only feature scales; joint row rejection preserves feature relationships.
    scales=np.asarray(scales,float)
    if scales.shape!=(a.shape[1],) or not np.isfinite(scales).all() or np.any(scales<=0):raise ValueError('Invalid scales')
    distance=np.linalg.norm((a-np.median(a,axis=0))/scales,axis=1)
    keep=np.argsort(distance,kind='stable')[:len(a)-int(len(a)*.2)]
    return a[keep].mean(0),keep.tolist()

class CameraGeometry:
    def __init__(self,mode='legacy-crop'):
        if mode not in ('legacy-crop','fixed-frame'):raise ValueError('Unknown geometry mode')
        self.mode=mode;self.focal_ratio=None
    def matrix(self,w,h,box):
        x0,y0,x1,y1=map(float,box);cw=x1-x0;ch=y1-y0
        if min(w,h,cw,ch)<=0:raise ValueError('Invalid image/crop geometry')
        if self.mode=='legacy-crop':
            return np.array([[cw*4,0,cw/2],[0,cw*4,ch/2],[0,0,1]],float)
        if self.focal_ratio is None:self.focal_ratio=4*cw/w
        focal=self.focal_ratio*w
        # Full-frame camera is fixed within a session; cropping translates principal point only.
        return np.array([[focal,0,w/2-x0],[0,focal,h/2-y0],[0,0,1]],float)
