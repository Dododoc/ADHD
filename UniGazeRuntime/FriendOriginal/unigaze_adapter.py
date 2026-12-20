"""Local research adapter. No camera capture, image persistence, or network inference."""
from pathlib import Path
import os, sys, time
ROOT=Path(__file__).resolve().parent.parent
os.environ.setdefault('HF_HOME',str(ROOT/'.cache/huggingface'))
os.environ.setdefault('TORCH_HOME',str(ROOT/'.cache/torch'))
sys.path[:0]=[str(ROOT/'vendor/UniGaze/unigaze_easy/src'),str(ROOT/'vendor/UniGaze/unigaze')]
import numpy as np
from calibration_geometry import representative,CameraGeometry
from landmark_precision import detect
from personal_eye_gate import PersonalEyeGate

class ScreenMap:
    """Fixed alpha; point-balanced training only; no validation labels accepted."""
    def __init__(self,aggregation='mean',minimum_samples=6):
        if aggregation not in ('mean','trimmed'):raise ValueError('Invalid aggregation')
        self.samples={};self.frozen=False;self.aggregation=aggregation;self.minimum_samples=minimum_samples
    def collect(self,point,features,target):
        if self.frozen: raise ValueError('Calibration frozen')
        if not isinstance(point,int) or not 0<=point<9: raise ValueError('Invalid calibration target')
        x=np.asarray(features,dtype=float);y=np.asarray(target,dtype=float)
        if x.shape!=(5,) or y.shape!=(2,) or not np.isfinite(x).all() or not np.isfinite(y).all(): raise ValueError('Invalid data')
        group=self.samples.setdefault(point,[])
        if group and not np.allclose(group[0][1],y):raise ValueError('Target changed')
        if len(group)<30:group.append((x,y))
        return len(self.samples)
    def fit(self):
        if self.frozen: raise ValueError('Already frozen')
        if len(self.samples)!=9:raise ValueError('Need 9 calibration locations')
        insufficient=[i for i in range(9) if len(self.samples[i])<self.minimum_samples]
        if insufficient:raise ValueError(f'Insufficient calibration samples at targets {insufficient}; need {self.minimum_samples} per target')
        centers=np.array([np.median([s[0] for s in self.samples[i]],axis=0) for i in range(9)])
        scales=np.maximum(centers.std(0),[.01,.01,.005,.005,.00005])
        reps=[representative([s[0] for s in self.samples[i]],self.aggregation,scales) for i in range(9)]
        x=np.array([item[0] for item in reps])
        y=np.array([self.samples[i][0][1] for i in range(9)])
        self.mean=x.mean(0);self.scale=np.maximum(x.std(0),[.01,.01,.005,.005,.00005])
        z=np.column_stack([np.ones(9),(x-self.mean)/self.scale]);pen=np.eye(6)*.1;pen[0,0]=0
        self.weights=np.linalg.solve(z.T@z+pen,z.T@y);self.frozen=True
        return {'frozen':True,'mean':self.mean.tolist(),'scale':self.scale.tolist(),'weights':self.weights.tolist(),'countByTarget':[len(self.samples[i]) for i in range(9)],'retainedByTarget':[len(item[1]) for item in reps],'aggregation':self.aggregation,'ridgeAlpha':.1}
    def predict(self,x):
        return (np.r_[1,(np.asarray(x)-self.mean)/self.scale]@self.weights).tolist() if self.frozen else None

class AngleScreenMap(ScreenMap):
    """Fixed two-angle hypothesis, identical training groups and alpha."""
    def __init__(self,minimum_samples=6):super().__init__('mean',minimum_samples)
    def fit(self):
        result=super().fit()
        x=np.array([np.mean([s[0] for s in self.samples[i]],axis=0) for i in range(9)])
        y=np.array([self.samples[i][0][1] for i in range(9)])
        z=np.column_stack([np.ones(9),(x[:,:2]-self.mean[:2])/self.scale[:2]])
        penalty=np.diag([0.,.1,.1])
        self.weights=np.zeros((6,2));self.weights[:3]=np.linalg.solve(z.T@z+penalty,z.T@y)
        result.update(weights=self.weights.tolist(),featureMode='camera-gaze-angles-only')
        return result

class UniGazeAdapter:
    def __init__(self):
        import torch,cv2,face_alignment
        from unigaze.models.mae_gaze import MAE_Gaze
        self.torch=torch;self.cv2=cv2
        self.device='cuda' if torch.cuda.is_available() else 'cpu'
        torch.set_num_threads(4)
        weight=ROOT/'models/unigaze_b16_joint.safetensors'
        if not weight.exists():raise FileNotFoundError('Run prepare_unigaze.py first')
        self.model=MAE_Gaze(model_type='vit_b_16',custom_pretrained_path=None)
        self.model.load_unigaze_weights(str(weight));self.model.to(self.device).eval()
        self.fa=face_alignment.FaceAlignment(face_alignment.LandmarksType.TWO_D,flip_input=False,device=self.device,compile=False)
        self.face_model=np.loadtxt(ROOT/'vendor/UniGaze/unigaze/data/face_model.txt')
        self.screen=ScreenMap()
        self.angle_screen=None
        self.camera=json_camera()
        self.geometry=CameraGeometry()
        self.landmark_mode='subpixel'
        self.eye_gate=PersonalEyeGate()
    def reset(self,geometry='legacy-crop',aggregation='mean',landmark_mode='subpixel'):
        if landmark_mode not in ('subpixel','legacy-integer'):raise ValueError('Invalid landmark mode')
        self.landmark_mode=landmark_mode
        self.eye_gate=PersonalEyeGate()
        self.geometry=CameraGeometry(geometry);self.screen=ScreenMap(aggregation)
        self.angle_screen=None
        return {'ready':True,'device':self.device,'intrinsicsMeasured':bool(self.camera),'geometryMode':geometry,'aggregation':aggregation,'adapterVersion':'unigaze-mapping-shadow-v6','landmarkMode':landmark_mode,'earThreshold':.2,'personalEyeGate':'shadow-only','angleMapping':'shadow-only'}
    def infer(self,bgr,*,shadow=None,share=None):
        from gazelib.gaze.normalize import estimateHeadPose,normalize
        from gazelib.label_transform import get_face_center_by_nose
        from gazelib.gaze.gaze_utils import pitchyaw_to_vector,vector_to_pitchyaw
        cv2=self.cv2;torch=self.torch;t=time.perf_counter()
        h,w=bgr.shape[:2];ratio=min(1,640/w)
        diagnostics={'imageSize':[w,h],'earThreshold':.2,'geometryMode':self.geometry.mode,'landmarkMode':self.landmark_mode}
        def reject(reason):
            self.eye_gate.reset_tracking()
            return {'valid':False,'reason':reason,'raw':None,'candidate':{'valid':False,'raw':None,'reason':reason} if self.eye_gate.profile else None,'diagnostics':diagnostics,'durations':{'total':1000*(time.perf_counter()-t)}}
        if shadow is None:
            small=cv2.resize(bgr,None,fx=ratio,fy=ratio)
            rgb=cv2.cvtColor(small,cv2.COLOR_BGR2RGB)
            detector=self.fa if share is None else share.with_boxes(self.fa,rgb)
            landmarks,legacy=detect(detector,rgb,self.landmark_mode)
        else:
            landmarks=shadow.native_landmarks(self.fa,bgr,ratio)
            ratio=1.
            legacy=None
        diagnostics['faceCount']=0 if landmarks is None else len(landmarks)
        if landmarks is None or len(landmarks)!=1:return reject('need-one-face')
        lm=landmarks[0].astype(float)/ratio
        if lm.shape!=(68,2) or not np.isfinite(lm).all():return reject('invalid-landmarks')
        def ear(ids,points=lm):
            a=points[ids];return float((np.linalg.norm(a[1]-a[5])+np.linalg.norm(a[2]-a[4]))/(2*np.linalg.norm(a[0]-a[3])+1e-8))
        ears=[ear(list(range(36,42))),ear(list(range(42,48)))]
        diagnostics['ear']=ears
        if os.environ.get('UNIGAZE_FRIEND_METRICS')=='1':
            # Scalar measurements only. Do not modify the frame or landmark path.
            eyes=lm[36:48].reshape(2,6,2)
            centers=eyes.mean(axis=1)
            diagnostics['faceInFrame']=[*map(float,centers.mean(axis=0)/[w,h]),
                                        float(np.linalg.norm(centers[1]-centers[0])/w)]
            levels=[]
            for eye,mid in zip(eyes,centers):
                span=float(np.linalg.norm(eye[0]-eye[3]))
                half=span*np.array([.54,.28])
                left,top=np.maximum(0,np.floor(mid-half).astype(int))
                right,bottom=np.minimum([w,h],np.ceil(mid+half).astype(int))
                if left>=right or top>=bottom: break
                patch=cv2.cvtColor(bgr[top:bottom,left:right],cv2.COLOR_BGR2GRAY)
                levels.append(int(np.median(patch)))
            if len(levels)==2: diagnostics['eyeLight']=levels
        diagnostics['earGateRejected']=min(ears)<.2
        candidate_open=self.eye_gate.evaluate(ears)
        diagnostics['personalEarAccepted']=candidate_open
        if legacy is not None and len(legacy)==1:
            old=legacy[0].astype(float)/ratio
            diagnostics['legacyIntegerEar']=[ear(list(range(36,42)),old),ear(list(range(42,48)),old)]
            diagnostics['legacyIntegerEarGateRejected']=min(diagnostics['legacyIntegerEar'])<.2
        # Match upstream face crop geometry. Keep BGR until the single RGB model conversion.
        lo=lm.min(0);hi=lm.max(0);center=(hi+lo)/2;size=hi-lo
        x0,y0=np.maximum(0,(center-size).astype(int));x1,y1=np.minimum([w,h],(center+size).astype(int))
        crop=bgr[y0:y1,x0:x1];local=lm-[x0,y0];ch,cw=crop.shape[:2]
        diagnostics['cropBox']=list(map(int,[x0,y0,x1,y1]))
        if min(ch,cw)<32:return reject('face-too-small')
        if self.camera:
            K=np.array(self.camera['matrix'],float).copy();sx=w/self.camera['width'];sy=h/self.camera['height'];K[0]*=sx;K[1]*=sy;K[0,2]-=x0;K[1,2]-=y0
            distortion=np.asarray(self.camera.get('distortion',[0]*5),float)
            # Undistort image AND landmark coordinates before normalization.
            crop=cv2.undistort(crop,K,distortion)
            local=cv2.undistortPoints(local.reshape(-1,1,2),K,distortion,P=K).reshape(-1,2)
            intrinsics='measured-camera.json'
        else:
            K=self.geometry.matrix(w,h,[x0,y0,x1,y1])
            intrinsics='upstream-approximate-focal-4x-crop-width' if self.geometry.mode=='legacy-crop' else 'fixed-full-frame-approximate-not-measured'
        diagnostics['intrinsics']=intrinsics
        diagnostics['cameraMatrixCrop']=K.tolist()
        diagnostics['principalPointFullFrame']=[float(K[0,2]+x0),float(K[1,2]+y0)]
        pts=self.face_model[[20,23,26,29,15,19]].reshape(6,1,3)
        pose_input=local[[36,39,42,45,31,35]]
        if shadow is not None:
            # Only the head fit uses filtered corners. EAR uses this frame alone.
            pose_input=shadow.pose_input(local,np.array([x0,y0]),not diagnostics['earGateRejected'])
        hr,ht=estimateHeadPose(pose_input.reshape(6,1,2),pts,K,np.zeros(5))
        if not np.isfinite(hr).all() or not np.isfinite(ht).all():return reject('invalid-pose')
        head=cv2.Rodrigues(hr)[0];origin,_=get_face_center_by_nose(head,ht,self.face_model)
        diagnostics['headRotationVector']=hr.reshape(3).tolist()
        diagnostics['origin']=origin.reshape(3).tolist()
        if not np.isfinite(origin).all() or origin[2,0]<=0:return reject('invalid-pose')
        projected,_=cv2.projectPoints(pts,hr,ht,K,np.zeros(5))
        diagnostics['poseReprojectionRmsPx']=float(np.sqrt(np.mean(np.sum((projected.reshape(6,2)-local[[36,39,42,45,31,35]])**2,axis=1))))
        # Keep diagnostic geometry even when EAR rejects; do not infer/emit a gaze for closed eyes.
        if diagnostics['earGateRejected'] and not candidate_open:return reject('eyes-closed')
        normalized,R,hR,_,_,_=normalize(crop,local,960,600,(224,224),origin,hr,ht,K)
        head_angles=[float(np.arcsin(np.clip(hR[1,2],-1,1))),float(np.arctan2(hR[0,2],hR[2,2]))]
        diagnostics['normalizedHeadAngles']=head_angles
        if np.linalg.norm(head_angles)>np.deg2rad(80):return reject('extreme-pose')
        rgb=cv2.cvtColor(normalized,cv2.COLOR_BGR2RGB).astype(np.float32)/255
        rgb=(rgb-[.485,.456,.406])/[.229,.224,.225]
        tensor=torch.from_numpy(rgb.transpose(2,0,1).copy()).float().unsqueeze(0).to(self.device)
        with torch.inference_mode():p=self.model(tensor)['pred_gaze'][0].cpu().numpy()
        gaze=R.T@pitchyaw_to_vector(p.reshape(1,2)).reshape(3,1)
        gaze/=np.linalg.norm(gaze);angles=vector_to_pitchyaw(gaze.reshape(1,3)).reshape(2)
        o=origin.reshape(3);features=[*angles,o[0]/o[2],o[1]/o[2],1/o[2]]
        if not np.isfinite(features).all():return reject('nonfinite')
        baseline_open=not diagnostics['earGateRejected']
        raw=self.screen.predict(features)
        candidate=None if candidate_open is None else {'valid':candidate_open,'raw':raw if candidate_open else None,'reason':'ok' if candidate_open else 'eyes-closed'}
        angle_raw=self.angle_screen.predict(features) if self.angle_screen else None
        mapping=None if angle_raw is None else {'valid':baseline_open,'raw':angle_raw if baseline_open else None}
        combined=None if angle_raw is None or candidate_open is None else {'valid':candidate_open,'raw':angle_raw if candidate_open else None}
        return {'measuredAngles':list(map(float,angles)),'valid':baseline_open,'reason':'ok' if baseline_open else 'eyes-closed','raw':raw if baseline_open else None,'candidate':candidate,'mappingCandidate':mapping,'combinedCandidate':combined,'features':list(map(float,features)) if baseline_open else None,'head':head_angles,'origin':o.tolist(),'gazeVector':gaze.reshape(3).tolist(),'intrinsics':intrinsics,'diagnostics':diagnostics,'durations':{'total':1000*(time.perf_counter()-t)}}

def json_camera():
    import json
    p=ROOT/'camera.json'
    return json.loads(p.read_text()) if p.exists() else None
