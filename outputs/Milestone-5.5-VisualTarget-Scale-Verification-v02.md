# Milestone 5.5 — Visual Target Scale Verification v02

검증일: 2026-07-15  
Unity: 6000.3.18f1  
대상 FBX: `Assets/_Game/Art/Prototype/VisualTarget/Models/AC_VT_GameplayScale_v02.fbx`

## 결론

- **Scale Target 잠금 가능: YES**
- 다섯 대상 모두 실제 게임 기준 `CharacterController` 높이 1.6 대비 목표 오차 **±3% 이내**다.
- 가장 큰 오차는 Soda Can의 **0.219%**다.
- Unity Import Scale Factor, ImportedVisualTarget, 중첩 FBX 인스턴스, 비교용 Player reference는 모두 **Scale 1,1,1**이다.
- Unity 쪽 추가 스케일 보정은 적용하지 않았다.
- v01 FBX는 삭제하지 않았으며 바이너리 SHA-256도 유지됐다.

## v02 측정 결과

| 대상 | Unity Renderer Bounds 높이 | 실제 Player 대비 비율 | 목표 | 목표 대비 오차율 | ±3% 판정 |
|---|---:|---:|---:|---:|---|
| Blender Tinyfolk | 1.603448 m | 1.002155× | 1.00× | +0.216% | PASS |
| 9V Battery | 1.921794 m | 1.201121× | 1.20× | +0.093% | PASS |
| Floor Soda Can | 3.991229 m | 2.494518× | 2.50× | -0.219% | PASS |
| Floor Cereal Box | 8.005248 m | 5.003280× | 5.00× | +0.066% | PASS |
| Closer | 9.598677 m | 5.999173× | 6.00× | -0.014% | PASS |

허용 구간은 각각 Tinyfolk 0.97–1.03, Battery 1.164–1.236, Soda Can 2.425–2.575, Cereal Box 4.85–5.15, Closer 5.82–6.18이다. 누락된 bounds, 0 이하의 측정값 또는 이 구간을 벗어난 값은 빌더 검증 실패로 처리된다.

실제 게임 카메라(FOV 65°, CameraDistance 4)에서는 전체 선반 bounds가 한 화면에 들어오지 않았다(`FullShelfFitsGameCamera = false`). 프로젝트에는 독립된 Player 프리팹이 없으므로, 기존 v01 검증과 동일하게 실제 플레이어 설정의 `CharacterController` 높이 1.6, 반경 0.3, Player 태그/레이어를 가진 비교 reference를 사용했다. 게임플레이 PlayerRoot를 대체하지 않는다.

## FBX Import 설정

- Global Scale: `1`
- Use File Units: `true`
- Bake Axis Conversion: `false`
- Preserve Hierarchy: `true`
- Import Animation / Camera / Light / Collider / BlendShapes: `false`
- Animation Type: `None`
- Material Import Mode: `ImportStandard`
- Material Location: `InPrefab`
- 씬의 `ImportedVisualTarget`과 중첩 `AC_VT_GameplayScale_v02`는 Position 0,0,0 / Rotation 0,0,0 / Scale 1,1,1이다.

## 재질 Remap

소스 재질 **36/36**, 미매핑 **0**. v02의 36개 FBX 재질 식별자를 기존 Unity URP/Lit 임시 재질 8개에 정확히 다시 연결했다. 씬의 모든 imported Renderer도 이 8개 재질 외의 재질을 사용하지 않는지 검증한다.

| Unity 임시 재질 | 연결된 FBX 소스 수 |
|---|---:|
| StoreFloor | 2 |
| ShelfMetal | 3 |
| ProductCardboard | 7 |
| SodaCanMetal | 2 |
| BatteryPlastic | 6 |
| TinyfolkFabric | 8 |
| CloserVinyl | 6 |
| CloserApron | 2 |

## Open / Closed 캡처

- Open: `outputs/VisualTarget_v02_Open.png`
- Closed: `outputs/VisualTarget_v02_Closed.png`

Open/Closed 조명 색상·강도·배치는 v01 설정을 유지했다. 최초 자동 캡처에서는 즉시 `Camera.Render()` 과정에서 비활성 Closed 라이트 캐시가 한 프레임 남아 Open 이미지가 붉게 오염됐다. 캡처 시 각 rig의 `Light.enabled` 상태를 명시적으로 동기화하고 첫 렌더를 버리는 warm-up 절차를 추가한 뒤 재생성했다. 최종 Open은 따뜻한 영업 조명, Closed는 청록 비상광·붉은 spot·주황 안전광으로 확인했다.

## 테스트 결과

| 테스트 | 결과 | 결과 파일 |
|---|---:|---|
| EditMode 전체 | 128 / 128 PASS | `outputs/visual-target-v02-editmode-results.xml` |
| PlayMode 전체 | 47 / 47 PASS | `outputs/visual-target-v02-playmode-results.xml` |
| v02 Smoke Test builder validation | PASS | `outputs/visual-target-v02-build.log` |
| D3D11 preview render | PASS | `outputs/visual-target-v02-render.log` |

새 EditMode 테스트는 다섯 목표 비율 각각의 ±3% 상·하한 포함 여부, 범위 초과 실패, 상대 오차 계산, 잘못된 입력과 tolerance 거부를 검증한다.

## 격리 확인

아래 보호 대상은 작업 전후 SHA-256이 동일하다.

| 보호 대상 | SHA-256 |
|---|---|
| VerticalSlice.unity | `CA02196298659883B74C6E8F671F0691CC755FEB0DB5FD25915531754CD25478` |
| Battery9VLarge.prefab | `3FA73BE491D17945443C4666D43238FA2E179C201E4E2D81888C68F8CAB68574` |
| PlayerPackage.prefab | `5194BA2C8F0F4970DC24AA1434921628ED29E0DCC8BEEFDF8C0CA03FACA422D8` |
| StorePhaseDirector.cs | `15DBA496EAFBE931A50A7E9E57AABFF2B5CA58B0DA2AD0FA601C5CCA33F145D1` |
| AC_VT_GameplayScale_v01.fbx | `F29E9619454ADCA240ADF3EC720E300F72B6E12CE1BF9540D0DD310949CB818D` |
| AC_VT_GameplayScale_v02.fbx | `83E4B01980432C7717F8EE9F41C56293EC9C72F9CC884701871470D108341C13` |

Smoke Test 씬은 v02 FBX에 의존하고 v01 FBX에는 의존하지 않도록 자동 검증한다. v01 모델은 비교용으로 프로젝트에 그대로 남아 있다.

## 주요 생성·갱신 파일

- `Assets/_Game/Editor/SceneBuilding/VisualTargetSmokeTestBuilder.cs`
- `Assets/_Game/Scripts/Debug/VisualTargetScaleVerification.cs`
- `Assets/_Game/Tests/EditMode/VisualTargetScaleVerificationTests.cs`
- `Assets/_Game/Art/Prototype/VisualTarget/Models/AC_VT_GameplayScale_v02.fbx.meta`
- `Assets/_Game/Art/Prototype/VisualTarget/Prefabs/AC_VT_ImportedVisualTarget.prefab`
- `Assets/_Game/Art/Prototype/VisualTarget/Scenes/VisualTarget_SmokeTest.unity`
- `Assets/_Game/Art/Prototype/VisualTarget/Settings/VisualTargetSmokeTestData.asset`
- `outputs/VisualTarget_v02_Open.png`
- `outputs/VisualTarget_v02_Closed.png`

## 추가 Blender 보정

**스케일 관련 추가 Blender 보정은 필요 없다.** 현재 v02 값을 스케일 기준으로 잠그는 것이 적절하다. 이후 형태·실루엣·재질·조명 품질을 수정하더라도 다섯 기준 대상의 높이와 grounded placement는 유지해야 하며, Unity Import Scale 또는 씬 Transform Scale로 보정하지 않는다.

