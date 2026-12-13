"""폰 1인칭 촬영 서버 (12/11). 폰 크롬이 index.html을 열고, 찍은 움직임(JSON)을 /save로 보내면 Art/Mocap/에 저장한다.

  python Tools/phone_mocap/server.py            (http, 포트 8765)
  python Tools/phone_mocap/server.py --https    (자체 서명 인증서. openssl 필요. 폰에서 경고가 뜨면 '고급 → 계속')

폰과 PC가 같은 네트워크(같은 와이파이 또는 Tailscale)여야 한다. 시작하면 폰에서 열 주소를 출력한다.
http로 열 때는 폰 크롬에서 chrome://flags → "Insecure origins treated as secure"에 그 주소를 한 번 넣어야 AR이 켜진다.
"""
import http.server, json, os, socket, ssl, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(ROOT, "Art", "Mocap")
PORT = 8765


class H(http.server.SimpleHTTPRequestHandler):
    def __init__(self, *a, **k):
        super().__init__(*a, directory=HERE, **k)

    def do_GET(self):
        # 가이드 영상: /guide/<컷>.mp4 → 프리비즈 렌더 (고친 것 fix/ 먼저)
        if self.path.startswith("/guide/"):
            cut = "".join(ch for ch in self.path[7:].split("?")[0].replace(".mp4", "") if ch.isalnum() or ch in "-_")
            for d in ("Art/Mocap/guide", "Art/Video/A_1211/render/fix", "Art/Video/A_1211/render/renders", "Art/Video/A_1211/render"):
                f = os.path.join(ROOT, d, cut + ".mp4")
                if os.path.exists(f):
                    data = open(f, "rb").read()
                    self.send_response(200); self.send_header("Content-Type", "video/mp4"); self.send_header("Content-Length", str(len(data)))
                    self.end_headers(); self.wfile.write(data); return
            self.send_error(404); return
        if self.path.startswith("/takes"):   # 컷마다 녹화 수 (촬영 목록에 ✓ 표시)
            cnt = {}
            if os.path.isdir(OUT):
                for n in os.listdir(OUT):
                    if n.endswith(".json") and n != "takes.json":
                        cnt[n.rsplit("_", 2)[0]] = cnt.get(n.rsplit("_", 2)[0], 0) + 1
            body = json.dumps(cnt).encode()
            self.send_response(200); self.send_header("Content-Type", "application/json"); self.send_header("Content-Length", str(len(body)))
            self.end_headers(); self.wfile.write(body); return
        if self.path.startswith("/viewer/"):   # 3D 장면 (export_viewer.py가 만든 것)
            name = os.path.basename(self.path.split("?")[0])
            f = os.path.join(ROOT, "Art", "Mocap", "viewer", name)
            if not os.path.exists(f):
                self.send_error(404); return
            data = open(f, "rb").read()
            ct = "model/gltf-binary" if name.endswith(".glb") else "application/json"
            self.send_response(200); self.send_header("Content-Type", ct); self.send_header("Content-Length", str(len(data)))
            self.end_headers(); self.wfile.write(data); return
        return super().do_GET()

    def do_POST(self):
        if self.path != "/save":
            self.send_error(404); return
        n = int(self.headers.get("Content-Length", 0))
        if n > 50_000_000:
            self.send_error(413); return
        data = json.loads(self.rfile.read(n).decode("utf-8"))
        cut = "".join(ch for ch in str(data.get("cut") or "take") if ch.isalnum() or ch in "-_") or "take"
        os.makedirs(OUT, exist_ok=True)
        name = f"{cut}_{time.strftime('%m%d_%H%M%S')}.json"
        with open(os.path.join(OUT, name), "w", encoding="utf-8") as f:
            json.dump(data, f, ensure_ascii=False)
        s = data.get("samples") or []
        print(f"SAVED Art/Mocap/{name}  {s[-1][0] if s else 0:.1f}s  {len(s)} frames  lost {sum(1 for x in s if x[8])}", flush=True)
        body = json.dumps({"file": name}).encode()
        self.send_response(200); self.send_header("Content-Type", "application/json"); self.send_header("Content-Length", str(len(body)))
        self.end_headers(); self.wfile.write(body)

    def log_message(self, fmt, *args):
        if "/save" in str(args[0] if args else ""):
            return
        sys.stderr.write("%s\n" % (fmt % args))


def ips():
    out = set()
    try:
        for info in socket.getaddrinfo(socket.gethostname(), None, socket.AF_INET):
            out.add(info[4][0])
    except OSError:
        pass
    return sorted(i for i in out if not i.startswith("127."))


def main():
    https = "--https" in sys.argv
    srv = http.server.ThreadingHTTPServer(("0.0.0.0", PORT), H)
    if https:
        crt, key = os.path.join(HERE, "cert.pem"), os.path.join(HERE, "key.pem")
        if not os.path.exists(crt):
            subprocess.run(["openssl", "req", "-x509", "-newkey", "rsa:2048", "-nodes", "-days", "365", "-subj", "/CN=phone-mocap",
                            "-keyout", key, "-out", crt], check=True, capture_output=True)
        ctx = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); ctx.load_cert_chain(crt, key)
        srv.socket = ctx.wrap_socket(srv.socket, server_side=True)
    scheme = "https" if https else "http"
    print("폰 크롬에서 열 주소 (같은 네트워크의 것 하나):", flush=True)
    for ip in ips():
        print(f"  {scheme}://{ip}:{PORT}/", flush=True)
    print(f"저장 위치: {OUT}\n끄기: Ctrl+C", flush=True)
    srv.serve_forever()


if __name__ == "__main__":
    main()
