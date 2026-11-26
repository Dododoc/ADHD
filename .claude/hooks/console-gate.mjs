// 스크립트를 고친 뒤 Unity 콘솔을 확인하지 않으면 종료를 막는다.
//   node console-gate.mjs post  (PostToolUse) 스크립트 수정 → 표시 / 콘솔 확인 → 해제
//   콘솔 확인 = CLI `unity command console status|get` (11/26부터 기본) 또는 mcp__unityMCP__read_console
//   node console-gate.mjs stop  (Stop)        표시가 남아 있으면 종료 차단
import { existsSync, writeFileSync, rmSync } from "node:fs";
import { join } from "node:path";
import { readInput, projectDir, stateDir, isMain } from "./lib.mjs";

const SCRIPT_TOOLS = /^mcp__unityMCP__(create_script|script_apply_edits|apply_text_edits|manage_script|delete_script)$/;
const READ_ONLY_ACTIONS = new Set(["read", "get_sha", "validate"]);
const CLI_CONSOLE = /\bunity(\.exe)?\s+command\b[^\n]*\bconsole\s+(status|get)\b/;

export function checksConsole(input) {
  if (input.tool_name === "mcp__unityMCP__read_console") return true;
  if (/^(Bash|PowerShell)$/.test(input.tool_name || "")) return CLI_CONSOLE.test((input.tool_input || {}).command || "");
  return false;
}

export function touchesScript(input) {
  const tool = input.tool_name || "";
  const ti = input.tool_input || {};
  if (SCRIPT_TOOLS.test(tool)) return !READ_ONLY_ACTIONS.has(ti.action);
  if (/^(Edit|Write|MultiEdit)$/.test(tool)) return /\.cs$/i.test(ti.file_path || "");
  return false;
}

export function post(input, root) {
  const flag = join(stateDir(root), "needs_console");
  if (checksConsole(input)) { rmSync(flag, { force: true }); return "cleared"; }
  if (touchesScript(input)) { writeFileSync(flag, `${input.tool_name} ${new Date().toISOString()}\n`); return "marked"; }
  return "none";
}

export function stop(input, root) {
  if (input.stop_hook_active) return null; // 이미 한 번 막았으면 무한 반복 방지
  if (!existsSync(join(root, ".claude", "state", "needs_console"))) return null;
  return {
    decision: "block",
    reason: "C# 스크립트를 수정한 뒤 Unity 콘솔을 확인하지 않았습니다. `unity command console status --project-path <프로젝트>`(필요하면 `console get --level error`)로 컴파일 에러를 확인하고, 에러가 있으면 고친 뒤 끝내세요.",
  };
}

if (isMain(import.meta.url)) {
  const input = readInput();
  const root = projectDir(input);
  if (process.argv[2] === "stop") {
    const out = stop(input, root);
    if (out) process.stdout.write(JSON.stringify(out));
  } else {
    post(input, root);
  }
}
