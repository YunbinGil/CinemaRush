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
- 가격·조리시간·확률 등 밸런스 수치는 코드에 하드코딩하지 않고 데이터(ScriptableObject)로 분리

## 하지 말 것

- `.meta` 파일, 씬·프리팹 파일을 텍스트로 직접 수정
- `ProjectSettings/`, `Packages/packages-lock.json` 직접 수정
- `Assets/Imported/` 안의 원본 에셋 직접 수정 (프리팹 Variant로 확장)
