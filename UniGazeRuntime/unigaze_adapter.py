"""Local research adapter. No camera capture, image persistence, or network inference."""
from pathlib import Path
import os, sys, time
ROOT=Path(__file__).resolve().parent
os.environ.setdefault('HF_HOME',str(ROOT/'.cache/huggingface'))
os.environ.setdefault('TORCH_HOME',str(ROOT/'.cache/torch'))
sys.path[:0]=[str(ROOT/'vendor/UniGaze/unigaze_easy/src'),str(ROOT/'vendor/UniGaze/unigaze')]
import numpy as np
from calibration_geometry import representative,CameraGeometry
from landmark_precision import detect, ambient_face_landmarks
from personal_eye_gate import PersonalEyeGate
from camera_exposure import correct_face_light, detector_frame, eye_regions, match_dim_exposure


def exhibition_observation(features, gaze, head, face_model, model_points, observed, camera, primary_pose=None):
    """Keep the network's angles while estimating an optional ray in one camera frame."""
    import cv2
    from gazelib.gaze.normalize import estimateHeadPose
    from gazelib.gaze.gaze_utils import vector_to_pitchyaw
    from gazelib.label_transform import get_face_center_by_nose

    try:
        rvec, tvec = (primary_pose if primary_pose is not None
                      else estimateHeadPose(observed, model_points, camera, np.zeros(5)))
        if rvec is None or tvec is None or not np.isfinite([rvec, tvec]).all():
            return features
        rotation = cv2.Rodrigues(rvec)[0]
        depth = (model_points.reshape(-1, 3) @ rotation.T)[:, 2] + tvec[2, 0]
        if np.min(depth) <= 0:
            return features
        projected, _ = cv2.projectPoints(model_points, rvec, tvec, camera, np.zeros(5))
        delta = (projected - observed).reshape(-1, 2)
        rms = np.sqrt(np.mean(np.sum(delta * delta, axis=1)))
        eye_span = np.linalg.norm(observed[0] - observed[3])
        if not np.isfinite(rms) or eye_span < 8 or rms > max(2, .12 * eye_span):
            return features
        relative = rotation @ head.T
        # A disagreement this large for the same six landmarks makes the
        # coordinate transfer unreliable even if reprojection happens to fit.
        if (np.trace(relative) - 1) * .5 < .5:
            return features
        origin, _ = get_face_center_by_nose(rotation, tvec, face_model)
        x, y, z = origin.reshape(3)
        if not np.isfinite(origin).all() or z <= 0:
            return features
        direction = relative @ gaze.reshape(3, 1)
        stable_angles = vector_to_pitchyaw(direction.reshape(1, 3))[0]
        result = [*features[:2], x/z, y/z, 1/z, *stable_angles]
        return list(map(float, result)) if np.isfinite(result).all() else features
    except (cv2.error, ValueError, FloatingPointError, np.linalg.LinAlgError):
        return features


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
        center = np.median if getattr(self, 'robust_centers', False) else np.mean
        x=np.array([center([s[0] for s in self.samples[i]],axis=0) for i in range(9)])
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
        self.exhibition_geometry=None
        self.landmark_mode='subpixel'
        self.eye_gate=PersonalEyeGate()
        self.reference_eye_light=None
    def reset(self,geometry='legacy-crop',aggregation='mean',landmark_mode='subpixel',exhibition_pose=False):
        self.reference_eye_light = None
        if landmark_mode not in ('subpixel','legacy-integer'):raise ValueError('Invalid landmark mode')
        self.landmark_mode=landmark_mode
        self.eye_gate=PersonalEyeGate()
        self.geometry=CameraGeometry(geometry);self.screen=ScreenMap(aggregation)
        self.exhibition_geometry=CameraGeometry('fixed-frame') if exhibition_pose else None
        self.angle_screen=None
        return {'ready':True,'device':self.device,'intrinsicsMeasured':bool(self.camera),'geometryMode':geometry,'aggregation':aggregation,'adapterVersion':'unigaze-mapping-shadow-v6','landmarkMode':landmark_mode,'earThreshold':.2,'personalEyeGate':'shadow-only','angleMapping':'shadow-only'}
    def infer(self,bgr, *, natural_eye_calibration=False, ambient_landmarks=False, visitor=None):
        from gazelib.gaze.normalize import estimateHeadPose,normalize
        from gazelib.label_transform import get_face_center_by_nose
        from gazelib.gaze.gaze_utils import pitchyaw_to_vector,vector_to_pitchyaw
        cv2=self.cv2;torch=self.torch;t=time.perf_counter()
        h,w=bgr.shape[:2];ratio=min(1,640/w)
        diagnostics={'imageSize':[w,h],'earThreshold':.2,'geometryMode':self.geometry.mode,'landmarkMode':self.landmark_mode}
        def reject(reason):
            self.eye_gate.reset_tracking()
            return {'valid':False,'reason':reason,'raw':None,'candidate':{'valid':False,'raw':None,'reason':reason} if self.eye_gate.profile else None,'diagnostics':diagnostics,'durations':{'total':1000*(time.perf_counter()-t)}}
        small=cv2.resize(bgr,None,fx=ratio,fy=ratio)
        small=detector_frame(small)
        if small is None:return reject('camera-exposure')
        rgb_small=cv2.cvtColor(small,cv2.COLOR_BGR2RGB)
        # OpenVINO's exhibition laptop uses different, smaller detector/FAN graphs.
        # Keep its validated preprocessing until it can be checked on that hardware.
        if ambient_landmarks and os.environ.get('UNIGAZE_LAPTOP_MODE') != '1':
            landmarks,legacy,ratio,count=ambient_face_landmarks(
                self.fa,rgb_small,bgr,ratio,self.landmark_mode,visitor=visitor)
            diagnostics['faceCount']=count
        else:
            landmarks,legacy=detect(self.fa,rgb_small,self.landmark_mode)
            diagnostics['faceCount']=0 if landmarks is None else len(landmarks)
        diagnostics['landmarkMs']=1000*(time.perf_counter()-t)
        diagnostics['landmarkScale']=float(ratio)
        if landmarks is None or len(landmarks)!=1:
            return reject('invalid-landmarks' if diagnostics['faceCount']==1 else 'need-one-face')
        lm=landmarks[0].astype(float)/ratio
        if lm.shape!=(68,2) or not np.isfinite(lm).all():return reject('invalid-landmarks')
        # Full-frame eye midpoint and span are independent of the moving crop intrinsics.
        midpoint=(lm[36]+lm[45])*.5
        diagnostics['faceInFrame']=[float(midpoint[0]/w),float(midpoint[1]/h),
                                    float(np.linalg.norm(lm[36]-lm[45])/w)]
        eye_levels=(eye_regions(bgr,lm,diagnostics=diagnostics) if ambient_landmarks
                    else eye_regions(bgr,lm))
        if eye_levels is None:return reject('eye-exposure')
        diagnostics['eyeMedianLuma']=[int(value) for value in eye_levels[:,1]]
        diagnostics['eyeLumaSpan'] = (eye_levels[:, 2] - eye_levels[:, 0]).tolist()
        def ear(ids,points=lm):
            a=points[ids];return float((np.linalg.norm(a[1]-a[5])+np.linalg.norm(a[2]-a[4]))/(2*np.linalg.norm(a[0]-a[3])+1e-8))
        ears=[ear(list(range(36,42))),ear(list(range(42,48)))]
        diagnostics['ear']=ears
        diagnostics['earGateRejected']=min(ears)<.2
        candidate_open=self.eye_gate.evaluate(ears)
        # The labeled profile replaces the baseline for this visitor, including
        # the nine screen points. Geometry checks still apply to every frame.
        if self.eye_gate.profile and self.eye_gate.profile.get('eligibleForInteraction'):
            diagnostics['earGateRejected'] = not candidate_open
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
        observed=local[[36,39,42,45,31,35]].reshape(6,1,2)
        hr,ht=estimateHeadPose(observed,pts,K,np.zeros(5))
        if not np.isfinite(hr).all() or not np.isfinite(ht).all():return reject('invalid-pose')
        head=cv2.Rodrigues(hr)[0];origin,_=get_face_center_by_nose(head,ht,self.face_model)
        diagnostics['headRotationVector']=hr.reshape(3).tolist()
        diagnostics['origin']=origin.reshape(3).tolist()
        if not np.isfinite(origin).all() or origin[2,0]<=0:return reject('invalid-pose')
        projected,_=cv2.projectPoints(pts,hr,ht,K,np.zeros(5))
        diagnostics['poseReprojectionRmsPx']=float(np.sqrt(np.mean(np.sum((projected.reshape(6,2)-local[[36,39,42,45,31,35]])**2,axis=1))))
        # Only ordinary calibration targets may request a second look at plausible
        # narrow-open landmarks. They need to pass the full pose and network checks;
        # their features are private to calibration and never a live gaze decision.
        calibration_open = (natural_eye_calibration and not self.screen.frozen
                            and min(ears) >= .145 and max(ears) <= .55)
        if diagnostics['earGateRejected'] and not candidate_open and not calibration_open:
            return reject('eyes-closed')
        normalized,R,hR,_,warped,_=normalize(crop,local,960,600,(224,224),origin,hr,ht,K)
        head_angles=[float(np.arcsin(np.clip(hR[1,2],-1,1))),float(np.arctan2(hR[0,2],hR[2,2]))]
        diagnostics['normalizedHeadAngles']=head_angles
        if np.linalg.norm(head_angles)>np.deg2rad(80):return reject('extreme-pose')
        if ambient_landmarks and self.reference_eye_light is not None:
            normalized, eye_levels = match_dim_exposure(normalized, eye_levels, self.reference_eye_light)
        normalized=correct_face_light(normalized,warped,eye_levels)
        rgb=cv2.cvtColor(normalized,cv2.COLOR_BGR2RGB).astype(np.float32)/255
        rgb=(rgb-[.485,.456,.406])/[.229,.224,.225]
        tensor=torch.from_numpy(rgb.transpose(2,0,1).copy()).float().unsqueeze(0).to(self.device)
        network_started=time.perf_counter()
        with torch.inference_mode():p=self.model(tensor)['pred_gaze'][0].cpu().numpy()
        diagnostics['networkMs']=1000*(time.perf_counter()-network_started)
        gaze=R.T@pitchyaw_to_vector(p.reshape(1,2)).reshape(3,1)
        gaze/=np.linalg.norm(gaze);angles=vector_to_pitchyaw(gaze.reshape(1,3)).reshape(2)
        o=origin.reshape(3);features=[*angles,o[0]/o[2],o[1]/o[2],1/o[2]]
        if not np.isfinite(features).all():return reject('nonfinite')
        baseline_open=not diagnostics['earGateRejected']
        observation=None
        one_pass=getattr(self.screen,'one_pass_complete',False)
        if self.exhibition_geometry is not None and (natural_eye_calibration or one_pass):
            shared_camera = bool(self.camera) or self.geometry.mode == 'fixed-frame'
            fixed_K = K if shared_camera else self.exhibition_geometry.matrix(w,h,[x0,y0,x1,y1])
            observation=exhibition_observation(features,gaze,head,self.face_model,pts,observed,fixed_K,
                                               (hr,ht) if shared_camera else None)
        raw=self.screen.predict(observation if one_pass and observation is not None else features)
        candidate=None if candidate_open is None else {'valid':candidate_open,'raw':raw if candidate_open else None,'reason':'ok' if candidate_open else 'eyes-closed'}
        angle_raw=self.angle_screen.predict(features) if self.angle_screen else None
        mapping=None if angle_raw is None else {'valid':baseline_open,'raw':angle_raw if baseline_open else None}
        combined=None if angle_raw is None or candidate_open is None else {'valid':candidate_open,'raw':angle_raw if candidate_open else None}
        return {'valid':baseline_open,'reason':'ok' if baseline_open else 'eyes-closed','raw':raw if baseline_open else None,'candidate':candidate,'mappingCandidate':mapping,'combinedCandidate':combined,'features':list(map(float,features)) if baseline_open else None,'exhibitionFeatures':observation if baseline_open or calibration_open else None,'calibrationFeatures':list(map(float,features)) if calibration_open else None,'head':head_angles,'origin':o.tolist(),'gazeVector':gaze.reshape(3).tolist(),'intrinsics':intrinsics,'diagnostics':diagnostics,'durations':{'total':1000*(time.perf_counter()-t)}}

def json_camera():
    import json
    p=ROOT/'camera.json'
    return json.loads(p.read_text()) if p.exists() else None
