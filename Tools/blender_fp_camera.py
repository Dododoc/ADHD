"""1인칭 카메라를 사람 머리처럼 움직이는 규칙. BlenderMCP에서 exec(open(이 파일).read())로 불러 쓴다.

근거 (Docs/STORYBOARD_REVIEW.md 10장):
- 머리 회전의 속도 곡선은 종 모양(천천히 출발 → 가장 빠름 → 천천히 멈춤)이고, 큰 움직임 뒤에 작은 보정 움직임이 겹친다.
- 눈이 35도쯤까지 맡는다 → 작은 시선 이동에서는 머리(카메라)가 조금만 돈다.
- 걸을 때 머리는 약 2Hz로 위아래 2~9cm 움직이고, 그만큼 고개를 반대로 숙여 앞의 한 점을 계속 향한다.
- 1인칭 화면에서 빠르고 큰 카메라 움직임은 피한다.

쓰는 법: FP(cam, fps) → walk(), look(), hold()를 시간순으로 추가 → bake().
"""
import bpy, math

EYE_FROM_NECK = 0.10      # 목 회전축에서 눈까지 (m). 고개를 돌리면 눈 위치도 조금 움직인다
FIX_DIST = 4.0            # 걸을 때 머리가 향하는 앞쪽 점까지 거리 (m)
STEP_HZ = 1.9             # 걸음 수 (초당)


def mj(x):
    """최소 저크 곡선: 0→1, 출발과 도착이 모두 부드럽다."""
    x = max(0.0, min(1.0, x))
    return 10 * x**3 - 15 * x**4 + 6 * x**5


def head_share(gaze_deg):
    """시선 이동 중 머리가 맡는 비율. 작은 이동은 눈이 대부분, 큰 이동은 머리가 대부분."""
    a = abs(gaze_deg)
    return max(0.35, min(0.9, 0.35 + (a - 10) * 0.02))


def turn_duration(head_deg):
    """머리 회전에 걸리는 시간 (초). 보기 편하게 실제보다 조금 느리게."""
    return 0.38 + 0.022 * abs(head_deg)


class FP:
    def __init__(self, cam, fps=24, height=1.6, pitch_deg=-8.0):
        self.cam, self.fps, self.h, self.pitch0 = cam, fps, height, math.radians(pitch_deg)
        self.walks, self.looks = [], []

    def walk(self, t0, t1, p0, p1):
        """t0~t1초 동안 p0(x,y) → p1(x,y)로 걷는다. 출발·정지는 부드럽게."""
        self.walks.append((t0, t1, p0, p1))

    def look(self, t, yaw_deg, pitch_deg=0.0):
        """t초에 시선을 (yaw, pitch)만큼 옮긴다 (왼쪽 +, 위 +). 값은 '시선' 각도이고 머리는 그 일부만 돈다."""
        self.looks.append((t, yaw_deg, pitch_deg))

    def _pos(self, t):
        x, y = self.walks[0][2] if self.walks else (0, 0)
        speed = 0.0
        for t0, t1, p0, p1 in self.walks:
            if t >= t0:
                u = (t - t0) / (t1 - t0)
                s = mj(u)
                x, y = p0[0] + (p1[0] - p0[0]) * s, p0[1] + (p1[1] - p0[1]) * s
                if 0 < u < 1:
                    d = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
                    speed = d * 30 * u * u * (1 - u) ** 2 / (t1 - t0)
        return x, y, speed

    def _gaze(self, t):
        yaw = pitch = 0.0
        prev = (0.0, 0.0)
        for t0, ty, tp in self.looks:
            dy, dp = ty - prev[0], tp - prev[1]
            hy, hp = dy * head_share(dy) if abs(dy) > 0.01 else 0.0, dp * head_share(dp) if abs(dp) > 0.01 else 0.0
            dur = turn_duration(max(abs(hy), abs(hp)))
            # 큰 움직임 92% + 뒤따르는 작은 보정 8% (겹쳐서 시작)
            main, corr = mj((t - t0) / dur), mj((t - t0 - 0.7 * dur) / 0.55)
            k = 0.92 * main + 0.08 * corr
            yaw += hy * k; pitch += hp * k
            prev = (ty, tp)
        return math.radians(yaw), math.radians(pitch)

    def bake(self, seconds, cart=None, cart_offset=(0.12, 0.8)):
        cam, fps = self.cam, self.fps
        cam.animation_data_clear()
        if cart:
            cart.animation_data_clear()
        phase = 0.0
        lag = 0.0
        for f in range(1, int(seconds * fps) + 2):
            t = (f - 1) / fps
            x, y, speed = self._pos(t)
            k = min(1.0, speed / 1.2)                       # 걷는 세기 0~1
            phase += 2 * math.pi * STEP_HZ / fps * k
            dz = 0.022 * math.cos(phase) * k                 # 위아래 (걸음마다 한 번)
            dx = 0.014 * math.sin(phase / 2) * k             # 좌우 (두 걸음에 한 번)
            yaw, pitch = self._gaze(t)
            # 응시 중 미세한 떨림 (완전히 멈춘 머리는 없다)
            yaw += math.radians(0.12) * (math.sin(2 * math.pi * 0.31 * t) + 0.5 * math.sin(2 * math.pi * 0.83 * t + 1.3))
            pitch += math.radians(0.08) * math.sin(2 * math.pi * 0.27 * t + 0.6)
            # 걸을 때: 머리가 앞의 한 점을 계속 향하도록 반대로 보정
            pitch += -math.atan2(dz, FIX_DIST)
            yaw += math.atan2(dx, FIX_DIST)
            roll = math.radians(0.35) * math.sin(phase / 2) * k + yaw * 0.04
            # 목을 축으로 돌기 때문에 눈 위치가 조금 옮겨진다
            ex = -EYE_FROM_NECK * math.sin(yaw)
            ey = EYE_FROM_NECK * (math.cos(yaw) - 1)
            breathe = 0.003 * math.sin(2 * math.pi * 0.28 * t)
            cam.location = (x + dx + ex, y + ey, self.h + dz + breathe)
            cam.rotation_euler = (math.pi / 2 + self.pitch0 + pitch, roll, yaw)
            cam.keyframe_insert("location", frame=f); cam.keyframe_insert("rotation_euler", frame=f)
            if cart:
                # 카트는 몸(걷는 방향)에 붙어 있고 고개를 돌려도 따라오지 않는다. 속도 변화에 한 박자 늦다
                lag += (0.05 * k - lag) * 0.15
                cart.location = (x + cart_offset[0], y + cart_offset[1] + lag + 0.006 * math.sin(phase), cart.location.z)
                cart.keyframe_insert("location", frame=f)
        s = bpy.context.scene
        s.render.fps = fps; s.frame_start = 1; s.frame_end = int(seconds * fps)
        return s.frame_end


def render_frames_async(out_dir, pct=25, samples=6):
    """MCP 호출이 막히지 않게 타이머로 한 프레임씩 렌더한다. 끝나면 out_dir/DONE 파일이 생긴다."""
    import os
    s = bpy.context.scene
    os.makedirs(out_dir, exist_ok=True)
    for n in os.listdir(out_dir):
        os.remove(os.path.join(out_dir, n))
    s.render.resolution_percentage = pct; s.eevee.taa_render_samples = samples
    s.render.image_settings.file_format = "PNG"
    state = {"f": s.frame_start}

    def tick():
        if state["f"] > s.frame_end:
            open(os.path.join(out_dir, "DONE"), "w").close()
            return None
        s.frame_set(state["f"])
        s.render.filepath = os.path.join(out_dir, "f%03d.png" % state["f"])
        bpy.ops.render.render(write_still=True)
        state["f"] += 1
        return 0.01
    bpy.app.timers.register(tick, first_interval=0.1)
