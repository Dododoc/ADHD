"""Install pinned upstream weights without redistributing models in Git."""
import hashlib
import json
from pathlib import Path
import urllib.request

ROOT = Path(__file__).resolve().parent


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def main():
    manifest = json.loads((ROOT / 'downloads.json').read_text(encoding='utf-8'))
    for item in manifest['models']:
        path = ROOT / item['path']
        path.parent.mkdir(parents=True, exist_ok=True)
        if path.is_file() and digest(path) == item['sha256']:
            print('Verified:', item['path'])
            continue
        temporary = path.with_name(path.name + '.part')
        print('Downloading:', item['url'], flush=True)
        with urllib.request.urlopen(item['url'], timeout=120) as source, temporary.open('wb') as target:
            while block := source.read(1024 * 1024):
                target.write(block)
        if digest(temporary) != item['sha256']:
            raise ValueError('SHA256 mismatch: ' + item['path'])
        temporary.replace(path)


if __name__ == '__main__':
    main()
