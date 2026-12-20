"""Single-seat tracking for a FlowFinal visit. No cross-session identity database."""
from pathlib import Path
import json
import math
import os
import sys

# Unity starts the worker with its model root as the working directory.
ROOT = Path.cwd()
sys.path.insert(0, str(ROOT))
from visitor_track import VisitorTrack


class Seat:
    """Acquire during the ring. Never replace an acquired seat with a new winner."""
    def __init__(self):
        self.ring = VisitorTrack()
        self.state = 'pending'
        self.selected = -1
        self.faces = 0
        self.returning = 0
        self.last = None
        self.reference = None
        self.recent_view = None
        self.angles = []
        self.candidate = None
        # Read once per visit. Neither a recalibration nor a new entrant moves
        # the acquisition anchor. The normal exhibition keeps the fixed seat.
        self.follow = os.environ.get('FLOW_SEAT_FOLLOW') == '1'
        self.continuous = 0
        self.resume_enabled = self.follow and os.environ.get('FLOW_SEAT_RETURN') == '1'
        self.resume_pose = None
        self.resume_check = None
        self.set_calibrated(False)

    def set_calibrated(self, ready):
        # The wider depth check is never used to acquire a visitor or fit the map.
        self.depth_enabled = self.resume_enabled and ready
        self.depth_check = self.depth_seen = self.depth_view = None
        self.depth_verified = False

    @staticmethod
    def appearance(rgb, box):
        # A small, contrast-normalized patch guards against a bystander taking
        # the seat during a gap. The reference lives only in this worker.
        import cv2
        import numpy as np
        h, w = rgb.shape[:2]
        l,t,r,b = (round(float(v)) for v in box[:4])
        crop = rgb[max(0,t):min(h,b),max(0,l):min(w,r)]
        if min(crop.shape[:2]) < 12:
            return None
        g = cv2.cvtColor(cv2.resize(crop,(24,24),interpolation=cv2.INTER_AREA),cv2.COLOR_RGB2GRAY)
        g = cv2.GaussianBlur(g,(5,5),1.1).astype(np.float32)
        g -= g.mean()
        return g / max(float(np.linalg.norm(g)), 1.)

    def drop(self, state):
        self.returning=0
        self.continuous=0
        self.candidate=None
        self.state=state
        self.selected=-1
        return None

    def agrees(self, image, ref):
        # Detector rectangles move relative to the eyes with head pitch.
        # Allow a small translation of the interior, not a different seat.
        import cv2
        core=(slice(3,-3),slice(2,-2))
        aligned=cv2.matchTemplate(image,ref[core],cv2.TM_CCOEFF_NORMED)
        return max(float((image*ref).sum()),float(aligned.max()))

    def can_follow(self, box, gap):
        # Permit small successive steps, never a search of the whole frame.
        # Going beyond the original scale requires a separate verified return.
        limit = 1.85 if self.depth_verified else 1.6
        return (self.follow and self.state=='locked'
                and 0<gap<=self.ring.MAX_STEP and self.continuous>=2
                and box[4] is not None and box[4]>=.90
                and self.ring._near(box,self.ring.previous,.24,1.18)
                and all(1/limit<=box[k]/self.ring.anchor[k]<=limit for k in (2,3))
                and all(box[k+2]*.5<=box[k]<=1-box[k+2]*.5 for k in (0,1)))

    @staticmethod
    def distant_background(candidate, previous, other):
        # A background detection must be well separated and less than half
        # the size on BOTH axes in BOTH frames. Never accept a peer-sized
        # visitor or a crossing through the recent foreground extent.
        for ref in (previous,candidate):
            if (other[2] >= .5*ref[2] or other[3] >= .5*ref[3]
                    or abs(other[0]-ref[0]) < ref[2]+.5*other[2]):
                return False
        return True

    def select(self, boxes, rgb, now):
        index = self._select_with_return(boxes,rgb,now)
        if not self.depth_enabled:
            return index
        ring = self.ring
        if index is not None:
            self.depth_check = None
            # Keep the corroborated frontal view through a *continuous* turn.
            # A lone weak profile or a gap cannot refresh the deadline.
            if self.faces!=1:
                self.depth_seen = self.depth_view = None
            elif self.continuous>=2 and self.agrees(self.recent_view,self.reference)>=.90:
                self.depth_seen,self.depth_view = now,self.recent_view
            elif self.depth_seen is not None and now-self.depth_seen>1.8:
                self.depth_seen = self.depth_view = None
            elif (self.depth_view is not None and self.continuous>=3
                    and self.agrees(self.recent_view,self.reference)>=.78
                    and self.agrees(self.recent_view,self.depth_view)>=.78):
                self.depth_seen = now
            if all(1/1.6<=ring.previous[k]/ring.anchor[k]<=1.6 for k in (2,3)):
                self.depth_verified = False
            return index
        self.depth_verified = False
        if self.depth_seen is None:
            return None
        if (now-self.depth_seen>1.8 or self.faces>1
                or self.state not in ('missing','uncertain','recovering')):
            self.depth_seen = self.depth_check = self.depth_view = None
            return None
        if not self.faces:
            self.depth_check = None
            return None
        # A turn followed by sitting closer/farther can strand the original
        # local follower. Check only one bounded seat, never a new winner.
        item = ring._box(boxes[0],rgb.shape[1],rgb.shape[0])
        if (item is None or item[4] is None or item[4]<.94
                or not ring._near(item,ring.previous,.75,1.85)
                or not ring._near(item,ring.anchor,2.15,1.85)
                or not all(item[k+2]*.5<=item[k]<=1-item[k+2]*.5 for k in (0,1))):
            self.depth_check = None
            return None
        if ring._near(item,ring.anchor,1.2,1.6):
            # Leave the ordinary in-seat acceptance policy entirely unchanged.
            self.depth_check = None
            return None
        patch = self.appearance(rgb,boxes[0])
        if (patch is None or patch[3:-3,2:-2].std()<1.e-4
                or self.agrees(patch,self.reference)<.86
                or self.agrees(patch,self.depth_view)<.89):
            self.depth_check = None
            return None
        # Only independently matching observations extend the visibility
        # window. Never count gaps, use pending frames for gaze, or move the
        # ring anchor. Compare with the first frame to reject creeping drift.
        self.depth_seen = now
        if self.depth_check is not None:
            count,start,last,first,view = self.depth_check
            if (0<now-last<=ring.MAX_STEP and ring._near(item,first,.11,1.12)
                    and self.agrees(patch,view)>=.94):
                count += 1
            else:
                self.depth_check = None
        if self.depth_check is None:
            count,start,first,view = 1,now,item,patch
        if count<7 or now-start<.42:
            self.depth_check = (count,start,now,first,view)
            self.state = 'recovering'
            return None
        self.depth_check = self.resume_check = self.resume_pose = None
        self.depth_verified = True
        self.returning = 0
        self.candidate = None
        ring.previous = item
        self.recent_view = patch
        self.continuous = 3
        self.state = 'locked'
        self.selected = 0
        return 0

    def _select_with_return(self, boxes, rgb, now):
        gap = now-self.last if self.last is not None else 0
        index = self._select(boxes,rgb,now)
        if not self.resume_enabled:
            return index
        ring = self.ring
        # Remember only the last verified *single* off-axis view. Neither a
        # tentative detection nor a missing frame extends the return window.
        if index is not None:
            item = ring.previous
            self.resume_pose = self.resume_check = None
            if (self.faces==1 and self.continuous>=2 and not ring._near(item,ring.anchor,1.2,1.6)
                    and self.agrees(self.recent_view,self.reference)>=.78):
                self.resume_pose = (now,item,self.recent_view)
            return index
        if self.resume_pose is None:
            return None
        at,prior,view = self.resume_pose
        if (now-at>1.8 or self.faces>1 or self.state not in ('missing','uncertain')):
            self.resume_pose = self.resume_check = None
            return None
        if not self.faces:
            self.resume_check = None
            return None
        item = ring._box(boxes[0],rgb.shape[1],rgb.shape[0])
        if (item is None or item[4] is None or item[4]<.93
                or ring._near(item,ring.anchor,1.2,1.6)
                or not ring._near(item,prior,.22,1.20)
                or not all(1/1.6<=item[k]/ring.anchor[k]<=1.6 for k in (2,3))
                or not all(item[k+2]*.5<=item[k]<=1-item[k+2]*.5 for k in (0,1))):
            self.resume_pose = self.resume_check = None
            return None
        patch = self.appearance(rgb,boxes[0])
        if (patch is None or patch[3:-3,2:-2].std()<1.e-4 or
                self.agrees(patch,self.reference)<.80 or self.agrees(patch,view)<.91):
            # A turned face may still be here, but it cannot supply a sample.
            self.resume_check = None
            return None
        count = 1
        if self.resume_check is not None:
            streak,box,prev = self.resume_check
            if gap<=ring.MAX_STEP and ring._near(item,box,.12,1.12) and self.agrees(patch,prev)>=.94:
                count = streak+1
        if count<4:
            self.resume_check = (count,item,patch)
            self.state = 'recovering'
            return None
        # This frame alone reaches the landmark decoder. No cached coordinates.
        self.resume_check = self.resume_pose = None
        ring.previous = item
        self.recent_view = patch
        self.continuous = 3
        self.state = 'locked'
        self.selected = 0
        return 0

    def _select(self, boxes, rgb, now):
        self.selected=-1
        self.faces=len(boxes)
        if not math.isfinite(now) or now<0 or (self.last is not None and now<=self.last):
            return self.drop('stale')
        gap=now-self.last if self.last is not None else 0
        self.last=now
        height,width=rgb.shape[:2]
        ring=self.ring
        if not ring.locked:
            ring.begin(now,'ring')
            i=ring.select(boxes,width,height)
            if not ring.locked or i is None:
                return self.drop(ring.record['state'])
            self.reference=self.appearance(rgb,boxes[i])
            # matchTemplate returns a perfect correlation for a constant
            # template. A flat or clipped interior cannot own the moving seat.
            if self.reference is None or (self.follow and
                    self.reference[3:-3,2:-2].std()<1.e-4):
                self.ring=VisitorTrack()
                return self.drop('invalid-box')
            self.recent_view=self.reference
        else:
            # Sample-free flight and scene-load intervals are not proof of
            # departure. Require agreement again before accepting gaze.
            quiet_gap=self.state=='locked' and .5<gap<=3.
            if gap>.5:
                self.drop('gap')
            boxes_n=[ring._box(b,width,height) for b in boxes]
            if any(b is None or min(b[2:4])<=0 for b in boxes_n):
                return self.drop('invalid-box')
            returning=self.state!='locked'
            matches=[]
            for j,b in enumerate(boxes_n):
                if not ring._near(b,ring.anchor,1.2,1.6) and not self.can_follow(b,gap):
                    continue
                if returning or ring._near(b,ring.previous,.32,1.25):
                    matches.append(j)
            if len(matches)!=1:
                return self.drop('ambiguous' if matches else 'missing')
            i=matches[0]
            item=boxes_n[i]
            if any(j!=i and ring._overlap(item,b) for j,b in enumerate(boxes_n)):
                return self.drop('occluded')
            outside=not ring._near(item,ring.anchor,1.2,1.6)
            if self.follow and outside and any(j!=i and not self.distant_background(
                    item,ring.previous,b) for j,b in enumerate(boxes_n)):
                return self.drop('ambiguous')
            signature=self.appearance(rgb,boxes[i])
            if signature is None:
                return self.drop('invalid-box')
            match=self.agrees(signature,self.reference)
            near=ring._near(item,ring.previous,.5,1.3) or ring._near(item,ring.anchor,.5,1.3)
            # Retain the last visible head angle as well as the fixed ring
            # reference. Never learn from uncertain frames or bystanders.
            previous=self.agrees(signature,self.recent_view)
            if self.follow:
                # An off-seat observation must be part of an unbroken chain
                # *and* agree with the fixed ring reference. A miss or an
                # ambiguous pair ends the chain and restores fixed-seat search.
                strong=(not returning and gap<=ring.MAX_STEP and previous>=.93
                        and ring._near(item,ring.previous,.24,1.18))
                if (signature[3:-3,2:-2].std()<1.e-4 or (outside and not strong)
                        or (returning and not ring._near(ring.previous,ring.anchor,1.2,1.6)
                            and match<.70)):
                    return self.drop('uncertain')
                self.continuous=min(3,self.continuous+1) if strong else 0
            continuity=near and (previous>=.83 or (match<.70 and
                any(self.agrees(signature,a)>=.86 for a in self.angles)))
            if match < .40 or (returning and match<.70 and not continuity):
                return self.drop('uncertain')
            # No observations during a known short gap is different from a
            # missed/ambiguous detection. Only bridge a nearly identical view.
            same=quiet_gap and previous>=.90 and match>=.70 and ring._near(item,ring.previous,.16,1.16)
            if returning and not same:
                if self.candidate is None or not ring._near(item,self.candidate,.20,1.18):
                    self.candidate=item
                    self.returning=0
                self.returning+=1
                if self.returning<(3 if near else 5):
                    self.state='recovering'
                    return None
            ring.previous=item
            if match>=.70 or continuity:
                self.recent_view=signature
            if match>=.70 and not returning and all(self.agrees(signature,a)<.90 for a in self.angles):
                self.angles=(self.angles+[signature])[-4:]
        self.selected=i
        self.state='locked'
        return i


def dim_eye_probe(rgb, landmarks):
    """Shadow only. Compare the same two ROIs at fixed intensities.
    Each group: raw L,R, detector-adjusted L,R. -1 means unavailable.
    No altered pixels are passed to inference or written to disk.
    """
    import cv2
    import numpy as np
    from camera_exposure import detector_frame
    if landmarks is None or len(landmarks)!=1:
        return None
    points=np.asarray(landmarks[0])
    if points.shape!=(68,2) or not np.isfinite(points).all():
        return None
    bgr=cv2.cvtColor(rgb,cv2.COLOR_RGB2BGR)
    h,w=bgr.shape[:2]
    boxes=[]
    for eye in points[36:48].reshape(2,6,2):
        middle=eye.mean(axis=0)
        extent=np.linalg.norm(eye[0]-eye[3])*np.array([.54,.28])
        x,y=np.maximum(0,np.floor(middle-extent).astype(int))
        xx,yy=np.minimum([w,h],np.ceil(middle+extent).astype(int))
        if xx-x<3 or yy-y<2:
            return None
        boxes.append((x,y,xx,yy))
    def measure(view):
        if view is None:
            return [-1,-1]
        return [int(np.median(cv2.cvtColor(view[y:yy,x:xx],cv2.COLOR_BGR2GRAY)))
                for x,y,xx,yy in boxes]
    metrics=[]
    for percent in (100,75,50,35,25):
        dim=bgr if percent==100 else cv2.convertScaleAbs(bgr,alpha=percent/100.)
        metrics.extend(measure(dim))
        metrics.extend(measure(detector_frame(dim)))
    return metrics


class SingleFace:
    """Keep the archived detector, RGB resolution and subpixel FAN decoder."""
    def __init__(self, original):
        self.original=original
        self.seat=Seat()
        self.now=0.
        self.dim_enabled=self.seat.resume_enabled and os.environ.get("FLOW_DIM_CHECK")=="1"
        self.next_dim=0.
        self.dim=None

    def get_landmarks(self,rgb):
        self.dim=None
        boxes=self.original.face_detector.detect_from_image(rgb.copy())
        index=self.seat.select(boxes,rgb,self.now)
        if index is None:
            return None
        result=self.original.get_landmarks_from_image(rgb,detected_faces=[boxes[index]])
        if self.dim_enabled and self.now>=self.next_dim and self.seat.state=='locked':
            self.next_dim=self.now+1.
            try:
                self.dim=dim_eye_probe(rgb,result)
            except Exception as error:
                self.dim_enabled=False
                print('dimEyeV1 unavailable:',type(error).__name__,file=sys.stderr,flush=True)
        return result


def run(archive,protocol):
    if archive not in ('FriendOriginal','FlowFinalOriginal'):
        raise ValueError('Unknown FlowFinal backend')
    sys.path.insert(0,str(ROOT/archive))
    from unity_worker import UnityGazeWorker
    worker=UnityGazeWorker()
    selector=None
    for line in sys.stdin.buffer:
        request=json.loads(line)
        op=request.get('op')
        if op=='frame' and selector is not None:
            selector.now=float(request['visitorTime'])
            selector.dim=None
        response,stop=worker.reply(line)
        if op=='init' and response['ok'] and selector is None:
            # Install after model warmup, so setup imagery can never own the track.
            selector=SingleFace(worker.model.fa)
            worker.model.fa=selector
        if op in ('fit','reset') and selector is not None:
            selector.seat.set_calibrated(op=='fit' and response['ok'] and response['calibrated'])
        if op=='frame' and selector is not None:
            seat=selector.seat
            response.update(visitorState=seat.state, visitorSelected=seat.selected,
                            seatTracking=True, measuredFaces=seat.faces)
            if seat.state!='locked':
                response.update(valid=False, hasHead=False, probeAvailable=False, reason='visitor-'+seat.state)
            elif selector.dim is not None:
                response['dimEyeV1']=selector.dim
        protocol.write(json.dumps(response,allow_nan=False)+'\n')
        protocol.flush()
        if stop:
            break


if __name__=='__main__':
    with os.fdopen(os.dup(sys.stdout.fileno()),'w',encoding='utf-8') as stream:
        os.dup2(sys.stderr.fileno(),sys.stdout.fileno())
        run(sys.argv[1],stream)
