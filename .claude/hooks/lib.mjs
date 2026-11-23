// 훅 공용 함수. 훅은 stdin으로 JSON을 받는다.
import { readFileSync, mkdirSync } from "node:fs";
import { join } from "node:path";
import { pathToFileURL } from "node:url";

export function readInput() {
  try { return JSON.parse(readFileSync(0, "utf8") || "{}"); } catch { return {}; }
}
export function projectDir(input) {
  return process.env.CLAUDE_PROJECT_DIR || input.cwd || process.cwd();
}
export function stateDir(root) {
  const d = join(root, ".claude", "state");
  mkdirSync(d, { recursive: true });
  return d;
}
export const toPosix = (p) => String(p ?? "").replace(/\\/g, "/");
export const isMain = (url) => process.argv[1] && url === pathToFileURL(process.argv[1]).href;
