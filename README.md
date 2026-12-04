# MindTrekking Core System

MBCT(마음챙김 기반 인지치료) 기반 청소년 마음챙김 시리어스 게임 **MindTrekking(gDTi)** 의 코어 시스템 코드입니다.
성균관대 LAMDA Lab에서 10명·5개 팀이 함께 개발한 Unity 프로젝트(2026.01 – 2026.04) 중,
제가 속한 **A팀(코어 시스템, 2인)** 이 설계·구현한 부분만 공개합니다.

> 전체 Unity 프로젝트와 다른 팀(UI · AI/NPC · 사운드/연출 · 맵/통합)의 코드, 에셋은 포함하지 않습니다.
> 따라서 이 저장소만으로는 빌드되지 않습니다.

## 역할

| 파일 | 내용 | 담당 |
|---|---|---|
| `Scripts/GameManager.cs` | 1~8회기 게임 흐름과 상태를 관리하는 싱글톤 최상위 관리자 | 장준서 |
| `Scripts/SceneLauncher.cs` | Environment 씬을 유지한 채 회기 씬만 교체하는 Additive Scene Loading | 장준서 |
| `Scripts/CoreInterfaces.cs` | 전 팀이 공유하는 공통 규약(Enum · 데이터 레코드 · 인터페이스) | 장준서 · 팀원 공동 |
| `LocalSessionDataManager.cs` | 세션 데이터 기록·조회·JSON 저장 (`ISessionDataManager` 구현) | 팀원 담당 — 이 저장소에는 포함하지 않음 |

## 설계

10명이 동시에 개발하면서도 서로의 구현을 몰라도 붙일 수 있도록 **인터페이스 기반 설계**를 택했습니다.

```
CoreInterfaces.cs (공통 규약)
 ┣ ISessionDataManager  ← 구현: LocalSessionDataManager   / 사용: AI 팀(프롬프트), UI 팀(선택 결과 저장)
 ┗ IDialoguePresenter   ← 구현: UI 팀 대화창             / 사용: AI 팀(응답 텍스트 전달)

GameManager  ── "무엇을 로드할지" 결정
 ┗ SceneLauncher  ── "어떻게 로드할지" 실행
```

- **GameManager**: `StartGame()` → `GoToNextSession()` → `EndGame()`으로 8회기를 진행하고, 종료 시 세션 데이터를 저장합니다.
  씬이 바뀌어도 유지되는 싱글톤이며, 다른 팀은 `CurrentSession`, `CurrentFlowState`만 읽습니다.
- **SceneLauncher**: Environment 씬이 없으면 먼저 로드 → 이전 회기 씬 언로드 → 새 회기 씬 Additive 로드 →
  Active Scene 지정 → GameManager에 로드 완료 통보 순서로 동작합니다. 다른 팀은 직접 호출하지 않고 `GameManager`를 거칩니다.
- **CoreInterfaces**: 감정(`EmotionType`), 게임 흐름(`GameFlowState`), 기록 단위(`SessionDataEntry`)를 Enum·클래스로 고정해
  팀 간 데이터 교환 방식을 한 파일에서 파악할 수 있게 했습니다. 이 파일은 전원 동의 후에만 수정하도록 협업 규칙을 두었습니다.

## 환경

Unity 6 · URP · C# · Unity Version Control
