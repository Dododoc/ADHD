"""Experimental, frozen per-eye EAR profile. Never changes the baseline gate."""
import numpy as np

class PersonalEyeGate:
    def __init__(self):
        self.profile=None
        self.closed=True

    def fit(self, samples):
        if self.profile is not None:raise ValueError('Eye profile already frozen')
        groups=[]
        for point in range(9):
            a=np.asarray([s['ear'] for s in samples if s.get('point')==point],dtype=float)
            if a.ndim!=2 or a.shape[1]!=2:raise ValueError('Need eye samples at all nine targets')
            a=a[np.isfinite(a).all(axis=1)&(a>.03).all(axis=1)&(a<.6).all(axis=1)]
            if len(a)<6:raise ValueError('Insufficient eye profile samples')
            groups.append(np.median(a,axis=0))
        # Equal target weighting; no evaluation observations or screen errors.
        reference=np.median(groups,axis=0)
        if (reference<.19).any() or (reference>.4).any():raise ValueError('Unreliable open-eye reference')
        close=np.clip(reference*.75,.16,.20)
        reopen=np.minimum(close+.015,.22)
        self.profile={'version':'personal-ear-shadow-v1','reference':reference.tolist(),
                      'close':close.tolist(),'reopen':reopen.tolist(),'frozen':True,
                      'source':'nine calibration target medians; no evaluation data'}
        self.closed=True
        return self.profile

    def reset_tracking(self):self.closed=True

    def fit_labeled(self,samples):
        if self.profile is not None:raise ValueError('Eye profile already frozen')
        train={};check={}
        for label in ['open-center','open-down','closed']:
            a=np.asarray([s['ear'] for s in samples if s.get('label')==label],float)
            if a.ndim!=2 or a.shape[1]!=2 or len(a)<18 or not np.isfinite(a).all() or (a<0).any() or (a>.6).any():raise ValueError('Insufficient labeled eye samples')
            # Temporal holdout is a sanity check, not independent blink validation.
            split=int(len(a)*.7);train[label]=a[:split];check[label]=a[split:]
        low=np.minimum(np.quantile(train['open-center'],.1,axis=0),np.quantile(train['open-down'],.1,axis=0))
        high=np.quantile(train['closed'],.9,axis=0)
        if (low-high<.025).any():raise ValueError('Open and closed eyes are not clearly separated')
        close=np.clip((low+high)/2,.08,.22);reopen=close+np.minimum(.01,(low-high)/4)
        if (close<=high+.005).any() or (reopen>=low).any():raise ValueError('No reliable bounded threshold')
        scores={label:float(np.mean((a>=reopen).all(axis=1))) for label,a in check.items() if label!='closed'}
        scores['closedRejected']=float(np.mean((check['closed']<close).any(axis=1)))
        if min(scores.values())<.9:raise ValueError('Labeled eye holdout check failed')
        self.profile={'version':'labeled-ear-v1','close':close.tolist(),'reopen':reopen.tolist(),
            'frozen':True,'source':'instructed-open-center-open-down-closed','eligibleForInteraction':True,
            'holdoutChecks':scores,'scope':'Instructed labels, not independently annotated blink ground truth'}
        self.closed=True
        return self.profile

    def evaluate(self, ears):
        if self.profile is None:return None
        a=np.asarray(ears,dtype=float)
        if a.shape!=(2,) or not np.isfinite(a).all():
            self.closed=True
            return False
        threshold=self.profile['reopen'] if self.closed else self.profile['close']
        self.closed=bool((a<np.asarray(threshold)).any())
        return not self.closed
