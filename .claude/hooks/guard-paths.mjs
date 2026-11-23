// PreToolUse: Unity 생성 폴더 수정과 .meta 삭제를 막는다. 막을 때 exit 2 + stderr.
import { relative, isAbsolute, resolve } from "node:path";
import { readInput, projectDir, toPosix, isMain } from "./lib.mjs";

const BLOCKED_DIRS = ["Library/", "Temp/", "Logs/"];
const META_DELETE = /\b(rm|del|Remove-Item)\b[^|;&\n]*\.meta\b/i;

export function check(input, root) {
  const tool = input.tool_name || "";
  const ti = input.tool_input || {};
  if (/^(Edit|Write|MultiEdit)$/.test(tool) && ti.file_path) {
    const abs = isAbsolute(ti.file_path) ? ti.file_path : resolve(root, ti.file_path);
    const rel = toPosix(relative(root, abs));
    if (rel.startsWith("..")) return null;
    const hit = BLOCKED_DIRS.find((d) => rel.startsWith(d));
    if (hit) return `${hit} 는 Unity가 자동 생성하는 폴더라 수정할 수 없습니다.`;
  }
  if (/^(Bash|PowerShell)$/.test(tool) && META_DELETE.test(ti.command || "")) {
    return ".meta 파일 삭제는 금지입니다. 에셋을 지우려면 Unity(AssetDatabase.DeleteAsset)로 지우세요.";
  }
  return null;
}

if (isMain(import.meta.url)) {
  const input = readInput();
  const reason = check(input, projectDir(input));
  if (reason) { process.stderr.write(reason); process.exit(2); }
}
