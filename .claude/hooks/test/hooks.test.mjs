// 실행: node --test .claude/hooks/test/hooks.test.mjs
// 훅을 Claude Code와 같은 방식(stdin JSON, CLAUDE_PROJECT_DIR)으로 실행해 검사한다.
import { test } from "node:test";
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { mkdtempSync, mkdirSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const HOOKS = join(dirname(fileURLToPath(import.meta.url)), "..");
const newRoot = () => mkdtempSync(join(tmpdir(), "hk-"));
function run(script, input, root, ...args) {
  return spawnSync(process.execPath, [join(HOOKS, script), ...args], {
    input: JSON.stringify(input), encoding: "utf8",
    env: { ...process.env, CLAUDE_PROJECT_DIR: root },
  });
}

test("guard: Library 안 파일 수정은 막힌다", () => {
  const root = newRoot();
  const r = run("guard-paths.mjs", { tool_name: "Write", tool_input: { file_path: join(root, "Library", "x.txt") } }, root);
  assert.equal(r.status, 2);
  assert.match(r.stderr, /Library/);
});
test("guard: Assets 안 파일 수정은 통과", () => {
  const root = newRoot();
  const r = run("guard-paths.mjs", { tool_name: "Edit", tool_input: { file_path: join(root, "Assets", "A.cs") } }, root);
  assert.equal(r.status, 0);
});
test("guard: .meta 삭제 명령은 막힌다", () => {
  const root = newRoot();
  const r = run("guard-paths.mjs", { tool_name: "PowerShell", tool_input: { command: "Remove-Item Assets/A.cs.meta" } }, root);
  assert.equal(r.status, 2);
});

test("gate: .cs 수정 → 종료 차단, read_console → 종료 허용", () => {
  const root = newRoot();
  run("console-gate.mjs", { tool_name: "mcp__unityMCP__create_script", tool_input: { name: "Foo" } }, root, "post");
  let s = run("console-gate.mjs", {}, root, "stop");
  assert.equal(JSON.parse(s.stdout).decision, "block");
  run("console-gate.mjs", { tool_name: "mcp__unityMCP__read_console", tool_input: {} }, root, "post");
  s = run("console-gate.mjs", {}, root, "stop");
  assert.equal(s.stdout, "");
});
test("gate: CLI console status도 종료 허용", () => {
  const root = newRoot();
  run("console-gate.mjs", { tool_name: "Write", tool_input: { file_path: "Assets/C.cs" } }, root, "post");
  assert.equal(JSON.parse(run("console-gate.mjs", {}, root, "stop").stdout).decision, "block");
  run("console-gate.mjs", { tool_name: "Bash", tool_input: { command: "unity command console status --project-path D:/x" } }, root, "post");
  assert.equal(run("console-gate.mjs", {}, root, "stop").stdout, "");
});
test("gate: 관계없는 Bash 명령은 해제하지 않음", () => {
  const root = newRoot();
  run("console-gate.mjs", { tool_name: "Write", tool_input: { file_path: "Assets/D.cs" } }, root, "post");
  run("console-gate.mjs", { tool_name: "Bash", tool_input: { command: "echo console status" } }, root, "post");
  assert.equal(JSON.parse(run("console-gate.mjs", {}, root, "stop").stdout).decision, "block");
});
test("gate: manage_script read는 표시하지 않음", () => {
  const root = newRoot();
  run("console-gate.mjs", { tool_name: "mcp__unityMCP__manage_script", tool_input: { action: "read" } }, root, "post");
  assert.equal(run("console-gate.mjs", {}, root, "stop").stdout, "");
});
test("gate: stop_hook_active면 다시 막지 않음 (무한 반복 방지)", () => {
  const root = newRoot();
  run("console-gate.mjs", { tool_name: "Write", tool_input: { file_path: "Assets/B.cs" } }, root, "post");
  assert.equal(run("console-gate.mjs", { stop_hook_active: true }, root, "stop").stdout, "");
});

test("brief: 구현 예정 항목과 미확인 경고를 출력, git이 없어도 조용함", () => {
  const root = newRoot();
  mkdirSync(join(root, "Docs"));
  writeFileSync(join(root, "Docs", "DESIGN_LOG.md"),
    "| 항목 | 결정 | 이유 | 상태 |\n| --- | --- | --- | --- |\n| 점프 | 가변 점프 | 손맛 | 구현 예정 |\n| 피격 | 경직 0.5초 | 가독성 | 문서 반영 완료 |\n");
  mkdirSync(join(root, ".claude", "state"), { recursive: true });
  writeFileSync(join(root, ".claude", "state", "needs_console"), "x");
  const r = run("session-brief.mjs", {}, root);
  assert.match(r.stdout, /구현 예정인 항목 1개/);
  assert.match(r.stdout, /점프: 가변 점프/);
  assert.doesNotMatch(r.stdout, /피격/);
  assert.match(r.stdout, /콘솔 확인이 안 됐습니다/);
  assert.equal(r.stderr, "");
});
