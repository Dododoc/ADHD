"""Editor-only, no image retention. The original worker owns all live decisions."""
import copy
from importlib.util import module_from_spec,spec_from_file_location
import math
import os
import time
import cv2
import numpy as np
from pose_points import PosePoints,PNP

class InputPair:
    def __init__(self,base,runtime):
        spec=spec_from_file_location('_eyepair_landmarks',runtime/'landmark_precision.py')
        native=module_from_spec(spec)
        spec.loader.exec_module(native)
        self.detect=native.detect
        # Only network weights and detectors are shared. reset() constructs
        # independent map, calibration geometry, and eyelid hysteresis state.
        self.model=copy.copy(base)
        self.pose=PosePoints()
        self.reset()

    def reset(self):
        self.model.reset()
        self.pose.reset()
        self.previous=None
        self.stamp=None
        self.shape=None
        self.box=None

    def with_boxes(self,fa,rgb):
        # FAN normally performs this detection inside get_landmarks_from_image.
        # Keep the identical field, scale, and boxes for the control.
        self.box=None
        boxes=fa.face_detector.detect_from_image(rgb.copy())
        if len(boxes)==1:self.box=np.array(boxes[0][:4],float)
        class GivenBoxes:
            def get_landmarks(self,image):
                return fa.get_landmarks_from_image(image,detected_faces=boxes)
        return GivenBoxes()

    def native_landmarks(self,fa,bgr,ratio):
        if self.box is None:return None
        box=self.box/ratio
        if box.shape!=(4,) or not np.isfinite(box).all():return None
        # Use the development decoder on the actual pixel grid in this
        # single-threaded worker, then restore its environment even on error.
        before=os.environ.get('UNIGAZE_COMPARE_PEAKS')
        try:
            os.environ['UNIGAZE_COMPARE_PEAKS']='1'
            lm,_=self.detect(fa,cv2.cvtColor(bgr,cv2.COLOR_BGR2RGB),boxes=[box])
        finally:
            if before is None:os.environ.pop('UNIGAZE_COMPARE_PEAKS',None)
            else:os.environ['UNIGAZE_COMPARE_PEAKS']=before
        return lm

    def pose_input(self,local,offset,good):
        v=self.pose.read(local+offset,self.stamp,1,good)
        return local[PNP] if v is None else v-offset

    def measure(self,frame,request,original):
        begin=time.perf_counter()
        try:
            result=self._read(frame,request,original)
            if result['pairReason']!='ok':self.pose.reset()
        except Exception as e:
            self.pose.reset()
            result={'pairReason':'error-'+type(e).__name__}
        result['pairMs']=round((time.perf_counter()-begin)*1000,3)
        return result

    def _read(self,frame,request,original):
        stamp=request.get('pairCaptureTime')
        if not isinstance(stamp,(float,int)) or not math.isfinite(stamp) or stamp<0:
            return {'pairReason':'missing-time'}
        if original.get('diagnostics',{}).get('faceCount')!=1:
            return {'pairReason':'need-one-face'}
        seq=request['id']
        if self.previous!=seq-1 or self.shape!=frame.shape:self.pose.reset()
        self.previous,self.stamp,self.shape=seq,float(stamp),frame.shape
        sample=self.model.infer(frame,shadow=self)
        details=sample['diagnostics']
        out={'pairReason':sample['reason']}
        for key,vals in [('pairEar',details.get('ear')),('pairHead',details.get('normalizedHeadAngles'))]:
            if vals is not None and len(vals)==2 and np.isfinite(vals).all():
                out[key]=list(map(float,vals))
        if sample['valid']:
            q=sample.get('measuredAngles')
            if q is None or len(q)!=2 or not np.isfinite(q).all():
                out['pairReason']='bad-angle'
            else:
                out['pairAngles']=list(map(float,q))
        return out
