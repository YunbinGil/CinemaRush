# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# CinemaRush

3D 1인칭 영화관 알바 + 일일 정산형 경영 시뮬레이터.

## 환경

- Unity 6000.7.1f1, URP 3D (PC/Mobile 렌더 에셋 두 벌)
- 입력은 Input System (`Assets/InputSystem_Actions.inputactions`)
- Unity 스킬, Unity Pipeline 패키지 사용

## 폴더

- 스크립트: `Assets/Scripts/`
- 외부 에셋: `Assets/Imported/` (별도 git 저장소 `CinemaRush-Assets`, 루트 저장소에서 제외)
- 기획서: 프로젝트 파일의 「3D 영화관 알바+경영 시뮬레이터 통합 기획 및 밸런싱 시트.md」

## 확인 방법

- 코드 수정 후 `unity recompile --project-path .` → `unity command console get --project-path . --level error`
- 에러 0개를 확인한 뒤 완료 보고

## 작업 규칙

- 이슈마다 브랜치: `feature/<번호>-<slug>`, `fix/<번호>-<slug>`
- PR 본문에 `Closes #<번호>`. `master`에 직접 커밋하지 않음
- 커밋 메시지에 `Co-Authored-By: Claude …` 줄을, PR 본문에 "Generated with Claude Code" 문구를 붙이지 않는다. 커밋과 PR은 사용자 본인 이름으로만 남긴다
- 가격·조리시간·확률 등 밸런스 수치는 코드에 하드코딩하지 않고 데이터(ScriptableObject)로 분리
- UI는 uGUI(TMP)로 만든다. 오브젝트·레이아웃·스타일은 씬에 두고, 스크립트는 내용(텍스트·값·표시 여부)만 갱신한다. `OnGUI`/IMGUI나 코드로 UI 오브젝트를 생성하지 않는다(디버그용 임시 UI도 동일). 값이 바뀔 때만 갱신하고, 매 프레임 문자열을 새로 만들지 않는다
- 씬 오브젝트는 플레이 모드가 아닌 상태에서 만든다(플레이 모드에서 만든 것은 종료 시 사라짐)
- 손에 들 수 있는 아이템(`ItemData`의 Prefab에 `ItemPickup`)은 디버그 패널 「아이템 스폰」에 버튼이 자동으로 생긴다(`Assets/Editor/DebugItemMenuSync.cs`). 아이템을 추가하면 버튼을 확인하고 씬을 저장해 함께 커밋한다. 게임에서 만들 수 없는 아이템은 `DebugItemSpawner`의 Excluded에 넣고, 채우는 용기의 새 종류는 `DebugItemMenuSync`에 추가한다

## 하지 말 것

- `.meta` 파일, 씬·프리팹 파일을 텍스트로 직접 수정
- `ProjectSettings/`, `Packages/packages-lock.json` 직접 수정
- `Assets/Imported/` 안의 원본 에셋 직접 수정 (프리팹 Variant로 확장)
