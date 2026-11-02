# LostSalvage

Unity **6000.3.27f2 (6.3 LTS)** 기반 2D 게임 프로젝트입니다.

## 시작하기

1. Unity Hub에서 위 에디터 버전을 설치합니다.
2. 저장소 루트를 프로젝트로 추가해 엽니다. 첫 실행 시 패키지와 Library 캐시가 생성됩니다.
3. `Assets/Scenes/SampleScene.unity`를 열고 Play를 실행합니다.

## 개발 기본 설정

- URP와 2D Renderer를 사용합니다. Graphics 기본 파이프라인과 모든 Quality 단계는 `Assets/Settings/UniversalRP.asset`을 참조합니다.
- 기본 카메라는 Orthographic이며 시작 씬은 빌드 목록에 등록되어 있습니다.
- 입력은 새 Input System을 사용합니다. 액션 에셋은 `Assets/Settings/InputSystem_Actions.inputactions`입니다. 입력 코드는 `UnityEngine.InputSystem` API를 기준으로 작성합니다.
- 2D Animation, Sprite, Tilemap 및 관련 도구가 이미 설치되어 있습니다.
- 새 C# 프로젝트의 기본 네임스페이스는 `LostSalvage`입니다. 실제 스크립트에서도 해당 네임스페이스를 사용합니다.
- Play 진입 시 Domain과 Scene을 다시 로드합니다. 정적 변수나 이벤트가 이전 실행에서 남는 문제를 줄이기 위한 기본값입니다.
- 에셋 직렬화는 Force Text, 버전 관리는 Visible Meta Files를 사용합니다.

## Git 작업

- `Assets`, `Packages`, `ProjectSettings`와 프로젝트 설정 파일을 커밋합니다.
- 에셋을 추가하거나 이동할 때 해당 `.meta`도 함께 커밋합니다. 이동은 Unity Project 창에서 수행하는 것을 권장합니다.
- `Library`, `Temp`, `Logs`, `UserSettings`, 빌드 결과와 IDE 생성 파일은 커밋하지 않습니다.
- Unity 버전은 `ProjectSettings/ProjectVersion.txt`, 패키지 버전은 `Packages/manifest.json`과 `Packages/packages-lock.json`으로 공유합니다.
- 커밋 전 Console 오류와 Play 동작을 확인합니다.

## 게임 방향이 정해진 뒤 결정할 설정

- 목표 플랫폼과 배포용 회사명 / Application Identifier
- 가로·세로 화면, 기준 해상도, UI 스케일
- 픽셀 아트 여부에 따른 Pixels Per Unit, 필터링, Pixel Perfect Camera
- 횡스크롤·탑다운 방식에 따른 Physics 2D 중력, 레이어와 충돌 행렬
- 캐릭터와 배경에 필요한 Sorting Layers

이 항목은 게임 규칙이 정해지면 함께 설정합니다.
