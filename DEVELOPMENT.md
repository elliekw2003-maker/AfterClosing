# AfterClosing 개발 안내

## 현재 기준

- 내부 코드명: `AfterClosing`
- Unity: `6000.3.18f1`
- 렌더 파이프라인: Universal Render Pipeline `17.3.0`
- 카메라: Cinemachine `3.1.5`
- 입력: Unity Input System `1.19.0`
- 현재 완료 범위: Milestone 5 — 마감원·회수차 AI, 분류 스캔, 포획·포장·운송·구조

게임 코드는 `Assets/_Game` 아래에만 추가한다. Unity 템플릿이 만든 `Assets/Settings`,
`Assets/InputSystem_Actions.inputactions`, `Assets/Scenes/SampleScene.unity`는 보존한다.

원래 프로젝트 경로는 길어서 Windows 경로 길이 제한과 충돌할 수 있다. Unity Editor와 배치
명령에서는 같은 프로젝트를 가리키는 짧은 경로
`C:\Users\user\Documents\Codex\AfterClosing`을 사용한다.

## 현재 실행 흐름

```text
Boot.unity
  └─ GameBootstrap + StartupSceneLoader
       └─ VerticalSlice.unity
            ├─ CharacterController 기반 Player
            ├─ Cinemachine 3인칭 Camera
            ├─ 회색 박스 이동·맨틀 시험장
            ├─ Prototype Button
            ├─ Prototype Pickup Cube
            ├─ StorePhaseDirector + StoreScheduleEventDispatcher
            ├─ 순차 통로 조명 + 비상등
            ├─ 직원용 문
            ├─ 인간 발 + 쇼핑카트 통과 이벤트
            ├─ 9V 건전지 + 2개 CarryHandle
            ├─ 적재·하역 가능한 MiniCart
            ├─ BatteryGeneratorSocket
            ├─ 플레이어·상품 분류 라벨과 규칙 판정
            ├─ Toy Aisle StoreZone + DisplayZone + ReturnRoute
            ├─ 배터리 StockSlot + StockLedger + ZoneAlert
            ├─ NavMesh 기반 Auditor + RecoveryCart 순찰
            ├─ 플레이어 소음·시야·분류 스캔
            ├─ 포획·PlayerPackage·반품 케이지·동료 구조
            └─ 단계·운반·분류·경계 HUD + 안내방송 자막 + Debug Panel
```

Boot는 Build Settings의 다음 씬인 VerticalSlice를 로드한다. 빠른 시험에는 VerticalSlice를
직접 열어도 된다.

## 조작

| 기능 | 키보드·마우스 | 게임패드 |
|---|---|---|
| 이동 | `WASD` | 왼쪽 스틱 |
| 카메라 | 마우스 | 오른쪽 스틱 |
| 점프·맨틀 | `Space` | South 버튼 |
| 달리기 | `Left Shift` | 왼쪽 스틱 클릭 |
| 웅크리기 | `Left Ctrl` 또는 `C` | East 버튼 |
| 상호작용 | `E` | West 버튼 |
| 운반 물체 놓기 | `Q` | Right Shoulder |
| 라벨 선택 | `R` | D-pad Right |
| 선택 라벨 적용 | `F` | Left Trigger |

맨틀은 자유 등반이 아니라 `MantleAnchor`에서만 동작한다. 상호작용은 거리, 화면 중심
적합도, 시야 차폐를 함께 검사한다.

## 마트 시간과 디버그 조작

기본 일정은 `Assets/_Game/Data/StoreSchedules/VerticalSliceSchedule.asset`에 있다.

```text
Open 360초 → ClosingWarning 90초 → Closed 480초
```

M2에서는 Closed가 마지막 자동 단계다. 480초가 끝나도 Settlement로 자동 전환하지 않고,
이후 미션 시스템이 다음 상태를 결정하게 한다.

플레이 중 `F1`으로 디버그 패널을 열고 다음을 시험할 수 있다.

- Open, Warning, Closed 강제 전환
- 마트 시계 1x, 5x, 20x
- 전체 일정 재시작
- 최근 단계·안내방송 이벤트 확인
- 현재 분류·스캔 실패 이유·선택 라벨 확인
- 라벨 순환·적용·해제
- 경계 점수 추가·InventoryMismatch 강제·리셋
- 재고 장부 즉시 재검사

배속은 마트 시계에만 적용하며 `Time.timeScale`과 플레이어 물리는 변경하지 않는다.

## 대형 상품과 수레

장난감 코너의 `Battery9VLarge`는 Milestone 3의 대표 대형 상품이다. 손잡이에 가까이
가서 `E`를 누르면 잡고, `Q`로 놓는다. 한 명이 들면 이동 속도가 낮아지며 두 손잡이를
사용하는 공동 운반 데이터 구조는 마련되어 있다. 실제 두 번째 플레이어 연결은 Milestone 7
로컬 협동에서 활성화한다.

운반은 자유 Joint 체인 대신 손잡이와 플레이어의 `CarryAnchor`에서 안정적인 목표 pose를
계산하는 반현실적 방식이다. `CarryableObject`가 FixedUpdate에서 키네마틱 본체를 이동하고,
비할당 BoxCast로 평행 이동 경로를 검사한다. 회전은 최대 4도 간격으로 자세를 샘플링해 긴
상품이 모서리로 벽을 통과하지 못하게 한다. 수레에 상품을 싣거나 내릴 때 충돌 외곽을 다시
수집하므로 적재된 건전지도 수레 sweep에 포함된다. 운반 중에는 해당 플레이어의
CharacterController와 상품 충돌만 임시로 무시하며 놓을 때 원복한다.

기본 흐름은 다음과 같다.

```text
선반의 건전지(OnShelf)
  → 손잡이를 잡고 운반(Carried)
  → 바닥에 놓기(Loose)
  → 수레 적재(OnCart)
  → 하역(Loose)
  → 발전기 소켓 설치(Installed, 종료 상태)
```

- 건전지를 들고 수레 적재점에서 `E`: 수레에 적재
- 적재된 수레의 적재점에서 `E`: 지정된 위치로 하역
- 수레 손잡이에서 `E`, 이후 `Q`: 수레 운반 시작·종료
- 뒤집힌 수레의 적재점에서 `E`: 마지막 안정 자세로 복구
- 건전지를 들고 발전기 소켓에서 `E`: ID 검증 후 설치

수레에 적재된 상품은 앵커에 고정되고 카트와의 충돌이 비활성화된다. 적재 질량은 수레의
표시 질량에 반영된다. 설치된 아이템은 다시 운반·적재할 수 없다. 마을 조명과 엘리베이터
연출 및 저장은 Milestone 6에서 `ItemInstalled` 이벤트에 연결한다.

## 분류 라벨과 재고 불일치

분류 라벨은 `ItemLifecycleState`와 독립적이다. 따라서 건전지가 `Carried` 또는 `OnCart`
상태여도 `ReturnItem` 라벨과 반품 경로 권한은 유지된다. 현재 프로토타입에는 다음 세 분류가
있다.

- `Unregistered`: Open에서는 허용되지만 Closed/Settlement에서는 스캔 실패
- `DisplayItem`: Toy DisplayZone 안에서 정지·접지하고 상호작용/운반 중이 아닐 때 유효
- `ReturnItem`: ReturnRoute 안에서만 유효하며 고객센터 반품 케이지를 목적지로 가짐

`R`로 `DisplayItem`과 `ReturnItem`을 순환하고 `F`로 적용한다. 상품을 운반 중이면 해당
상품에, 아니면 플레이어 자신에게 적용된다. 라벨은 각각 60초·90초 뒤 만료되며 정확히 한 번
`Unregistered`로 돌아간다.

장난감 코너의 배터리는 물리적인 `StockSlot` 포함 여부로 추적한다. 슬롯을 벗어난 뒤 10초
유예 안에 복귀하면 사건이 취소된다. 유효한 `ReturnItem` 라벨과 `ReturnRoute`를 함께
만족하면 합법 반품 이동으로 인정한다. 라벨만 붙이고 경로 밖으로 나가면 다시 유예·불일치
판정이 시작된다. 설치된 배터리는 `ExemptInstalled` 종단 상태가 되어 장부와 경계 사건에서
제외된다.

경계도는 같은 불일치를 매 프레임 중복 가산하지 않고 안정적인 source ID로 사건을 한 번만
연다. 점수 임계값은 `Clear → Verification → AisleLockdown → InventoryMismatch →
FullSettlement` 순이며, 감쇠 시 임계값 주변에서 흔들리지 않도록 히스테리시스를 사용한다.

## 마감원, 회수차와 구조

`StoreAiPhaseBinder`는 Open·ClosingWarning에서 AI를 휴면시키고 Closed·Settlement에서
활성화한다. 바인더가 비활성화되거나 마트가 다시 열리면 진행 중인 운송을 멈추고, 포장된
플레이어는 즉사·삭제하지 않고 현 위치의 `AwaitingRescue` 상태로 안전하게 내려놓는다.

마감원은 다음 상태를 명시적으로 전환한다.

```text
Dormant → Patrol
  ├─ InvestigateNoise → SearchArea
  ├─ InspectMismatch → SearchArea
  └─ ScanTarget → ApproachTarget → CaptureTarget → TransportTarget
                                            └────→ ReturnToRoute → Patrol
```

- 유효한 `DisplayItem`은 자동 표적 후보에서 제외해 다른 미등록 플레이어 탐지를 막지 않는다.
- 유효한 `ReturnItem`은 공격적 추격 대신 반품 운송 대상으로 처리한다.
- 접근·포획 직전 분류를 다시 판정하므로 중간에 유효한 전시 상태가 되면 포획을 취소한다.
- 획득한 표적의 시야를 잃으면 짧은 유예 후 마지막 위치를 수색한다.
- NavMesh 경로가 부분·실패 상태이거나 제한 시간을 넘기면 상태를 복구해 영구 교착하지 않는다.

포획된 플레이어는 활성 GameObject와 카메라 표현을 유지한 채 투명 `PlayerPackage` 앵커에
동기화된다. 회수차 또는 마감원이 운송할 수 있고, 동료는 포장 상호작용으로 구조한다. 구조
완료 시 구조자의 거리·포획 상태를 다시 검사하며, 플레이어를 포장 콜라이더 밖의 Release
Anchor로 옮긴 다음 입력·이동·상호작용을 복원한다. 모든 플레이어가 구조 불가능해지기
전에는 포획 자체로 미션을 실패시키지 않는다.

회수차는 포장된 플레이어뿐 아니라 유효한 `ReturnItem` 라벨과 `ReturnRoute` 권한을 가진
대형 상품도 자동 수거한다. 상품은 Cargo Anchor에 안정적으로 고정되고 고객센터 반품
케이지에서 다시 `Loose` 상태로 내려온다.

## 어셈블리 의존 방향

```text
AfterClosing.Core
  └─ AfterClosing.Gameplay (+ Unity.InputSystem)
       ├─ AfterClosing.AI
       ├─ AfterClosing.UI (+ Unity.TextMeshPro)
       └─ AfterClosing.Networking

AfterClosing.Editor
  └─ Core + Gameplay + AI + UI + AI Navigation + Cinemachine + InputSystem + TextMeshPro

AfterClosing.Tests.EditMode
  └─ Core + Gameplay + AI + InputSystem

AfterClosing.Tests.PlayMode
  └─ Core + Gameplay + AI + AI Navigation + Cinemachine
```

Gameplay은 Cinemachine 타입을 직접 참조하지 않는다. `PlayerCameraController`는 카메라
타깃만 회전시키고 Cinemachine 구성은 Scene Builder와 씬에 격리했다. `GameBootstrap`은
범용 서비스 로케이터가 아니라 시간 소스만 조립하는 작은 composition root다.

## 프로젝트 설정 및 씬 생성

Unity Editor 메뉴:

1. `Tools > After Closing > Setup Project`
2. `Tools > After Closing > Build Vertical Slice Scene`
3. `Tools > After Closing > Validate Project`

Setup은 필수 폴더·레이어·Boot 실행 흐름·Build Settings를 복구한다. Scene Builder는
`__GeneratedVerticalSlice` 마커 아래의 프로토타입 오브젝트만 교체하며, 생성 루트 밖의
사용자 오브젝트는 보존한다. 사용자 소유 카메라가 있으면 중복 생성하지 않고 중단한다.

Scene Builder를 다시 실행하면 생성 루트 아래의 직접 편집은 사라질 수 있다. 보존해야 하는
사용자 오브젝트는 생성 루트 밖에 둔다.

Validate는 파일을 변경하지 않고 다음을 검사한다.

- 필수 폴더, 씬, 레이어와 Build Settings 순서
- Boot의 `GameBootstrap` 및 `StartupSceneLoader`
- asmdef 참조와 플랫폼 설정
- 프로젝트 전용 입력 맵·액션·바인딩
- Vertical Slice 일정 에셋의 단계별 방송·조명·장치 채널
- M2 전역 컴포넌트와 교통 이벤트의 정확한 씬 수량
- M3 아이템 데이터, 9V 건전지 프리팹과 월드 프리팹 연결
- 플레이어 운반 컨트롤러, 손잡이, 수레, 적재점, 발전기 소켓과 운반 HUD 수량
- M4 분류 데이터 3종의 ID·지속 시간·권한·목적지
- 플레이어/상품 분류 컨트롤러, 라벨 적용기, 진열·반품·마트 구역의 정확한 씬 수량
- 배터리 StockSlot·StockLedger·ZoneAlert와 분류/경계 HUD 수량
- Auditor archetype, PlayerPackage 프리팹과 영구 NavMesh 자산의 필수 설정
- 마감원·회수차·순찰 경로·소음 시스템·단계 바인더·AI 디버그 패널의 정확한 씬 수량
- 중복 ScriptableObject ID 기반

Scene Builder는 기존 `AuditorBasic` 튜닝과 현재 스키마의 PlayerPackage·Battery 프리팹을
덮어쓰지 않는다. NavMesh는 기존 자산 객체에 새 베이크 결과를 복사해 GUID를 유지한다.
모든 순찰 구간과 복귀 목적지의 완전한 경로도 씬 저장 전에 검사한다.

## 배치 명령

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.18f1\Editor\Unity.exe'
$project = 'C:\Users\user\Documents\Codex\AfterClosing'

& $unity -batchmode -quit -projectPath $project `
  -executeMethod AfterClosing.Editor.ProjectSetup.PrototypeProjectSetup.RunFromCommandLine `
  -logFile '<setup 로그 경로>'

& $unity -batchmode -quit -projectPath $project `
  -executeMethod AfterClosing.Editor.SceneBuilding.VerticalSliceSceneBuilder.RunFromCommandLine `
  -logFile '<scene-builder 로그 경로>'

& $unity -batchmode -quit -projectPath $project `
  -executeMethod AfterClosing.Editor.Validation.AfterClosingProjectValidator.RunFromCommandLine `
  -logFile '<validation 로그 경로>'

& $unity -batchmode -projectPath $project -runTests `
  -testPlatform EditMode -runSynchronously `
  -testResults '<EditMode 결과 XML>' -logFile '<EditMode 로그>'

& $unity -batchmode -projectPath $project -runTests `
  -testPlatform PlayMode `
  -testResults '<PlayMode 결과 XML>' -logFile '<PlayMode 로그>'
```

PlayMode 테스트에는 `-runSynchronously`를 사용하지 않는다. Test Framework가 플레이 모드로
진입하지 못해 멈출 수 있다. 테스트 성공은 프로세스 종료 코드뿐 아니라 결과 XML의 테스트
수와 실패 수로 판단한다.

## Milestone 5 수동 확인

- Boot에서 실행했을 때 VerticalSlice로 전환되는지 확인
- 키보드·마우스와 게임패드 이동·카메라·점프·웅크리기·상호작용 확인
- 낮은 상자에서는 맨틀되고 높은 상자에서는 임의 등반되지 않는지 확인
- 카메라가 벽과 플레이어 모델을 관통하지 않는지 확인
- 버튼과 큐브의 프롬프트가 거리·시야에 따라 나타나고 사라지는지 확인
- 낙하 시 스폰 지점으로 복귀하는지 확인
- Open에서 통로 조명, 장난감 시연 장치, 인간 발·카트 이벤트가 작동하는지 확인
- ClosingWarning에서 방송 자막과 카운트다운이 나오고 먼 통로부터 조명이 낮아지는지 확인
- Closed에서 통로 조명이 꺼지고 붉은 비상등과 직원용 문이 활성화되는지 확인
- Closed에서 인간 발과 쇼핑카트 신규 통과가 중단되는지 확인
- Open 재시작 후 문, 조명, 시연 장치와 교통 상태가 원복되는지 확인
- F1 패널의 1x·5x·20x가 플레이어 속도에는 영향을 주지 않는지 확인
- 장난감 코너 건전지의 양쪽 손잡이에 상호작용 프롬프트가 표시되는지 확인
- `E`로 건전지를 잡으면 한 명 운반 속도가 낮아지고 `Q`로 안전하게 놓이는지 확인
- 건전지를 들고 벽으로 이동해도 벽을 관통하거나 물리가 폭발하지 않는지 확인
- 건전지를 수레에 적재하면 흔들리지 않고 카트와 함께 이동하는지 확인
- 수레에서 건전지를 하역하면 지정된 하역 위치에서 자유 물리로 돌아오는지 확인
- 수레를 뒤집고 복구했을 때 마지막 안정 위치 부근에서 똑바로 서는지 확인
- 수레 손잡이를 잡아 이동하고 놓은 뒤 CharacterController 충돌이 정상 복원되는지 확인
- 건전지만 발전기 소켓에 설치되고 설치 후 다시 잡히지 않는지 확인
- 운반 HUD가 상품명, 운반 인원, 시각 질량과 조작 안내를 표시하는지 확인
- Open에서 미등록 플레이어가 허용되고 Closed에서 `UNREGISTERED AFTER CLOSING`으로 표시되는지 확인
- `R`로 Display/Return 라벨이 순환되고 `F`가 자신 또는 운반 중인 건전지에 적용되는지 확인
- Toy DisplayZone 안에서 멈춘 DisplayItem은 유효하고, 이동·점프·상호작용·운반 시 무효가 되는지 확인
- ReturnItem 상태로 지정 반품 경로에 들어가면 유효하고 경로 밖에서는 위치 불일치가 되는지 확인
- 배터리를 직접 슬롯 밖으로 옮긴 뒤 유예 시간이 끝나면 Stock mismatch와 Alert가 한 번만 상승하는지 확인
- Open에서 유예가 끝나도 재고 상태만 Mismatched가 되고 Alert는 열리지 않으며, Closed 진입 시 현재 불일치 사건이 정확히 한 번 열리는지 확인
- 해결되지 않은 재고 사건이 열린 동안 긴 시간이 지나도 해당 사건 기여도 아래로 Alert가 감쇠하지 않는지 확인
- 배터리를 슬롯에 돌려놓으면 사건이 닫히고, 다시 꺼내면 새 사건이 열리는지 확인
- ReturnItem 라벨을 붙인 배터리가 ReturnRoute 안에서는 합법 이동으로 처리되는지 확인
- ReturnItem 라벨이 만료되는 즉시 컴포넌트 Update 순서와 무관하게 합법 반품 권한이 사라지는지 확인
- 배터리를 발전기에 설치하면 Stock 상태가 ExemptInstalled가 되고 열린 사건이 닫히는지 확인
- 분류 HUD가 현재/선택 라벨·남은 시간·실패 이유를 텍스트로 표시하는지 확인
- Alert HUD가 구역·단계·점수·불일치·열린 사건 수를 색상 없이도 읽을 수 있게 표시하는지 확인
- Open과 ClosingWarning에서 마감원·회수차가 Dormant인지 확인
- Closed 진입 시 두 AI가 활성화되고 각 순찰 경로를 따라 이동하는지 확인
- 걷기·달리기·착지·상호작용 소음에 마감원이 조사 상태로 전환하는지 확인
- 유효한 DisplayItem으로 정지하면 마감원이 지나가고, 스캔 중 움직이면 추적하는지 확인
- 유효한 전시품 옆에 미등록 플레이어가 있을 때 미등록 플레이어를 우선 탐지하는지 확인
- 시야를 끊으면 마지막 확인 위치를 수색한 뒤 순찰로 복귀하는지 확인
- 포획 준비 동작 동안 도망칠 시간이 있고 순간이동 즉시 포획이 발생하지 않는지 확인
- 포획된 플레이어가 활성 상태와 제한된 카메라를 유지하고 포장에 동기화되는지 확인
- 포장된 플레이어가 팀 신호를 보낼 수 있고 다른 플레이어가 구조할 수 있는지 확인
- 구조 완료 후 포장 밖 안전 지점에서 이동·입력·상호작용이 모두 복원되는지 확인
- ReturnItem 플레이어와 건전지가 회수차를 통해 고객센터 케이지로 운송되는지 확인
- AI 운송 중 Open으로 되돌리거나 경로를 막아도 대상이 구조 가능한 상태로 남는지 확인
- 개발 빌드 AI 패널에서 단계 바인더·마감원·회수차 상태와 위치가 갱신되는지 확인
- Scene Builder 반복 실행 후 Camera, AudioListener, Player가 중복되지 않는지 확인
- Scene Builder 반복 실행 전후 NavMesh GUID와 AI/포장 프리팹 튜닝이 유지되는지 확인
- Validate 결과에 Error와 Warning이 없는지 확인
- EditMode 101개와 PlayMode 47개 테스트가 모두 통과하는지 확인

## 알려진 제한

- 픽업 큐브는 파이프라인 검증용이며 정식 인벤토리는 아직 없다.
- 자유 등반과 로프 이동은 구현하지 않았다.
- 두 명이 서로 다른 손잡이를 잡는 데이터 구조는 있으나 실제 두 번째 로컬 플레이어는 Milestone 7 범위다.
- 발전기 설치는 현재 아이템 상태와 이벤트까지만 처리하며 마을 조명·엘리베이터·저장은 Milestone 6 범위다.
- 현재 버티컬 슬라이스는 플레이어 1명, 마감원 1기, 회수차 1기를 배치한다. 실제 동료 구조 플레이는 Milestone 7 로컬 협동에서 확장한다.
- 마감원·회수차 외형, 포획·포장 애니메이션과 업무 음성은 기능 검증용 프리미티브·자막이다.
- 구조 상호작용은 지연 완료와 거리 재검증을 지원하지만 최종 Hold UI와 진행 원형은 아직 없다.
- 뒤집힌 수레는 마지막 안정 위치로 복구하며, 이후 그 위치에 새 장애물이 생긴 동적 상황의 배치 공간 검사는 아직 하지 않는다.
- 인간 발과 쇼핑카트는 현재 스크립트된 프로토타입 위험물이며 피해 시스템은 없다.
- 안내방송은 실제 음성 대신 임시 전자음과 영문 프로토타입 자막을 사용한다.
- Netcode for GameObjects와 Steam 통합은 아직 설치하지 않는다.
- 프로토타입 그래픽과 TMP UI는 기능 검증용 임시 자산이다.
