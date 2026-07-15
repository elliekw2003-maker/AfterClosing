# Milestone 5.5 — Visual Target Unity Smoke Test

## Result

`AC_VT_GameplayScale_v01.fbx`를 실제 프로젝트의 URP, 실제 Player
CharacterController 크기, 실제 게임 카메라 설정으로 비교하는 독립 씬을 생성했다.

- Scene validation: PASS
- EditMode: 104 / 104 PASS
- PlayMode: 47 / 47 PASS
- Material remap: 36 / 36
- Full shelf visible in gameplay camera: No (intended)
- Gameplay scene/prefab mutation: None

## Created files

- `Assets/_Game/Art/Prototype/VisualTarget/Scenes/VisualTarget_SmokeTest.unity`
- `Assets/_Game/Art/Prototype/VisualTarget/Prefabs/AC_VT_ImportedVisualTarget.prefab`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/StoreFloor.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/ShelfMetal.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/ProductCardboard.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/SodaCanMetal.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/BatteryPlastic.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/TinyfolkFabric.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/CloserVinyl.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Materials/CloserApron.mat`
- `Assets/_Game/Art/Prototype/VisualTarget/Settings/CloserVinylNoise.asset`
- `Assets/_Game/Art/Prototype/VisualTarget/Settings/VisualTargetSmokeTestData.asset`
- `Assets/_Game/Scripts/Debug/VisualTargetLightingPreview.cs`
- `Assets/_Game/Scripts/Debug/VisualTargetScaleReadout.cs`
- `Assets/_Game/Scripts/Debug/VisualTargetSmokeTestData.cs`
- `Assets/_Game/Editor/SceneBuilding/VisualTargetSmokeTestBuilder.cs`
- `Assets/_Game/Tests/EditMode/VisualTargetLightingPreviewTests.cs`

## FBX import settings

- Global Scale: 1
- Use File Units: enabled
- Bake Axis Conversion: disabled
- Preserve Hierarchy: enabled
- Animation: disabled / None
- Cameras: disabled
- Lights: disabled
- Automatic colliders: disabled
- Material mode: Import Standard, In Prefab
- FBX scene instance: local position `(0,0,0)`, rotation identity, scale `(1,1,1)`
- FBX binary SHA-256: `F29E9619454ADCA240ADF3EC720E300F72B6E12CE1BF9540D0DD310949CB818D`

FBX binary는 변경하지 않았고 `.meta`의 import 설정과 external material remap만 변경했다.

## Material remap

36개 source material을 모두 다음 8개 URP/Lit 재질에 remap했다.

- Floor, Grout -> StoreFloor
- Shelf, ShelfBack, Rail -> ShelfMetal
- Cereal, CerealPanel, CerealText, Product colors -> ProductCardboard
- CanMetal, CanLabel -> SodaCanMetal
- Battery parts, Terminal, DarkPrint -> BatteryPlastic
- Tinyfolk parts, PriceTag -> TinyfolkFabric
- CloserVinyl 및 Closer 세부 파트 -> CloserVinyl
- CloserApron, CloserApronDark -> CloserApron

`CloserVinyl`은 높은 Smoothness(0.86), 베이지·회갈색 Base Color와 약한
procedural normal/noise를 사용한다. 붉은 rim은 재질 emission이 아니라 실제 Spot Light다.

## Lighting

### Open

- 6 warm ceiling Spot Lights
- intensity 1100, angle 104 degrees
- two lights use soft shadows
- warm Trilight ambient, intensity 1.05
- products, floor, and character colors are readable in the rendered Game Camera

### Closed

- 3 teal emergency Spot Lights: intensity 90, angle 78 degrees
- Closer red rim Spot: intensity 320, angle 52 degrees
- Narrow player red Spot: intensity 160, angle 27 degrees
- Weak rear orange safety Spot: intensity 55, angle 68 degrees
- cold Trilight ambient, intensity 0.5

`VisualTargetLightingPreview` owns only this isolated preview. It does not reference or modify
`StorePhaseDirector`. In Play Mode, keyboard/numpad `1` selects Open and `2` selects Closed.

## Scale measurement

Unity Renderer world bounds were measured against the actual gameplay CharacterController height
of 1.6 m. No scene-side scale correction was applied.

| Object | Unity height | Actual-player ratio | Intended ratio | Result |
|---|---:|---:|---:|---|
| Blender Tinyfolk | 1.395 m | 0.872x | 1.0x | 12.8% shorter |
| 9V Battery | 1.714 m | 1.071x | 1.2x | 10.8% below target |
| Soda Can | 3.640 m | 2.275x | 2.5x | 9.0% below target |
| Cereal Box | 6.100 m | 3.813x | 5.0x | 23.8% below target |
| Closer | 7.263 m | 4.539x | 6.0x | 24.4% below target |

The real gameplay controller is about 14.7% taller than the Blender Tinyfolk. The visual target is
internally coherent around its 1.395 m Tinyfolk, but cereal and Closer especially need Blender-side
scale revision before production modeling.

To hit the requested ratios while keeping Unity import scale at 1, revise the Blender source nodes
approximately as follows: Tinyfolk +14.7%, Battery +12.0%, Soda Can +9.9%, Cereal Box +31.1%, and
Closer +32.2%. Re-export and rerun this same smoke test instead of compensating with Unity instance
scale.

## Camera comparison

- Camera FOV: 65 degrees
- Near/Far: 0.05 / 200
- Cinemachine distance: 4 m
- Shoulder offset: `(0.45,-0.25,0)`
- Vertical arm: 0.25
- Camera side: 0.65
- Full shelf inside viewport: false (pass)

The smoke scene uses a static comparison CharacterController and capsule. It does not instantiate
or replace the real PlayerRoot because the project currently creates PlayerRoot from the gameplay
scene builder instead of a standalone Player prefab.

## Game View manual checks

1. Open `VisualTarget_SmokeTest.unity` and enter Play Mode.
2. Press `1`: verify warm retail lighting, readable product colors, and soft shadow separation.
3. Press `2`: verify teal navigation light, red player spot, orange rear safety light, and readable floor.
4. Compare the Blender Tinyfolk beside the 1.6 m actual-player capsule.
5. Confirm the shelf reads as a large partial structure rather than fitting fully in frame.
6. In Scene View, inspect the Closer from its red-rim side to evaluate vinyl highlight response.
7. Use the Game View overlay to read measured scale ratios and remap count.

## Isolation proof

- `VerticalSlice.unity` SHA-256 remains
  `CA02196298659883B74C6E8F671F0691CC755FEB0DB5FD25915531754CD25478`.
- `PlayerPackage.prefab` remains
  `5194BA2C8F0F4970DC24AA1434921628ED29E0DCC8BEEFDF8C0CA03FACA422D8`.
- `Battery9VLarge.prefab` remains
  `3FA73BE491D17945443C4666D43238FA2E179C201E4E2D81888C68F8CAB68574`.
- `VerticalSlice.unity` has no dependency GUID for the visual-target FBX or temporary materials.
- Smoke scene is not in Build Settings.
- Smoke scene validation rejects PlayerMotor, CarryableObject, AuditorBrain, NavMeshAgent,
  StockLedger, and StorePhaseDirector.

## Known limitations

- This is a static visual target; there is no gameplay movement, AI behavior, carry interaction,
  occlusion bake, light bake, final post-processing, or final texture work in this scene.
- One shared prototype material represents several source sub-materials, so face/eye/label color
  differentiation is intentionally flattened.
- Closed Closer rim evaluation requires Scene View navigation because the default gameplay camera
  is positioned beside the Tinyfolk scale reference.
- Automated rendering used a temporary parallel Unity validation project because the user's main
  Unity Editor already had the project open. The temporary project was removed after verification.
