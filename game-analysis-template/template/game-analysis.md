<!--
  게임 분석 템플릿
  - ( ) 안의 안내 문장과 빈칸을 채우고, 다 쓰면 안내 문장은 지웁니다.
  - 그림은 images 폴더의 같은 이름 PNG를 바꿔 넣으면 그대로 보입니다.
  - 이런 주석은 미리보기에 보이지 않습니다. 다 쓴 뒤 지워도 됩니다.
  - 채운 예시: ../example-tetris/tetris-analysis.md
-->

# 게임 분석: (SSS)

| 항목 | 내용 |
| --- | --- |
| 게임 제목 | SSS |
| 출시 연도 · 개발 | 2026 / 12 / 08 |
| 장르 | 스테이지 |
| 분석한 판 (버전 · 플랫폼) | pc |
| 분석한 사람 | 박진우 |
| 분석 날짜 | 2026-12-08 |

> **한 줄 요약:** wasd 123 spacebar로 형태 변환과 스테이지 클리어


---

## 1. 실제 게임 분석

### 1-1. 게임 화면

![게임 화면](images/game-screen.png)

*그림 1. (어떤 장면인지 한 줄 설명) · 출처: (직접 캡처 / 가져온 곳)*

<!-- 분석할 요소가 한 화면에 다 보이는 장면을 고릅니다. 장면이 더 필요하면 game-screen-2.png처럼 파일을 추가하고 위 줄을 복사합니다. -->

### 1-2. 화면에서 찾은 요소

<!-- 화면에 보이는 것마다 한 줄씩. '바뀌는 값'은 게임이 기억해야 하는 상태입니다. 마지막 열은 2장의 클래스 이름과 맞춥니다. 화면 밖(키 입력 등)도 적어도 됩니다. -->

| 화면 요소 | 하는 일 | 바뀌는 값 (상태) | 맡을 클래스 |
| --- | --- | --- | --- |
| | | | |
| | | | |
| | | | |

### 1-3. 관찰한 규칙

<!-- 직접 플레이하며 확인한 규칙. 코드로 옮길 수 있게 "언제 → 무엇이 → 어떻게"로 씁니다. -->

- 
- 
- 

---

## 2. 클래스 설계

### 2-1. 클래스 다이어그램

![클래스 다이어그램](images/class-diagram.png)

*그림 2. (게임 제목) 클래스 다이어그램 · 그린 도구: (draw.io / PowerPoint / 손그림 사진 등)*

<!--
  UML 표기법
  - 상자: 위 칸 = 클래스 이름, 가운데 칸 = 필드, 아래 칸 = 메서드
  - + public, - private, # protected
  - 추상 클래스: 이름을 기울여 쓰거나 «abstract», 인터페이스: «interface»
  - 실선 + 빈 삼각형 = 상속, 점선 + 빈 삼각형 = 인터페이스 구현
  - 검은 마름모 = 포함 (전체가 부분을 만들고 가진다)
  - 실선 화살표 = 연관 (필드로 가리킨다), 점선 화살표 = 사용 · 생성
-->

### 2-2. 클래스 설명

<!-- 종류: 클래스 / 추상 클래스 / 인터페이스 / 열거형. 상속·구현하면 "(부모 상속)"처럼 함께 씁니다. -->

| 클래스 | 종류 | 가진 것 (필드) | 하는 것 (메서드) | 이렇게 나눈 이유 |
| --- | --- | --- | --- | --- |
|Program |Class |없음 |Main() |프로그램의 시작점 역할만 담당하게 하여 초기화 로직과 실제 게임 루프를 깔끔하게 분리하기 위함입니다. |
|GameManager |Class |_buffer, _stages, _player, _state, _particles, _shakeTimer, _hitstopTimer, _bestStageTimes 등 |Run(), Update(), Render(), StartStage(), TriggerShake(), SpawnBurstParticles() |게임 전체의 흐름(타이틀/플레이/결과), 프레임 루프, 스테이지 전환, 이펙트 연출을 한곳에서 총괄 조율하기 위함입니다. |
|ScreenBuffer |Class |LogicalWidth, LogicalHeight, OffsetX/Y, _backBuffer, _backColors, _screenBuffers |Clear(), DrawCell(), DrawText(), Present() |Win32 API 더블 버퍼링, 콘솔 2:1 가로 비율 보정, 화면 흔들림 같은 저수준 렌더링 처리를 캡슐화하여 다른 클래스가 콘솔 API를 직접 다루지 않게 하기 위함입니다. |
|Player |Class |X, Y, Vx, Vy, IsGrounded, CurrentShape, _sprites, _coyoteTimer, OnShapeChanged 등 |Update(), ChangeShape(), MoveAndCollide(), Reset(), Render() |플레이어의 중력·경사로 물리 연산, 코요테 타임 점프, 실시간 도형 변신 로직을 독립된 객체로 응집시키기 위함입니다. |
|Stage|Class|StageNumber, Title, Hint, Map, SpawnX, SpawnY|CheckCollision(), GetSlopeType(), IsUphillAhead(), CheckHazard(), CheckGoal(), Render(), CreateStages()|10개 스테이지의 타일 데이터와 지형 충돌·경사로·가시·골 판정 규칙을 플레이어와 분리하여 맵 확장을 쉽게 만들기 위함입니다.|
|Sprite|Class|Frames, FrameDuration, Color, _timer, CurrentFrameIndex|Update(), Reset(), Render()|도형별 다중 프레임 ASCII 애니메이션 재생과 출력 책임을 분리하여, Player나 배너가 애니메이션 타이머를 직접 관리하지 않게 하기 위함입니다.|
|Input|Static Class|_prevKeys, _currKeys, _trackedKeys|Update(), IsKeyHeld(), IsKeyDown(), IsKeyUp()|Console.ReadKey()의 입력 지연을 피하고, 키 누름·유지·뗌 상태를 프로젝트 어디서든 전역으로 즉시 조회할 수 있게 하기 위함입니다.|
|Particle|Class|X, Y, Vx, Vy, Life, MaxLife, Symbol, Color, HasGravity|생성자 (Particle())|점프, 착지, 변신, 사망 폭발, 잔상 등 개별 시각 효과 입자의 물리 상태를 가볍게 표현하는 데이터 모델로 쓰기 위함입니다.|
|GameState / PlayerShape|Enum|Title, Playing, Result, AllClear / Square, Triangle, Circle|없음|게임 화면 상태와 플레이어 형태를 문자열이나 숫자 대신 명확한 타입으로 정의하여 상태 분기 코드의 가독성과 안전성을 높이기 위함입니다.|
|
### 2-3. 관계 설명


| 관계 | 종류 | 설명 |
| :--- | :--- | :--- |
| **`Program` → `GameManager`** | 생성 / 사용 | 프로그램 진입점(`Main`)에서 `GameManager` 인스턴스를 생성하고 `Run()`을 호출해 게임을 시작합니다. |
| **`GameManager` → `ScreenBuffer`** | 포함 (합성) | `GameManager`가 생성될 때 화면 출력용 `ScreenBuffer`를 내부 필드로 직접 생성하고 생명주기를 함께합니다. |
| **`GameManager` → `Stage`** | 포함 (합성) | `Stage.CreateStages()`를 통해 10개의 `Stage` 배열을 생성하여 내부에 보유하고 스테이지 전환을 관리합니다. |
| **`GameManager` → `Player`** | 포함 (합성) | 게임 플레이의 주체인 `Player` 인스턴스를 내부 필드로 소유하며 매 프레임 업데이트와 렌더링을 지시합니다. |
| **`GameManager` → `Particle`** | 포함 (합성) | 점프·착지·변신·사망 시 생성되는 다수의 `Particle` 객체를 리스트(`List<Particle>`)로 관리하고 수명이 다하면 제거합니다. |
| **`GameManager` → `Sprite`** | 포함 (합성) | 타이틀 화면의 로고 애니메이션을 표시하기 위해 `_titleBannerSprite` 인스턴스를 내부에 소유합니다. |
| **`GameManager` → `GameState`** | 연관 / 사용 | 현재 화면 상태(`Title`, `Playing`, `Result`, `AllClear`)를 `_state` 필드로 보관하며 게임 흐름을 분기합니다. |
| **`GameManager` → `Input`** | 사용 (의존) | 매 프레임 `Input.Update()`로 입력 상태를 갱신하고, `Enter`·`Space`·`Escape` 등 시스템 조작 키를 확인합니다. |
| **`Player` → `Sprite`** | 포함 (합성) | 네모, 세모, 동그라미 형태별 `Sprite`를 `Dictionary<PlayerShape, Sprite>`로 소유하고 현재 형태에 맞게 재생합니다. |
| **`Player` → `PlayerShape`** | 연관 / 사용 | 플레이어의 현재 변신 상태(`Square`, `Triangle`, `Circle`)를 `CurrentShape` 프로퍼티로 유지합니다. |
| **`Player` → `Stage`** | 사용 (의존) | `Update()` 및 `MoveAndCollide()` 호출 시 `Stage`를 매개변수로 전달받아 벽 충돌과 경사로 타입을 질의합니다. |
| **`Player` → `Input`** | 사용 (의존) | 이동(`A/D`, 방향키), 점프(`Space/W/Up`), 도형 변신(`1/2/3`) 입력을 `Input` 정적 메서드로 조회합니다. |
| **`Player` → `ScreenBuffer`** | 사용 (의존) | `Render(ScreenBuffer)` 호출 시 현재 활성화된 스프라이트를 버퍼에 그리도록 버퍼 참조를 전달합니다. |
| **`Player` → `GameManager`** | 연관 (이벤트) | `OnShapeChanged`, `OnJumped`, `OnLanded`, `OnSpeedTrail` 델리게이트 이벤트를 발생시켜 `GameManager`가 파티클·흔들림 효과를 실행하게 합니다. |
| **`Stage` → `ScreenBuffer`** | 사용 (의존) | `Render(ScreenBuffer)` 메서드에서 맵의 타일(`#`, `/`, `\`, `^`, `G`)을 `DrawCell`로 버퍼에 출력합니다. |
| **`Sprite` → `ScreenBuffer`** | 사용 (의존) | `Render(ScreenBuffer)` 메서드에서 현재 프레임의 2칸 단위 문자열 셀을 `DrawCell`로 버퍼에 그립니다. |


### 2-4. 설계 판단

- **추상 클래스로 만든 것과 이유:**
  - **만들지 않음.** 본 프로젝트에는 도형(`Square`, `Triangle`, `Circle`)별 물리 규칙 차이가 존재하지만, 이를 `ShapeBase` 같은 추상 클래스로 상속 분리하지 않고 단일 `Player` 클래스 내부의 `PlayerShape` 열거형 상태로 통합했습니다. 변신(`1`, `2`, `3` 키 입력)이 공중이나 경사로 위에서 매 프레임 즉각적으로 일어나기 때문에, 상속 구조로 객체를 교체하면 위치(`X`, `Y`), 속도(`Vx`, `Vy`), 코요테 타임(`_coyoteTimer`) 등의 물리 상태를 매번 복사해야 하는 번거로움과 GC 부하가 발생하기 때문입니다.

- **인터페이스로 만든 것과 이유:**
  - **만들지 않음 (대신 델리게이트 이벤트 `Action` 활용).** `IRenderable`이나 `IUpdatable` 같은 인터페이스를 도입할 수도 있었으나, 현재 화면에 그려지는 주체가 `Stage`, `Player`, `Particle`로 명확히 구분되어 있고 렌더링 순서(배경 맵 → 플레이어 → 최상단 파티클 → HUD)가 고정되어 있어 다형성 컬렉션으로 묶을 실익이 적었습니다. 또한 `Player`와 `GameManager` 간의 알림(변신, 점프, 착지 시 이펙트 실행)은 무거운 인터페이스 구현 대신 C#의 경량 `Action` 콜백 이벤트를 사용해 결합도를 낮추면서도 코드를 간결하게 유지했습니다.

- **고민했지만 따로 만들지 않은 클래스와 이유:**
  - **1) 도형별 개별 클래스 (`SquarePlayer`, `TrianglePlayer`, `CirclePlayer`):** 도형마다 마찰력, 최대 속도, 점프력이 달라 전략 패턴(Strategy Pattern)이나 상속 분리를 고민했으나, 각 도형의 차이점이 물리 상수 몇 개와 경사로 조건문 수준이라 별도 클래스로 쪼개면 파일 수만 늘어나고 오히려 전체 물리 흐름을 한눈에 파악하기 어려워져 `Player` 내부의 `switch` 식으로 응집시켰습니다.
  - **2) `ParticleSystem` / `EffectManager` 전담 클래스:** 파티클 리스트 관리와 화면 흔들림(Screen Shake), 히트스톱(Hitstop) 로직을 별도 매니저 클래스로 분리할지 고민했으나, 히트스톱과 화면 흔들림은 메인 게임 루프(`GameManager.Update`)의 시간 흐름(`dt`) 및 `ScreenBuffer` 오프셋과 직접 맞물려 동작하므로 `GameManager` 내부에서 직접 제어하는 편이 흐름 제어에 훨씬 직관적이었습니다.
  - **3) `Tile` 클래스:** 맵의 각 칸(`#`, `/`, `\`, `^`, `G`)을 객체로 만드는 방안도 고려했으나, 50×25 크기의 고정 그리드에서 매 프레임 충돌 검사를 수행할 때 객체 배열보다 `char[,]` 2차원 배열이 메모리 효율과 탐색 속도 면에서 훨씬 유리하기 때문에 원시 문자 배열로 유지했습니다.


---

## 3. 자료구조와 알고리즘

<!-- 항목이 더 있으면 ① 블록을 통째로 복사해 번호와 그림 파일 이름(ds-3.png, algo-3.png …)을 바꿉니다. -->

### 3-1. 자료구조

#### ① 2차원 배열 (`char[,]`, `string[,]`) — 스테이지 타일 맵 & 화면 백버퍼

![자료구조 1](images/ds-1.png)

*그림 3. 50×25 크기의 2차원 배열 기반 스테이지 그리드 및 더블 버퍼 구조*

- **담는 것:** 스테이지의 지형 타일 문자(`#`, `/`, `\\`, `^`, `G`) 및 논리 좌표별 콘솔 출력 문자열과 색상 정보
- **쓰는 클래스:** `Stage`, `ScreenBuffer`
- **고른 이유:** 맵과 화면의 크기가 `50×25`로 고정되어 있으므로 `List<List<char>>` 같은 가변 중첩 컬렉션보다 메모리 연속성이 보장되고, 좌표 `(y, x)`를 통한 임의 접근(Random Access)이 가장 빠른 2차원 배열을 선택했습니다.
- **주요 연산과 시간 복잡도:**
  - 특정 좌표 타일 조회 (`Map[y, x]`): $O(1)$
  - 백버퍼 셀 갱신 (`_backBuffer[y, x] = cell`): $O(1)$
  - 전체 화면 초기화 및 출력 (`Clear`, `Present`): $O(W \times H)$


```csharp
// Stage.cs - 2차원 배열을 이용한 O(1) 타일 조회
char tile = Map[checkY, checkX];
if (tile == '#' || tile == '/' || tile == '\\')
    return true;
```

#### ② (자료구조 이름) — (어디에 쓰나)

![자료구조 2](images/ds-2.png)

*그림 4. (그림 설명)*

- **담는 것:** 
- **쓰는 클래스:** 
- **고른 이유:** 
- **주요 연산과 시간 복잡도:** 

### 3-2. 알고리즘

#### ① BFS(너비 우선 탐색) 알고리즘 — 주변 블록 탐색하기

![알고리즘 1](images/algo-1.png)

*그림 5. (그림 설명)*

- **문제:** 플레이어 주변에 있는 특정 블록(예: 다이아몬드 광석)을 찾거나 주변 공간을 탐색해야 할 때 사용한다.
- **단계:**
  1. 플레이어가 있는 위치를 시작점으로 정한다.
  2. 시작점과 가까운 블록부터 순서대로 확인한다.
  3. 확인한 블록 주변을 계속 탐색하며 원하는 블록을 찾는다.
- **쓰는 곳 (클래스 · 메서드):** 월드 탐색 시스템, 블록 탐색 메서드
- **시간 복잡도:** \(O(V+E)\) (V는 탐색할 블록 수, E는 블록 사이의 연결 관계 수)
- **실제 게임과 다른 점:** 실제 마인크래프트는 월드가 매우 넓고 복잡하지만, 여기서는 블록의 개수와 이동 방향을 제한하여 단순화했다.

```csharp
// BFS의 간단한 동작 예시
```

#### ② 정렬 알고리즘 — 아이템 정리하기

![알고리즘 2](images/algo-2.png)

*그림 6. 마인크래프트에서 상자에 아이템을 종류별로 정리하는 모습*

- **문제:** 상자나 인벤토리에 여러 종류의 아이템이 섞여 있을 때 종류나 개수에 따라 정리해야 한다.
- **단계:**
  1. 인벤토리에 들어 있는 아이템 목록을 확인한다.
  2. 아이템의 종류나 개수를 기준으로 순서를 정한다.
- **쓰는 곳 (클래스 · 메서드):** 인벤토리 관리 시스템, 아이템 정렬 메서드
- **시간 복잡도:** \(O(n\log n)\) (일반적인 효율적인 정렬 알고리즘 기준)

### 3-3. 한눈에 정리

| 이름 | 구분 | 쓰는 곳 | 시간 복잡도 | 한 줄 이유 |
| --- | --- | --- | --- | --- |
| | 자료구조 | | | |
| | 알고리즘 | | | |

---

## 4. 참고 자료

- 그림 1: [(캡처한 곳 / 이미지 출처)](https://www.minecraft.net/?utm_source=chatgpt.com)
- (참고한 글 · 영상 · 문서)
