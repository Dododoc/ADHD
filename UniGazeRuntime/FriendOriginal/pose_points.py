"""Experimental per-viewer pose geometry. The unmodified eye gate runs separately."""
import numpy as np

PNP=[36,39,42,45,31,35]
# No eyelid or lip points in the face transform. Never synthesize a gaze.
RIGID=[0,1,2,3,4,12,13,14,15,16,17,19,21,22,24,26,27,28,29,30,33]+PNP

def align(a,b):
    # Complex multiplication is an orientation-preserving similarity transform.
    a=a[:,0]+1j*a[:,1]
    b=b[:,0]+1j*b[:,1]
    indices=np.array(RIGID)
    for _ in range(2):
        x,y=a[indices],b[indices]
        den=np.vdot(x-x.mean(),x-x.mean()).real
        if den<1.e-6 or len(indices)<12:return None
        scale=np.vdot(x-x.mean(),y-y.mean())/den
        projected=(a-x.mean())*scale+y.mean()
        e=abs(projected[indices]-y)
        indices=indices[e<=max(.5,2.5*np.median(e))]
    if not .9<=abs(scale)<=1.1 or abs(np.angle(scale))>.15:return None
    return np.column_stack([projected.real,projected.imag])

class PosePoints:
    def __init__(self):
        self.reset()
    def reset(self):
        self.state=None
        self.time=None
        self.track=None
    def read(self,points,stamp,track,good):
        if not good or points is None or track is None or not np.isfinite(stamp):
            self.reset()
            return None
        a=np.asarray(points,dtype=float)
        if a.shape!=(68,2) or not np.isfinite(a).all():
            self.reset()
            return None
        span=np.linalg.norm(a[45]-a[36])
        if span<12:
            self.reset()
            return a[PNP].copy()
        z=a.copy()
        if self.state is not None and self.track==track and 0<stamp-self.time<=.25:
            if np.linalg.norm(a[30]-self.state[30])<.24*span:
                predicted=align(self.state,a)
                if predicted is not None:
                    # Recent geometry has no authority over a large real movement.
                    delta=np.linalg.norm(predicted[RIGID]-a[RIGID],axis=1)/span
                    change=max(np.median(delta),np.median(delta[-6:]))
                    trust=np.clip((.038-change)/.023,0.,1.)*np.exp(-(stamp-self.time)/.18)
                    if np.max(delta[-6:])<.075:
                        z=a+(predicted-a)*trust
        self.state,self.time,self.track=z,float(stamp),track
        return z[PNP].copy()
