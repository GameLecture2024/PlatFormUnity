# 게임 기획서 (GDD): Mass-Shift Breaker (중력 변조 핀볼 액션)

## 1. 프로젝트 개요
* **게임 타이틀**: Mass-Shift Breaker (가제)
* **장르**: 2D 물리 기반 핀볼 아케이드 액션
* **개발 환경**: Unity 2D (Unity 2022.3 LTS / Unity 6 권장)
* **핵심 기술 스택**:
  * **물리 엔진**: `Rigidbody2D`, `CircleCollider2D`, `PhysicsMaterial2D`, 2D 충돌 이벤트(`OnCollisionEnter2D`)
  * **입력 시스템**: Unity New Input System (에셋 파일 없이 C# 스크립트 내 `InputAction` 객체 직접 선언 및 바인딩)
* **핵심 컨셉**: 플레이어가 조작하는 코어(구체)의 **질량(`mass`)과 중력(`gravityScale`)을 실시간으로 변조**하고, **추진력 및 반동(`AddForce`, `Impulse`)**을 활용해 아레나 내의 블록과 적 코어를 파괴하는 하이브리드 핀볼 액션 게임.

---

## 2. 핵심 게임 루프 (Core Gameplay Loop)
1. **조준 및 추진 (Launch / Dash)**: 가벼운 상태(`Light Mode`)에서 마우스 또는 방향키로 조준하여 순간 추진력(`ForceMode2D.Impulse`)으로 돌진한다.
2. **질량 증폭 (Heavy Shift)**: 적이나 파괴 가능한 장애물과 충돌하기 직전, 홀드 입력을 통해 코어를 초고질량 상태(`Heavy Mode`)로 전환한다.
3. **충돌 및 반동 제어 (Impact & Recoil)**:
   * 높은 운동량($p = m \cdot v$)으로 적을 강하게 튕겨 내거나 장갑을 파쇄한다.
   * 충돌 직후 역추진(반동 사격)을 발사해 튕겨 나가는 반사각을 꺾어 다음 타겟으로 콤보를 이어간다.
4. **에너지 순환 및 스테이지 클리어**: 타겟 파괴 시 드롭되는 에너지를 흡수해 추진 게이지를 회복하며, 아레나의 모든 코어 타겟을 파괴하면 다음 라운드로 진행한다.

---

## 3. 물리 엔진 및 `Rigidbody2D` 제어 설계

### 3.1 플레이어 상태별 `Rigidbody2D` 파라미터 명세
플레이어 오브젝트(`PlayerCore`)는 입력 상태에 따라 `Rigidbody2D`의 속성을 런타임에 동적으로 보간(`Mathf.Lerp`) 또는 즉시 전환한다.

| 파라미터 (`Rigidbody2D` 속성) | 기본 / 경량 모드 (Light Mode) | 중량 모드 (Heavy Mode) | 대시 상태 (Dash Burst) | 물리적 의도 및 체감 |
| :--- | :--- | :--- | :--- | :--- |
| **`mass` (질량)** | `1.0f` | `12.0f` | `1.5f` | 충돌 시 운동량 전달 및 넉백 배율 결정 |
| **`gravityScale` (중력 배율)** | `0.8f` | `3.5f` | `0.2f` | 경량 시 체공 시간 확보, 중량 시 급강하 찍기 구현 |
| **`linearDamping` (선형 감속)** | `0.4f` | `0.1f` | `0.05f` | 중량 모드에서 공기 저항을 줄여 낙하 가속 극대화 |
| **`angularDamping` (회전 감속)** | `0.5f` | `2.0f` | `0.2f` | 충돌 후 과도한 스핀 억제 및 제어 안정성 확보 |
| **`PhysicsMaterial2D` (탄성/마찰)** | `Bounciness: 0.85` / `Friction: 0.1` | `Bounciness: 0.25` / `Friction: 0.6` | `Bounciness: 0.9` / `Friction: 0.0` | 경량 시 핀볼처럼 튕기고, 중량 시 묵직하게 박히는 손맛 구현 |
| **`collisionDetectionMode`** | `Continuous` | `Continuous` | `Continuous` | 고속 이동 및 급격한 질량 변화 시 벽 뚫림(Tunneling) 방지 |

### 3.2 추진력 및 반동 메커니즘 (`AddForce` / `Impulse`)
* **방향성 대시 (Directional Dash)**:
  * 입력 벡터 방향으로 `rb.AddForce(dir * dashImpulse, ForceMode2D.Impulse)` 적용.
  * 기존 속도가 반대 방향일 경우 `rb.linearVelocity`를 일정 비율 감쇠시킨 뒤 추진력을 가해 즉각적인 방향 전환 지원.
* **반동 사격 (Recoil Blast)**:
  * 충돌 직후(히트스톱 프레임 직후) 조준 반대 방향으로 반동 충격량(`recoilImpulse`)을 가해 궤도를 수정.
  * 공식: $ec{F}_{recoil} = -\hat{d}_{aim} 	imes I_{recoil}$
* **충돌 운동량 판정 (`OnCollisionEnter2D`)**:
  * 충돌 상대(`otherRigidbody`)와의 상대 속도(`collision.relativeVelocity.magnitude`)와 플레이어의 현재 `rb.mass`를 곱해 **충격량(Impact Power)** 계산.
  * `ImpactPower = rb.mass * collision.relativeVelocity.magnitude`
  * 임계치(`breakThreshold`) 초과 시 장갑 블록 파괴 및 히트스톱(0.04초 `Time.timeScale` 제어), 카메라 쉐이크 발동.

---

## 4. 입력 시스템 설계 (New Input System - 코드 내장형)

별도의 `.inputactions` 에셋 파일을 생성하지 않고, `PlayerPhysicsController.cs` 내부에서 `InputAction` 인스턴스를 직접 생성, 바인딩 및 생명주기(`OnEnable`/`OnDisable`)를 관리한다.

### 4.1 내장 `InputAction` 매핑 테이블
| 액션 이름 (변수명) | InputActionType | 기본 바인딩 (Keyboard & Mouse) | 보조 바인딩 (Gamepad) | 게임플레이 동작 |
| :--- | :--- | :--- | :--- | :--- |
| **`aimAction`** | `Value` (`Vector2`) | `<Mouse>/position` | `<Gamepad>/leftStick` | 추진 및 반동 사격 방향 조준 |
| **`dashAction`** | `Button` | `<Mouse>/leftButton` | `<Gamepad>/buttonSouth` | 조준 방향으로 추진력(`Impulse`) 발사 |
| **`heavyShiftAction`** | `Button` | `<Mouse>/rightButton` / `<Keyboard>/space` | `<Gamepad>/rightTrigger` | 누르는 동안 `Heavy Mode` (`mass` 및 `gravityScale` 증폭) |
| **`recoilBrakeAction`** | `Button` | `<Keyboard>/leftShift` | `<Gamepad>/leftTrigger` | 전방위 역추진 제동 (`linearDamping` 급상승으로 공중 정지) |

---

## 5. 아레나 기믹 및 오브젝트 물리 상호작용

| 오브젝트 유형 | `Rigidbody2D` 타입 | 질량 / 물리 속성 | 상호작용 규칙 |
| :--- | :--- | :--- | :--- |
| **일반 범퍼 (Pinball Bumper)** | `Static` | `Bounciness: 1.3` | 경량 모드 접촉 시 강하게 튕겨 내며 추진 게이지 20% 회복. 중량 모드 접촉 시 범퍼 과부하로 파괴 가능. |
| **중장갑 코어 (Armored Target)** | `Dynamic` | `mass: 8.0f`, `linearDamping: 2.0f` | 경량 모드 충돌 시 플레이어가 튕겨 나감. **중량 모드(`mass: 12.0f`)** 충돌 시에만 밀려나거나 파괴됨. |
| **반발 가속 게이트 (Accel Ring)** | `Kinematic` (Trigger) | `isTrigger = true` | 통과 시 속도 벡터 방향으로 `ForceMode2D.Force` 지속 가속 부여. |
| **중력 역전 구역 (Anti-Gravity Zone)** | `Static` (Trigger) | `AreaEffector2D` 또는 트리거 | 진입 시 `gravityScale` 부호를 반전시켜 천장 핀볼 플레이 유도. |
| **가변 시소 발판 (Physics Seesaw)** | `Dynamic` + `HingeJoint2D` | `mass: 5.0f` | 플레이어가 중량 모드로 한쪽 끝을 내리찍으면 반대편의 폭탄이나 오브젝트가 투석기처럼 발사됨. |

---

## 6. 게임 주스(Game Juice) 및 시청각 피드백
* **질량 시각화**:
  * `Light Mode`: 밝은 시안(Cyan) 계열의 코어, 잔상 트레일(`TrailRenderer`) 길게 유지, 가벼운 공기 분사 파티클.
  * `Heavy Mode`: 코어 크기가 미세하게 응축되며 짙은 마그마/골드 색상으로 변하고, 주변에 중력 왜곡 링 이펙트 출력.
* **타격감 연출 (Impact Feedback)**:
  * 충격량(`ImpactPower`)이 일정 수치 이상일 때 `0.03s ~ 0.06s` 동안 `Time.timeScale = 0.05f`로 설정하는 **히트스톱(Hitstop)** 적용.
  * 충돌 지점 법선 벡터(`contact.normal`) 방향으로 스파크 파티클 및 충격파 쉐이더 생성.

---


