// SessionStart: 작업 시작 시 현재 상태를 Claude에게 알려 준다 (stdout이 컨텍스트에 들어간다).
import { existsSync, readFileSync } from "node:fs";
import { join } from "node:path";
import { execFileSync } from "node:child_process";
import { readInput, projectDir, isMain } from "./lib.mjs";

function git(root, args) {
  try { return execFileSync("git", args, { cwd: root, encoding: "utf8", stdio: ["ignore", "pipe", "ignore"] }).trim(); } catch { return ""; }
}

export function brief(root) {
  const lines = ["## 세션 브리핑"];
  const branch = git(root, ["rev-parse", "--abbrev-ref", "HEAD"]);
  if (branch) {
    const status = git(root, ["status", "--short"]).split("\n").filter(Boolean);
    lines.push(`- git: ${branch} 브랜치, 변경 파일 ${status.length}개`);
    status.slice(0, 10).forEach((s) => lines.push(`  ${s}`));
  }
  const dlog = join(root, "Docs", "DESIGN_LOG.md");
  if (existsSync(dlog)) {
    const todo = readFileSync(dlog, "utf8").split("\n").filter((l) => l.startsWith("|") && l.includes("구현 예정"));
    if (todo.length) {
      lines.push(`- DESIGN_LOG에서 구현 예정인 항목 ${todo.length}개:`);
      todo.slice(0, 5).forEach((r) => lines.push(`  ${r.split("|").slice(1, 3).map((c) => c.trim()).join(": ")}`));
    }
  }
  if (existsSync(join(root, ".claude", "state", "needs_console"))) {
    lines.push("- 경고: 지난 세션에서 스크립트 수정 후 콘솔 확인이 안 됐습니다. read_console부터 하세요.");
  }
  lines.push("- 첫 작업 전에 unityMCP 브리지가 살아 있는지 가벼운 호출로 확인하세요.");
  return lines.join("\n");
}

if (isMain(import.meta.url)) {
  process.stdout.write(brief(projectDir(readInput())));
}
