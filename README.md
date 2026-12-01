# LostSalvage

Unity **6000.3.27f2 (6.3 LTS)**로 만든 백룸 레벨 0 기반 3D 1인칭 생존 게임입니다.

## 실행 방법

1. Unity Hub에서 프로젝트 폴더를 엽니다. 첫 실행에는 패키지와 Library 캐시가 생성됩니다.
2. `Assets/Scenes/BackroomsLevel0.unity`를 열고 Play를 실행합니다.
3. 메인 메뉴에서 쉬움 또는 어려움을 선택하고 **게임 시작**을 누릅니다.

탐험 씬을 편집 중이어도 Play는 안전실 씬에서 시작합니다.

## Windows 배포 빌드

배포 파일은 `Builds/LostSalvage-Windows.zip`입니다. ZIP 전체를 압축 해제한 뒤 `LostSalvage/LostSalvage.exe`를 실행합니다. Unity 설치는 필요하지 않습니다. EXE만 따로 전달하지 말고 데이터 폴더와 DLL이 포함된 ZIP을 함께 전달하세요. 실행 안내는 배포 폴더의 `실행 안내.txt`에 있습니다. 게임 종료는 Alt+F4입니다.

일반 Windows 64비트 빌드이며 개발자용 아이템 지급 기능은 제외합니다. 빌드 결과와 검증 기록은 `Builds/Reports`, ZIP의 SHA256은 `Builds/LostSalvage-Windows.sha256`에 있습니다. `Builds`는 Git에서 제외됩니다. 소스 수정 후에는 Unity의 File > Build Profiles에서 Windows를 선택하고 Development Build를 끈 상태로 다시 빌드해야 실행 파일에도 반영됩니다.

## 플레이 방법

- 안전실 문을 통해 탐험 구역으로 나가 재료를 수집하고 같은 문으로 돌아옵니다.
- 재료는 한 번에 15개까지 들 수 있으며, 10개 이상 소지하면 달리기가 느려집니다.
- 안전실 상자에 쉬움 **20개**, 어려움 **30개**를 보관한 뒤 엘리베이터를 수리하고 탑승하면 탈출합니다.
- 두 몬스터는 벽에 가려지지 않은 20m 안의 플레이어를 감지합니다. HOWLER는 4.3m/s, Smiler는 3.5m/s로 추격합니다. HOWLER는 추격 중 주기적으로 포효하며, 10초 추격 후 3초 대기하고 다시 활동합니다. Smiler는 손전등을 연속 1초 비추면 도망갑니다.
- 몬스터에게 3회 피격하면 들고 있던 재료는 원래 위치로 돌아가고 안전실에서 다음 날을 시작합니다. 상자에 보관한 재료는 유지됩니다. 안전실 침대에서 휴식하면 체력과 배터리가 회복되고 날짜가 하루 증가합니다.
- 탐험 구역의 실제 플레이 시간이 7분 누적될 때마다 HOWLER와 Smiler가 한 마리씩 추가됩니다. 안전실 왕복으로 증원 수와 누적 시간이 초기화되지는 않으며, 휴식 등으로 다음 날이 되면 기본 6마리로 초기화됩니다.
- **Day 8이 되면 게임오버**이므로 Day 7이 끝나기 전에 탈출해야 합니다.
- 손전등은 켜진 시간 기준 60초 동안 사용하며 안전실 충전기에서 충전할 수 있습니다.
- 책상 위 가이드 북에서 E를 누르면 플레이 요약을 읽을 수 있고 ESC로 닫습니다.

## 조작

| 입력 | 기능 |
| --- | --- |
| WASD / 마우스 | 이동 / 시점 회전 |
| 왼쪽 Shift | 달리기 |
| E | 재료 줍기, 문·시설 이용, 가이드 읽기 |
| F | 손전등 켜기·끄기 |
| ESC | 일시정지, 가이드 닫기 |
| H | HUD 표시 전환 |

에디터와 개발 빌드에서 `?`(Shift + /)는 테스트용 재료를 최대 소지량 안에서 10개 지급합니다.

## 프로젝트 구성

- `Assets/Scripts`: 게임 진행, 이동, 아이템, 몬스터 AI, UI 코드
- `Assets/Editor`: 맵·가구·모델 배치 및 이동 경로 생성 도구. 게임 빌드에서는 제외됩니다.
- `Assets/Scenes/BackroomsLevel0.unity`: 안전실과 게임 시작 씬
- `Assets/Scenes/Level0Exploration.unity`: 탐험 구역. 플레이 중 추가로 불러옵니다.
- `Assets/Resources`: 실행 중 불러오는 UI, 아이템 프리팹, 메뉴 사진 등
- `Assets/Art`, `Assets/item`, `Assets/monster`: 사용 중인 재질·모델·원본 텍스처
- `Docs/Level0-3D.md`: 구현과 검증 기록

Unity 메뉴의 `Lost Salvage > Open Exploration Map`과 `Open Shelter`로 각 씬을 열어 편집할 수 있습니다. Scene에서 수정한 내용은 Ctrl+S로 저장합니다. 현재 게임과 연결되지 않은 이전 2D 시제품, 샘플 씬, 2D 템플릿과 이전 텍스처는 제거했습니다.

## 버전 관리

`Assets`, `Packages`, `ProjectSettings`와 프로젝트 설정 파일을 저장소에 포함합니다. 에셋과 해당 `.meta` 파일은 함께 관리합니다. `Library`, `Temp`, `Logs`, `UserSettings`, 빌드 결과와 IDE 생성 파일은 커밋하지 않습니다. Unity 버전은 `ProjectSettings/ProjectVersion.txt`, 패키지 버전은 `Packages/manifest.json`과 `packages-lock.json`으로 공유합니다.
