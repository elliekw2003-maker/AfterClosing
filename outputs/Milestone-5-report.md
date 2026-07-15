# AfterClosing Milestone 5 구현 보고서

## 완료 결과

Milestone 5의 목표였던 폐점 후 마감원 AI, 회수차 AI, 분류 스캔, 플레이어 포획·포장·운송,
동료 구조까지 구현했다. `VerticalSlice.unity`는 영구 NavMesh와 두 AI 순찰 경로를 포함하며,
Open/ClosingWarning에서는 휴면, Closed/Settlement에서는 활성화된다.

## 구현 범위

- `AIArchetypeDefinition` 기반 속도·시야·청각·스캔·포획·상태 시간 데이터
- 명시적 `AuditorStateMachine`과 순찰, 소음 조사, 재고 불일치 조사, 스캔, 접근,
  포획, 운송, 수색, 복귀 상태
- 시야각·거리·가림 검사와 우선순위 기반 표적 선택
- 플레이어 이동·착지·상호작용 소음 이벤트와 기억
- `StoreAiPhaseBinder`를 통한 마트 단계별 AI 활성화
- `PlayerCaptureController`, `PlayerPackage`, `TransportDestination`
- 안전한 Release Anchor, 포장 외부 플레이어 표현 유지, 입력·물리 복구
- 거리와 구조자 상태를 완료 시점에 다시 검사하는 구조 상호작용
- 포장된 플레이어 및 승인된 ReturnItem 월드 상품을 운송하는 `RecoveryCartBrain`
- 경로 실패·시간 초과·마트 재개 시 구조 가능한 상태로 복구하는 fail-safe
- 개발 빌드 AI 상태 패널과 NavMesh/감지 Gizmo
- 생성 씬의 영구 NavMesh, 순찰 경로, 고객센터 케이지, 마감원, 회수차
- 프로젝트 검증기의 M5 데이터·프리팹·씬 구성 검사

## 자체 리뷰에서 추가 보강한 사항

1. 구조 시 플레이어를 포장 콜라이더 밖으로 이동한 뒤 컨트롤을 복원한다.
2. 마감원은 표적 시야를 잃으면 마지막 위치 수색으로 전환한다.
3. 유효한 전시품을 자동 표적에서 건너뛰어 다른 미등록 플레이어가 굶주리지 않는다.
4. 접근·운송 NavMesh가 실패하거나 제한 시간을 넘으면 상태를 복구한다.
5. 유효하지 않은 ReturnItem은 정중한 반품이 아닌 불일치 대상으로 처리한다.
6. 바인더 비활성화 시 모든 AI를 즉시 휴면시킨다.
7. 지연 구조 완료 직전에 거리·구조자 포획 상태를 재검사한다.
8. Scene Builder는 AI 튜닝과 현재 프리팹을 반복 실행 시 덮어쓰지 않는다.
9. NavMesh 자산 GUID를 보존하고 모든 순찰 구간의 완전한 경로를 확인한다.

## 자동 검증 결과

| 검증 | 결과 |
|---|---:|
| Vertical Slice Scene Builder | 성공 |
| Project Validator | `ACV000`, Error 0 / Warning 0 |
| EditMode | 101 / 101 통과 |
| PlayMode | 47 / 47 통과 |
| 최종 로그 반복 예외·NavMeshAgent 경고 | 0 |
| 두 번째 Scene Builder 실행 | 성공 |
| NavMesh GUID 보존 | 성공 |
| AuditorBasic 자산 해시 보존 | 성공 |
| PlayerPackage 프리팹 해시 보존 | 성공 |

결과 파일:

- `work/m5-final-scene-build.log`
- `work/m5-final-validator.log`
- `work/m5-post-idempotency-validator.log`
- `work/m5-final-editmode-results.xml`
- `work/m5-final-playmode-results.xml`
- `work/m5-idempotent-scene-build.log`

## 주요 수동 QA

- Closed 진입 후 마감원과 회수차가 NavMesh 순찰을 시작하는지 확인
- 미등록 플레이어는 추적하고 유효한 DisplayItem은 통과시키는지 확인
- 스캔 중 움직이거나 진열 구역을 벗어나면 불일치 추적이 시작되는지 확인
- 시야를 끊은 뒤 마지막 위치를 수색하고 순찰로 돌아가는지 확인
- 포획 준비 시간이 보이고, 포장된 플레이어가 즉시 사망·비활성화되지 않는지 확인
- 회수차가 포장된 플레이어와 승인된 반품 건전지를 고객센터로 옮기는지 확인
- 구조 후 플레이어가 포장 밖에서 정상 조작되는지 확인
- 운송 중 경로 실패나 Open 복귀에도 포장 대상이 구조 가능하게 남는지 확인

## 알려진 제한과 다음 단계

- 현재 씬은 싱글플레이 대상 1명과 AI 각 1기를 배치한다.
- 최종 캐릭터·포장·운송 애니메이션, 음성, Hold 진행 UI는 아직 없다.
- 생성기의 NavMesh 베이크 자산 커밋은 최종 씬 계약 검사보다 먼저 수행된다. 생성 후 검사 실패
  시 마지막 정상 씬을 다시 빌드해 NavMesh를 복구해야 한다.
- 온라인 권한과 동기화는 Milestone 8 범위다.
- Milestone 6에서는 건전지 설치 목표, 마을 조명·엘리베이터 연출, 미션 완료와 저장을
  현재 `BatteryGeneratorSocket`/아이템 이벤트에 연결한다.
