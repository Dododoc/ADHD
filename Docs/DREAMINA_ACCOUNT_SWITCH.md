# 드리미나 새 계정으로 옮기기 (12/14)

크레딧이 떨어져 새 계정으로 다시 구독할 때 보는 순서. 우리 요청은 옛 계정 캔버스의 resourceId(시트 · 꾸밈 기준 · 카트 그림)를 가리키는데, 그 id는 새 계정에 없다. 같은 파일을 새 캔버스에 다시 올리고 표만 바꾸면 `gen_unit.sh`는 그대로 쓴다.

- 도구: `Tools/dreamina_switch_account.py` (올리기 · 표 쓰기 · pid 바꾸기 · 견적 확인)
- 표: `Art/Video/A_1211/check/fix1212/dreamina_refs.json` (스크립트가 만듦). 있으면 `dreamina_req.py`가 이 표를 쓰고, 없으면 예전 표(옛 계정 id) 그대로. 모양은 `dreamina_refs.example.json`
- 캔버스 id: `D:/ClaudeCode/tmp/claude/s/553316669509/scratchpad/dreamina_dl_run/pid.txt` (옛 것은 `pid_old.txt`)
- CLI: `C:/Users/rlarj/tools/dreamina/dreamina-canvas.exe` (아래에서 `DM`). Python: `/c/Users/rlarj/AppData/Local/Programs/Python/Python313/python.exe` (`PYTHONIOENCODING=utf-8`)

## 로그인은 profile마다 하나

- 로그인 상태는 `--profile`(기본 `default`)마다 하나다. `auth login --force`는 그 profile의 옛 로그인을 지우고 새로 로그인한다.
- `gen_unit.sh`는 `default` profile을 쓴다. 그래서 새 계정도 결국 `default`에 로그인해야 한다.
- 옛 계정에서 뽑은 영상은 옛 캔버스(`pid_old.txt`)에 있다. 새 계정으로는 열 수 없다. **로그인을 바꾸기 전에 옛 계정의 생성과 받기를 모두 끝낸다.** 돌고 있는 `gen_unit.sh`의 `operation wait` · `resource download`도 로그인이 바뀌면 실패한다.
- 빠뜨렸다면: 옛 계정을 다른 profile로 다시 로그인해 받는다. `DM auth login --profile old` → `DM resource download <id> --profile old --project-id <pid_old> --output ...`

## 순서

0. **옛 계정 마무리 (나)**: 돌고 있는 `gen_unit.sh`가 없는지 본다(`tasklist | grep -i dreamina`). 각 `ids_<태그>.txt`의 결과가 `Art/Video/A_1211/gen/*_24.mp4`로 받아졌는지도 확인한다. 미리 검사: `python Tools/dreamina_switch_account.py --dry-run` (마트 13장, `--with-camp`면 21장 · 크기 · CLI 로컬 검사, 로그인 필요 없음).
1. **새 계정 로그인 (사용자)**: Claude Code 입력창에 그대로 친다.
   ```
   ! C:/Users/rlarj/tools/dreamina/dreamina-canvas.exe auth login --force
   ```
   브라우저가 열리면 **새 계정**으로 로그인하고 허용한다. 허용하면 명령이 끝난다.
   브라우저가 안 열리거나 멈춰 보이면 두 번에 나눠 한다.
   - `! C:/Users/rlarj/tools/dreamina/dreamina-canvas.exe auth login --force --no-browser --non-interactive --format json`
   - 나온 `verificationUriComplete` 주소를 열어 허용한다.
   - `! C:/Users/rlarj/tools/dreamina/dreamina-canvas.exe auth wait --device-code <나온 deviceCode>`

   확인: `DM auth account --format json`에서 `displayName`이 옛 계정(`user45560025403`)이 아니고 크레딧이 보이면 된다.
2. **캔버스 (나)**: 새로 만들거나 있는 것을 고른다. 캔버스 만들기는 크레딧이 들지 않는다.
   - 새로: 3번에서 `--create-canvas "ADHD mart"`
   - 고르기: `DM canvas ls --format json`에서 `projectId`를 골라 `--project <id>`
3. **옮기기 (나)**:
   ```
   PYTHONIOENCODING=utf-8 <PY> Tools/dreamina_switch_account.py --create-canvas "ADHD mart"   # 또는 --project <id>
   ```
   - 계정 · 크레딧을 찍는다.
   - 그림 13장을 올린다: 마트 시트 10, 꾸밈 기준, 넉넉히 카트, K3-1k 겉모습. 한 장마다 3번까지 다시 시도하고, 같은 id로 시도해서 두 번 올라가지 않는다.
   - `dreamina_refs.json`을 쓴다. 전에 있던 것은 `_old.json`으로 둔다.
   - `pid.txt`를 바꾸고 옛 id는 `pid_old.txt`로 둔다.

   캠핑도 드리미나로 뽑을 거면 `--with-camp`를 붙인다(캠핑 스타일 카드 · 친구 B/C · 옆 가족 시트 8장 더). 다만 지금 `dreamina_req.py`는 마트 `requests.json`만 읽는다.
4. **견적만 확인 (나)**: 짧은 단위로 노드를 만들고 견적까지만 한다. `--run`을 하지 않아 크레딧이 들지 않는다.
   ```
   <PY> Tools/dreamina_switch_account.py --quote-check K3-1k Art/Video/A_1211/units/r1214/K3-1k.mp4 -
   ```
   `견적 N 크레딧 (한도 128)`이 나오고 `참조 표: dreamina_refs.json (캔버스 <새 id>)`가 찍히면 된다. 참조 id가 틀리면 여기서 노드 만들기가 실패한다. K3-1k의 `{look}`은 표의 `by_unit`이 K3-1k 겉모습 그림으로 채운다.
5. **다시 뽑기**: 예전처럼 `gen_unit.sh <단위> <단위 영상> <시작 png|-> <태그> [key=res ...]`.
   - `look=` · `cart=`를 안 줘도 표의 기본값이 들어간다(꾸밈 기준 · 넉넉히 카트).
   - 옛 id를 줘도 `old_to_new`로 새 id로 바뀐다.
   - 처음 한 개는 결과를 보고 다음으로 간다 (생성은 하나씩).

## 새 고정 그림이 생기면

- `Tools/dreamina_switch_account.py`의 `MART_SHEETS` / `EXTRAS`에 (키, 이름, 파일, 옛 id) 한 줄을 더한다.
- 이미 옮긴 뒤라면 그 그림만 올리고 `dreamina_refs.json`의 `sheets`에 손으로 더한다. 옛 표(`dreamina_req.py`의 `SHEETS`)에도 같이 더한다.
