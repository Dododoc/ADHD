"""Offline numeric replay for the editor's opt-in nine-point comparison."""
from datetime import datetime, timezone
import json
import math
from pathlib import Path
import sys

import numpy as np
from one_pass_calibration import fit_one_pass, TOLERANCE


def robust_indices(rows, reopen, ids, times, temporal):
    """B and C see training angles, eye openness and ordering only."""
    angles = np.asarray([f[:2] for f, _ in rows], dtype=float)
    opened = np.array([np.all(np.asarray(ear) >= reopen) for _, ear in rows])
    opened &= np.isfinite(angles).all(axis=1)
    required = max(3, math.ceil(.60 * len(rows)))
    if opened.sum() < required:
        return [], 'open'
    center = np.median(angles[opened], axis=0)
    mad = np.median(np.abs(angles[opened] - center), axis=0)
    radius = np.clip(3 * mad, np.deg2rad(3.), np.deg2rad(5.))
    good = opened & np.all(np.abs(angles - center) <= radius, axis=1)
    if good.sum() < required:
        return [], 'scattered'
    if not temporal:
        return np.flatnonzero(good).tolist(), 'ok'

    # C tolerates one isolated angle spike. A blink, dropped ID, long pause
    # or two successive spikes separate runs. No choosing by target error.
    runs, run = [], []
    for i in range(len(rows)):
        if not opened[i] or (run and (ids[i] != ids[i-1]+1 or times[i] is None
                                      or times[i-1] is None or not 0 < times[i]-times[i-1] <= .25
                                      or i-run[-1] > 2)):
            run = []
        if good[i]:
            if not run:
                runs.append(run)
            run.append(i)
    best = max(runs, key=len, default=[])
    if len(best) < required:
        return [], 'fragmented'
    stable = angles[best]
    half = len(best)//2
    limit = np.deg2rad(1.5)
    if np.any(np.abs(np.median(stable[:half], axis=0)-np.median(stable[-half:], axis=0)) > limit):
        return [], 'drift'
    other = opened & np.any(np.abs(angles-np.median(stable, axis=0)) > 2*limit, axis=1)
    if np.any(other[:-1] & other[1:] & np.all(np.abs(np.diff(angles, axis=0)) <= limit, axis=1)):
        return [], 'competing'
    return best, 'ok'


def signature(meta):
    fields = ('gazeCoverage', 'fitIssue', 'mappingMethod', 'supportCells',
              'validatedPoints', 'holdoutHits', 'holdoutTotal')
    keys = ('accepted', 'trainingOpen', 'trainingUsed', 'checked', 'hits', 'fixationStable')
    return dict({k: meta[k] for k in fields},
                points=[[p[k] for k in keys] for p in meta['targetChecks']])


def errors(deltas):
    if not deltas:
        return None
    d = np.abs(np.asarray(deltas))
    return dict(count=len(d), medianAbs=np.median(d, axis=0).tolist(),
                p90Abs=np.percentile(d, 90, axis=0).tolist(),
                inBox=int(np.sum(np.all(d <= TOLERANCE, axis=1))))


def evaluate(data, variant):
    ids = data['ids']
    times = {row['id']: row['received'] for row in data['frames']}
    issues = {}
    def select(p, rows, reopen):
        early = ids[p][:len(rows)]
        kept, issues[p] = robust_indices(rows, reopen, early, [times.get(i) for i in early],
                                          temporal=variant == 'C')
        return [rows[i][0] for i in kept]

    audit = {}
    _, _, meta = fit_one_pass(data['groups'], allow_legacy_ray=False, fixation_validation=True,
                              training_selector=None if variant == 'A' else select, audit=audit)
    outcome = signature(meta)
    points, deltas = [], {}
    for p, check in enumerate(meta['targetChecks']):
        n = audit['splits'][p]
        kept = [ids[p][i] for i in audit['kept'][p]]
        predictions = []
        for i, xy, delta in audit['predictions'][p]:
            frame = ids[p][i]
            deltas[frame] = delta
            predictions.append(dict(id=frame, xy=xy, delta=delta))
        reason = ('short' if not n else 'open' if check['trainingOpen'] < max(3, math.ceil(2*n/3))
                  else issues.get(p, 'unsettled') if not kept else 'no-fit' if meta['mappingMethod']=='none'
                  else 'ok' if p in audit['validated'] else 'holdout')
        if not predictions:
            for key in ('medianDx', 'medianDy', 'spreadX', 'spreadY'):
                check[key] = None
        points.append(dict(point=p+1, reason=reason, trainingIds=ids[p][:n], keptIds=kept,
                           holdoutIds=ids[p][n:], predictions=predictions, **check))
    return dict(**outcome, targets=points, reopen=audit['reopen'],
                trainPoints=sum(bool(c['keptIds']) for c in points),
                trainUsed=sum(c['trainingUsed'] for c in points),
                planned=sum(c['heldOut'] for c in points),
                error=errors(list(deltas.values()))), deltas


def input_summary(data, base):
    """Display only. These measurements never feed back into fit or validation."""
    frames = {row['id']: row for row in data['frames']}
    def stats(ids, group):
        if not ids:
            return None
        angles = np.rad2deg([row[0][:2] for row in group])
        def median(key):
            values = [frames.get(i, {}).get(key) for i in ids]
            values = [v for v in values if v is not None and None not in v]
            return np.median(values, axis=0).tolist() if values else None
        return dict(count=len(ids), pitchYawDeg=np.median(angles, axis=0).tolist(),
                    stdDeg=np.std(angles, axis=0).tolist(), ear=median('ear'),
                    luma=median('eyeMedianLuma'), origin=median('origin'),
                    headRad=median('normalizedHeadAngles'))
    out = []
    for group, t in zip(data['groups'], base['targets']):
        n = len(t['trainingIds'])
        out.append(dict(point=t['point'], target=group[0][1] if group else None,
                        train=stats(t['trainingIds'], group[:n]),
                        holdout=stats(t['holdoutIds'], group[n:])))
    return out


def compare(data):
    if data['version'] != 1 or len(data['groups']) != 9 or len(data['ids']) != 9:
        raise ValueError('Expected one nine-point visit')
    seen = set()
    for ids, group in zip(data['ids'], data['groups']):
        if len(ids) != len(group) or ids != sorted(set(ids)) or seen.intersection(ids):
            raise ValueError('Mismatched or duplicate frame IDs')
        seen.update(ids)
    results, offsets, paired = {}, {}, {}
    for name in 'ABC':
        results[name], offsets[name] = evaluate(data, name)
    base = results['A']
    for name in 'BC':
        if ([t['holdoutIds'] for t in results[name]['targets']] != [t['holdoutIds'] for t in base['targets']]
                or results[name]['reopen'] != base['reopen']):
            raise ValueError('Mismatched evaluation inputs')
    for names in ('AB', 'AC', 'BC', 'ABC'):
        common = sorted(set.intersection(*(set(offsets[k]) for k in names)))
        paired[names] = dict(ids=common, scores={k: errors([offsets[k][i] for i in common]) for k in names})
    return dict(liveMatch=all(base[k] == v for k,v in data['live'].items()), tolerance=TOLERANCE.tolist(),
                methods=results, paired=paired, inputs=input_summary(data, base))


def fmt(v):
    return '—' if v is None else f'{100*v:.2f}%'


def markdown(report):
    lines = ['# 9점 보정 비교', '',
             'A는 현재 방식, B는 눈을 뜬 학습 구간의 중앙값과 MAD, C는 B에 연속성·방향 변화 검사를 더한 방식입니다.',
             '화면과 입력에는 A만 적용됩니다. 같은 9점에서 뒤쪽 표본을 빼 두고 평가했습니다. 새 위치나 실제 단어 선택의 정확도는 별도입니다.',
             '', '실시간 A와 재계산한 A의 판정 일치 여부  **' + ('일치' if report['liveMatch'] else '불일치 · 비교 보류') + '**',
             '', '|방식|학습 표본|학습점 / 9|검증점 / 9|구역 / 4|검증 적중 / 예정|계산된 좌표|절대오차 중앙값 X / Y|상태|',
             '|---|---:|---:|---:|---:|---:|---:|---|---|']
    for k, r in report['methods'].items():
        error = r['error']
        xy = ' / '.join(map(fmt, error['medianAbs'])) if error else '—'
        hits = str(r['holdoutHits']) if error else '—'
        lines.append(f"|{k}|{r['trainUsed']}|{r['trainPoints']}|{r['validatedPoints']}|{r['supportCells']}|"
                     f"{hits} / {r['planned']}|{error['count'] if error else 0}|{xy}|{r['gazeCoverage']} · {r['fitIssue']}|")
    lines += ['', '오차는 화면 너비와 높이에 대한 비율입니다. — 는 좌표를 계산하지 못한 경우입니다. '
              '검증 적중은 학습에 참여한 점의 허용 범위 내 표본만 셉니다. 구역이 없으면 좌표 오차는 진단용입니다.',
              '', '## 두 방식 이상에서 모두 계산된 검증 표본', '']
    for names, pair in report['paired'].items():
        parts = [k+' '+' / '.join(map(fmt, v['medianAbs'])) for k,v in pair['scores'].items() if v]
        lines.append(f"- {names} 공통 {len(pair['ids'])}개 · " + (' · '.join(parts) or '비교 불가'))
    lines += ['', '## 지점별 결과', '', '|점|방식|학습 중 눈 뜸|사용|검증 적중 / 예정|편향 X / Y|판정|',
              '|---|---|---:|---:|---:|---|---|']
    labels = dict(short='표본 부족', open='눈 뜸 부족', unsettled='끝 구간 불안정', scattered='분산 과다',
                  fragmented='연속 구간 부족', drift='방향 이동', competing='복수 방향',
                  **{'no-fit':'모델 미생성', 'ok':'통과', 'holdout':'검증 미통과'})
    for p in range(9):
        for k, r in report['methods'].items():
            t = r['targets'][p]
            hits = t['hits'] if t['checked'] else '—'
            lines.append(f"|{p+1}|{k}|{t['trainingOpen']}|{t['trainingUsed']}|{hits} / {t['heldOut']}|"
                         f"{fmt(t['medianDx'])} / {fmt(t['medianDy'])}|{labels[t['reason']]}|")
    lines += ['', '## 원본 각도와 눈 밝기', '',
              'Unity가 채택한 표본 기준입니다. 각도 단위는 도이며, 밝기는 양쪽 눈의 중앙값입니다.',
              '', '|점|구간|수|Pitch / Yaw|표준편차 P / Y|밝기 L / R|',
              '|---|---|---:|---|---|---|']
    def pair(values):
        return ' / '.join(f'{v:.2f}' for v in values) if values else '—'
    for item in report['inputs']:
        for part, label in [('train', '학습'), ('holdout', '검증')]:
            block = item[part]
            if block:
                lines.append(f"|{item['point']}|{label}|{block['count']}|{pair(block['pitchYawDeg'])}|"
                             f"{pair(block['stdDeg'])}|{pair(block['luma'])}|")
    return '\n'.join(lines)+'\n'


def atomic(path, body):
    tmp = path.with_suffix(path.suffix+'.tmp')
    tmp.write_text(body, encoding='utf-8')
    tmp.replace(path)


def encode(obj):
    return json.dumps(obj, allow_nan=False, ensure_ascii=False, default=lambda x: x.tolist())


def replay(path):
    data = json.loads(path.read_text(encoding='utf-8'))
    report = compare(data)
    atomic(path.with_name('comparison.json'), encode(report))
    atomic(path.with_name('summary.md'), markdown(report))
    return report


def save_visit(root, groups, ids, frames, live, backend):
    folder = root / datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S-%fZ')
    folder.mkdir(parents=True, exist_ok=False)
    start = frames[0]['received'] if frames else 0.
    # An invalid pose in a rejected frame must not discard the entire visit.
    def diagnostic(value):
        if isinstance(value, (list, tuple)):
            return [diagnostic(v) for v in value]
        if hasattr(value, 'tolist'):
            return diagnostic(value.tolist())
        return None if isinstance(value, float) and not math.isfinite(value) else value
    samples = dict(version=1, backend=backend, live=signature(live), groups=groups, ids=ids,
                   units='worker receipt seconds; pitch/yaw radians; xy centered, positive down',
                   frames=[{k: diagnostic(v) for k,v in dict(f, received=f['received']-start).items()}
                           for f in frames])
    path = folder/'samples.json'
    atomic(path, encode(samples))
    replay(path)
    return folder


if __name__ == '__main__':
    replay(Path(sys.argv[1]))
