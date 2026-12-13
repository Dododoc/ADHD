"""드리미나 새 계정으로 옮기기 (12/14): 고정 참조 그림을 새 캔버스에 올리고 dreamina_refs.json · pid.txt를 바꾼다.

옛 계정의 resourceId(시트 · 꾸밈 기준 · 카트 그림)는 새 계정 캔버스에 없다. 이 스크립트가 같은 파일을 새로 올리고
Art/Video/A_1211/check/fix1212/dreamina_refs.json 을 쓴다 → dreamina_req.py가 그 표를 먼저 쓴다 (없으면 예전 표).
순서는 Docs/DREAMINA_ACCOUNT_SWITCH.md.

  python Tools/dreamina_switch_account.py --dry-run                      # 파일 · 크기 · 로컬 검사만 (로그인 · 업로드 없음)
  python Tools/dreamina_switch_account.py --create-canvas "ADHD mart"    # 새 캔버스를 만들고 올림
  python Tools/dreamina_switch_account.py --project <새 캔버스 projectId> # 고른 캔버스에 올림
  python Tools/dreamina_switch_account.py --quote-check K2-1a Art/Video/A_1211/units/r1214/K2-1a.mp4 <시작 png|->
        # 바꾼 뒤 견적만: 단위 영상 · 시작 그림을 올리고 노드를 만들어 견적까지 (실행 안 함, 크레딧 안 씀)
옵션: --with-camp (캠핑 시트도 함께), --profile <이름> (기본 default), --out <json 경로>
"""
import argparse, json, os, re, shutil, subprocess, sys, time, uuid

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
X = "C:/Users/rlarj/tools/dreamina/dreamina-canvas.exe"
PY = sys.executable
RUN_DIR = "D:/ClaudeCode/tmp/claude/s/553316669509/scratchpad/dreamina_dl_run"   # gen_unit.sh의 $D
PID = os.path.join(RUN_DIR, "pid.txt")
FIX = "Art/Video/A_1211/check/fix1212"
OUT = os.path.join(ROOT, FIX, "dreamina_refs.json")
C = "Art/Concept/characters/"
CM = FIX + "/chatgpt_mart/"

# (Higgsfield media id 앞 8자, 이름, 파일, 옛 계정 resourceId) — 12/14 옛 계정에서 받아 픽셀 비교: 전부 같은 그림 (차이 0)
MART_SHEETS = [
    ("e35f813d", "마트 스타일 카드", "Art/Concept/mart_tone/mart_tone_style_card.png", "d6233e93-120b-4c8a-aef7-ce7cf9aee7c7"),
    ("1ea0b147", "손 시트 3", C + "HAND_sheet3.png", "5b317671-67cb-4d04-8f1a-04a8e928d654"),
    ("a3d3246c", "친구(민수)", C + "CHR_friend_sheet.png", "1308fba1-7f3f-44d7-8c79-5ba18482aae3"),
    ("e38f43ea", "계산원", C + "CHR_staff_cashier_sheet.png", "b72e7313-908b-491a-9ad9-4f4837a36257"),
    ("ef44e596", "장난감 쪽 손님", C + "CHR_shopper_toy_sheet.png", "a37a437e-5719-4c6d-a87a-757bdd60fd9f"),
    ("3e944787", "줄 선 손님", C + "CHR_shopper_queue_sheet.png", "9bf444a9-b676-4f1c-8f18-0648b4c52a79"),
    ("371c4c8f", "시식 직원", C + "CHR_staff_sample_sheet3.png", "2b85f5fb-0636-4f45-beb3-18d99359b2f8"),
    ("72064fa7", "정육 점원", C + "CHR_staff_butcher_sheet.png", "6f5d61a2-c95f-4e16-ad84-9ebf0bf58965"),
    ("39feeef5", "벽 쪽 여자 손님", C + "CHR_shopper_wall_sheet.png", "e4b1ec60-0b68-454b-b7a5-655c6ce7ef8e"),
    ("6f92e785", "냉장고 쪽 손님", C + "CHR_shopper_fridge_sheet.png", "750e9ca5-e853-47d9-bc1b-8f971c612454"),
]
# (키, 이름, 파일, 옛 resourceId) — 프롬프트의 {look} · {cart} 자리
EXTRAS = [
    ("look", "천장 · 바닥 · 조명 꾸밈 기준", CM + "look_ceiling_floor.png", "697edaba-5c92-4f47-8297-ea11b4036aa9"),
    ("cart_plenty", "넉넉히 카트 속", CM + "cart4_ref.png", "1049ef66-803e-457b-b0ff-abf315a25ab1"),
    ("look_k31k", "K3-1k 겉모습 기준(계산대 장면)", CM + "K3-1k_look.png", "1c8263c3-4fc8-4416-83bc-e620397b49d1"),
]
# 캠핑 시트 (드리미나에 올린 적 없음, gen_prompt_camp.py SHEETS 주석의 파일) — --with-camp일 때만
CAMP_SHEETS = [
    ("449f5b8b", "캠핑 스타일 카드", "Art/Concept/camp_tone/camp_tone_style_card.png", None),
    ("ade38cfe", "친구 B", C + "CHR_friend_b_sheet.png", None),
    ("c8e0825c", "친구 C", C + "CHR_friend_c_sheet.png", None),
    ("0069ce2e", "옆 가족0 어른", C + "CHR_nfam0_adult_sheet.png", None),
    ("57907780", "옆 가족0 아이", C + "CHR_nfam0_kid_sheet.png", None),
    ("70ad3249", "옆 가족1 아빠", C + "CHR_nfam1_dad_sheet.png", None),
    ("a061b1d6", "옆 가족1 엄마", C + "CHR_nfam1_mom_sheet.png", None),
    ("19ec6d30", "옆 가족1 아이", C + "CHR_nfam1_kid_sheet.png", None),
]


def cli(args, profile, timeout=600):
    r = subprocess.run([X, *args, "--profile", profile, "--non-interactive", "--format", "json"],
                       capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=timeout)
    out = (r.stdout or "") + (r.stderr or "")
    try:
        js = json.loads(r.stdout)
    except Exception:
        js = None
    return r.returncode, js, out


def upload(path, project, profile):
    rid = str(uuid.uuid4())   # 같은 id로 다시 시도 → 두 번 올라가지 않음 (--resource-id = 멱등 키)
    for t in range(3):
        code, js, out = cli(["resource", "upload", "--project-id", project, "--file", os.path.normpath(path), "--resource-id", rid], profile)
        got = (js or {}).get("data", {}).get("resourceId") if js else None
        if not got:
            m = re.search(r'"resourceId":"([^"]+)"', out); got = m.group(1) if m else None
        if got:
            return got
        print(f"   다시 ({t + 1}/3): {out.strip()[:200]}")
        time.sleep(3)
    sys.exit(f"올리기 실패: {path}")


def items(with_camp):
    rows = [("sheet", *s) for s in MART_SHEETS] + [("extra", *e) for e in EXTRAS]
    if with_camp: rows += [("sheet", *s) for s in CAMP_SHEETS]
    return rows


def dry_run(a):
    from PIL import Image
    bad, total = 0, 0
    print(f"{'종류':5} {'키':9} {'크기(KB)':>8} {'가로x세로':>10}  옛 id    파일")
    for kind, key, name, rel, old in items(a.with_camp):
        p = os.path.join(ROOT, rel)
        if not os.path.exists(p):
            print(f"{kind:5} {key:9} {'없음':>8}  {rel}  ← 파일 없음"); bad += 1; continue
        sz = os.path.getsize(p); total += sz
        w, h = Image.open(p).size
        code, js, out = cli(["resource", "upload", "--dry-run", "--file", os.path.normpath(p)], a.profile, 120)   # 로컬 검사만 (자격 · 업로드 없음)
        ok = code == 0 and (js or {}).get("ok")
        if not ok: bad += 1
        print(f"{kind:5} {key:9} {sz // 1024:8d} {w:5d}x{h:<5d} {(old or '-')[:8]:8} {rel}  ({name}){'' if ok else '  ← 검사 실패: ' + out.strip()[:160]}")
    print(f"\n{len(items(a.with_camp))}개, 합 {total / 1048576:.1f} MB, 문제 {bad}개")
    print(f"쓸 파일: {a.out}\npid: {PID} (지금 {open(PID).read().strip() if os.path.exists(PID) else '없음'}) → 옛 것은 pid_old.txt")
    sys.exit(1 if bad else 0)


def switch(a):
    code, js, out = cli(["auth", "account"], a.profile)
    if not (js or {}).get("ok"): sys.exit(f"로그인 확인 실패 (profile {a.profile}): {out[:300]}")
    acct = js["data"]; print(f"계정: {acct.get('displayName')} · 크레딧 {acct.get('availableCredits')}")
    project = a.project
    if a.create_canvas:
        want = str(uuid.uuid4())   # 우리가 정한 id (다시 시도해도 같은 캔버스)
        for t in range(3):
            code, js, out = cli(["canvas", "create", a.create_canvas, "--project-id", want], a.profile)
            project = ((js or {}).get("data", {}).get("project") or {}).get("projectId")
            if project: break
            time.sleep(3)
        if not project: sys.exit(f"캔버스 만들기 실패: {out[:300]}")
        print(f"새 캔버스: {a.create_canvas} = {project}")
    if not project: sys.exit("--project <id> 또는 --create-canvas <이름>이 필요함")
    code, js, out = cli(["canvas", "use", project], a.profile)   # 접근 확인 (gen_unit.sh는 --project-id를 직접 줌)
    if not (js or {}).get("ok"): sys.exit(f"캔버스에 접근 못 함: {out[:300]}")

    refs = {"project": project, "profile": a.profile, "account": acct.get("displayName"), "made_at": time.strftime("%Y-%m-%d %H:%M"),
            "sheets": {}, "old_to_new": {}, "files": {}}
    for kind, key, name, rel, old in items(a.with_camp):
        new = upload(os.path.join(ROOT, rel), project, a.profile)
        print(f"  {key:9} {name:20} {(old or '-')[:8]} → {new}")
        (refs["sheets"] if kind == "sheet" else refs)[key] = new
        refs["files"][key] = rel
        if old: refs["old_to_new"][old] = new
    refs["hand"] = refs["sheets"]["1ea0b147"]; refs["style"] = refs["sheets"]["e35f813d"]
    refs["defaults"] = {"look": refs["look"], "cart": refs["cart_plenty"], "hand": refs["hand"]}   # dreamina_req.py의 {look} · {cart} · {hand} 기본값
    refs["by_unit"] = {"K3-1k": {"look": refs["look_k31k"]}}   # K3-1k의 {look}은 계산대 장면 그림

    if os.path.exists(a.out): shutil.copy2(a.out, a.out.replace(".json", "_old.json"))
    tmp = a.out + ".tmp"
    json.dump(refs, open(tmp, "w", encoding="utf-8"), ensure_ascii=False, indent=1); os.replace(tmp, a.out)
    print(f"썼음: {a.out}")
    old_pid = open(PID).read().strip() if os.path.exists(PID) else ""
    if old_pid and old_pid != project:
        open(os.path.join(RUN_DIR, "pid_old.txt"), "w").write(old_pid + "\n")
        print(f"옛 pid {old_pid} → pid_old.txt")
    open(PID, "w").write(project + "\n")
    print(f"pid.txt = {project}")


def quote_check(a):
    uid, vid, start = a.quote_check
    project = open(PID).read().strip()
    if not os.path.exists(OUT): sys.exit(f"{OUT}가 없음 — 먼저 옮기기를 실행")
    print(f"캔버스 {project}, 단위 {uid}")
    vr = upload(os.path.join(ROOT, vid), project, a.profile)
    sr = "-" if start == "-" else upload(os.path.join(ROOT, start), project, a.profile)
    out_dir = os.path.join(RUN_DIR, "switch_check"); os.makedirs(out_dir, exist_ok=True)
    r = subprocess.run([PY, os.path.join(ROOT, FIX, "dreamina_req.py"), uid, vr, sr, out_dir], cwd=ROOT,
                       env={**os.environ, "PYTHONIOENCODING": "utf-8"})
    if r.returncode: sys.exit("dreamina_req.py 실패")
    dur = json.load(open(os.path.join(ROOT, "Art/Video/A_1211/units/requests.json"), encoding="utf-8"))[uid]["duration"]
    prompt = open(os.path.join(out_dir, f"prompt_{uid}.txt"), encoding="utf-8").read()
    ref_args = open(os.path.join(out_dir, f"refs_{uid}.txt")).read().split()
    code, js, out = cli(["node", "create", "video", "--project-id", project, "--mode", "m2v", "--model", "seedance_2.5_draft", "--ratio", "16:9",
                         "--resolution", "480p", "--duration", str(dur), "--count", "1", "--prompt", prompt, *ref_args,
                         "--title", f"switch_check_{uid}"], a.profile)   # --run 없음 → 초안만 저장, 크레딧 안 씀
    m = re.search(r'"nodeId":"([^"]+)"', out)
    if not m: sys.exit(f"노드 만들기 실패: {out[:400]}")
    code, js, qout = cli(["node", "quote", "--project-id", project, "--node-id", m.group(1)], a.profile)
    q = re.search(r'"totalMaxCredits":(\d+)', qout)
    print(f"노드 {m.group(1)} 견적 {q.group(1) if q else '?'} 크레딧 (한도 {int(dur) * 32}) — 실행하지 않음")
    if not q: print(qout[:400])


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("--project"); ap.add_argument("--create-canvas")
    ap.add_argument("--dry-run", action="store_true"); ap.add_argument("--with-camp", action="store_true")
    ap.add_argument("--profile", default="default"); ap.add_argument("--out", default=OUT)
    ap.add_argument("--quote-check", nargs=3, metavar=("UNIT", "VIDEO", "START"))
    a = ap.parse_args()
    if a.dry_run: dry_run(a)
    elif a.quote_check: quote_check(a)
    else: switch(a)
