---
name: unity-mcp-safe-ops
description: unityMCP(mcp__unityMCP__*)로 Unity 씬·스크립트·에셋을 다룰 때 따르는 안전 규칙. 타임아웃·브리지 끊김·중복 생성·컴파일 누락을 막는다. Unity 에디터를 MCP로 조작하는 모든 작업 전에 사용.
---

# unityMCP 안전 작업 규칙

실제로 겪은 사고에서 나온 규칙이다. 이유를 알고 따를 것.

## 시작할 때
- 첫 작업 전에 가벼운 호출(예: `read_console` 또는 `debug_request_context`)로 브리지가 살아 있는지 확인한다.
  도메인 리로드(스크립트 컴파일) 직후에는 브리지가 잠깐 끊기는 일이 잦다. 끊겼으면 몇 초 뒤 다시 확인한다.

## 호출을 나누는 규칙
- **오브젝트 생성과 씬 저장은 별도 호출로 한다.** 한 번에 묶었다가 4분 타임아웃이 난 적이 있다.
- 무거운 작업(대량 생성, 여러 씬)은 `batch_execute`로 묶지 말고 하나씩 순서대로 한다.
- 여러 씬을 다룰 때는 한 번에 한 씬만 연다.

## 타임아웃이 났을 때
- **바로 재시도하지 않는다.** 타임아웃이어도 실제로는 반영됐을 수 있다. 재시도하면 오브젝트·코드가 두 번 들어간다.
- 먼저 확인한다: 스크립트는 `find_in_file`, 오브젝트는 `find_gameobjects`, 에셋은 `manage_asset` 검색.
- 반영 안 된 것만 다시 한다.

## 스크립트 수정
- 메서드나 클래스 단위 수정은 `script_apply_edits`의 `replace_method`(className + methodName 지정)를 먼저 쓴다.
  앵커(주변 문자열) 기반 수정은 앵커가 여러 군데 있으면 엉뚱한 곳이 바뀐다.
- 파일 전체를 새로 쓸 때는 `File.WriteAllText` 후 `AssetDatabase.Refresh()`.
- `execute_code`가 codedom 컴파일러를 쓸 때: 타입은 `UnityEngine.GameObject`처럼 전체 이름으로, 로컬 함수(local function)는 쓰지 않는다.
- 수정 뒤에는 **항상 `read_console`로 컴파일 에러를 확인**하고, 에러가 있으면 고친 다음 다시 확인한다.

## 씬·프리팹
- 씬 저장이 자꾸 타임아웃 나면, 씬 파일 직접 수정 + `AssetDatabase.Refresh()`가 더 빠르고 안전할 때가 있다.
- 프리팹 수정은 `PrefabUtility.LoadPrefabContents` → 수정 → `SaveAsPrefabAsset` → `UnloadPrefabContents` 순서.

## 렌더링 관련 실수 방지
- VFX·파티클은 `sortingLayerName`을 명시한다. 기본값으로 두면 그리는 순서가 꼬인다.
