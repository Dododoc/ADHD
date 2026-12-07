# -*- coding: utf-8 -*-
"""Docs/VIDEO_SPEC.html 을 그림까지 넣은 파일 하나로 만든다.

출력: Docs/VIDEO_SPEC_onefile.html (이 파일 하나만 보내도 그림이 보인다. 저장소가 없어도 됨)
먼저 Tools/build_video_spec.py 를 돌려 VIDEO_SPEC.html 을 최신으로 만든 뒤 실행한다.
그림은 가로 1280 JPEG으로 줄여 한 번씩만 넣는다. 그림을 누르면 크게 보인다.
"""
import base64
import io
import json
import os
import re
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Docs", "VIDEO_SPEC.html")
OUT = os.path.join(ROOT, "Docs", "VIDEO_SPEC_onefile.html")
WIDTH, QUALITY = 1280, 82

s = io.open(SRC, encoding="utf-8").read()
keys, data = {}, []


def embed(rel):
    if rel not in keys:
        path = os.path.join(ROOT, rel.replace("/", os.sep))
        # 아직 만들지 않은 그림(새로 추가한 컷)은 회색 자리 그림으로 둔다
        im = Image.open(path).convert("RGB") if os.path.exists(path) else Image.new("RGB", (WIDTH, round(WIDTH * 9 / 16)), (120, 120, 120))
        if im.width > WIDTH:
            im = im.resize((WIDTH, round(im.height * WIDTH / im.width)), Image.LANCZOS)
        buf = io.BytesIO()
        im.save(buf, "JPEG", quality=QUALITY, optimize=True)
        keys[rel] = len(data)
        data.append("data:image/jpeg;base64," + base64.b64encode(buf.getvalue()).decode("ascii"))
    return keys[rel]


def swap(m):
    return '<a href="#" class="zoom"><img data-k="%d" alt="%s"></a>' % (embed(m.group(1)), m.group(2))


s, n = re.subn(r'<a href="\.\./([^"]+)" target="_blank"><img loading="lazy" src="\.\./[^"]+" alt="([^"]*)"></a>', swap, s)
left = re.findall(r'(?:src|href)="\.\./[^"]+"', s)
if not n or left:
    sys.exit("바꾸지 못한 그림 경로가 있음: %d개 바꿈, 남은 것 %s" % (n, left[:3]))

EXTRA = """<style>
a.zoom{cursor:zoom-in;display:block}
#lb{position:fixed;inset:0;background:rgba(0,0,0,.92);display:none;align-items:center;justify-content:center;z-index:99;cursor:zoom-out}
#lb.on{display:flex}#lb img{max-width:96vw;max-height:94vh;border-radius:6px}
#lb span{position:fixed;left:0;right:0;bottom:8px;text-align:center;color:#ddd;font-size:14px}
</style>
<div id="lb"><img alt=""><span></span></div>
<script>
const IMG=%s;
document.querySelectorAll('img[data-k]').forEach(i=>{i.src=IMG[+i.dataset.k]});
const lb=document.getElementById('lb');
document.querySelectorAll('a.zoom').forEach(a=>a.addEventListener('click',e=>{e.preventDefault();
  const i=a.querySelector('img');lb.querySelector('img').src=i.src;
  const c=a.parentNode.querySelector('figcaption');lb.querySelector('span').textContent=c?c.textContent:'';lb.classList.add('on')}));
lb.addEventListener('click',()=>lb.classList.remove('on'));
document.addEventListener('keydown',e=>{if(e.key==='Escape')lb.classList.remove('on')});
</script>
</body>""" % json.dumps(data)

s = s.replace("그림을 누르면 원본이 열린다", "그림을 누르면 크게 보인다 (파일 하나짜리 보기용, 그림은 가로 1280으로 줄인 것)")
if s.count("</body>") != 1:
    sys.exit("</body> 를 찾지 못함")
s = s.replace("</body>", EXTRA)
io.open(OUT, "w", encoding="utf-8", newline="\n").write(s)
print("ok images %d uses %d size %.1f MB" % (len(data), n, os.path.getsize(OUT) / 1e6))
