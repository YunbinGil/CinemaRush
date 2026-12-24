# 영화관 알바 시뮬레이터 개발 계획서

Unity 6000.7.1f1 · 1인 개발 · 마감 2027-01-13 · 작성일 2026-12-18

## 1. 확정된 게임 설계

| 항목 | 결정 |
| :-- | :-- |
| 구조 | 15일 캠페인(일수는 밸런싱 후 조정 가능). 하루 = 영업(실시간 알바) + 정산(경영) |
| 엔딩 조건 | 누적 매출 X원 달성 + 평판 4.0점 이상 (X는 M2.5에서 확정하고 M3 1차 밸런스에서 검증) |
| 엔딩 후 | 무한 모드로 계속 플레이 |
| 실패 조건 | 잔고가 3일 연속 마이너스이면 폐업 |
| 수익 | 매점 매출 + 티켓 매출을 모두 일일 정산에 포함 |
| 평판 | 5점 만점 별점. 손님 유입량과 티켓 수익에 영향 |
| 시작 자금 | 미정(현재 0원 가정). 아래 5절의 미결 사항 참고 |
| 세이브 | 일일 정산 시점에만 저장. 첫 실행 때 고지, 일시정지 메뉴에 "오늘 처음부터 다시" 제공 |
| 하루 길이 | 미정. 설정값(ScriptableObject)으로 분리해 두고 M2 끝에 플레이 후 결정 |
| 손님 | 실제로 걸어 다님. 정규 줄은 입장 줄뿐이고, 픽업 대기는 줄이 아니라 픽업대 근처에 모여 있다가 호출되면 걸어오는 대기 군중(6명 이상). 티켓 구매와 카운터 주문 손님은 돌발 이벤트로만 등장 |
| 영화 | 가상 제목과 가상 등급으로 제작 (실제 영화 이름 사용 금지) |
| 에셋 | 외부 에셋 위주. 한글 폰트와 사운드 라이선스는 M2에서 확인 |

## 2. 마일스톤 일정

오늘(12/18)부터 1/13까지 약 26일이고, M2.5(1/6)에서 기능을 동결합니다. 1/7부터는 새 기능 없이 디벨롭과 버그 수정만 합니다.

| 마일스톤 | 날짜 | 목표 | 완료 기준 |
| :-- | :-- | :-- | :-- |
| **M1 중간빌드 1** | 12/24 | 매점 한 사이클 | 1인칭 이동과 집기, 기본 메뉴 조리, 주문 모니터, 픽업존, 수령 판정, 시간 흐름 |
| **M2 중간빌드 2** | 12/31 | 영화관 한 사이클 | 티켓 줄과 입장 검표, 상영 중 체크와 돌발 이벤트, 퇴장 청소, 일일 정산 화면, 하루 길이 확정 |
| **M2.5 기능완성** | 1/6 | 기능 완성(기능 동결) | 업그레이드와 해금, 2·3관, 시간표 편성, 청불, 평판 효과, 엔딩과 폐업, 세이브, 타이틀과 설정, 매니저 NPC, 목표 매출 확정 |
| **M3 중간빌드 3** | 1/8 | 기능 완성 빌드 + 1차 밸런스 | 동결한 기능으로 중간빌드, 일일 수익 곡선 시뮬레이션, BalanceTable 조정 |
| **M4 최종** | 1/13 | 완성도 | 에셋 교체와 라이팅, 사운드, UI 연출, 버그 수정, 빌드 검증. 새 기능 없음 |

## 3. 작업 순서

의존 관계가 있어서 아래 순서를 지켜야 합니다. 앞 단계가 밀리면 뒤의 "나중에 해도 되는 것"을 먼저 버립니다.

### M1 (12/18\~12/24)

1. 프로젝트 세팅, 폴더 구조, 에셋 임포트, GameConfig와 데이터 SO 뼈대
2. 플레이어 컨트롤러, 상호작용(IInteractable), 손에 든 물건과 트레이
3. 시간 시스템과 하루 상태 머신(준비, 영업, 정산)
4. 주문 데이터와 모니터 UI, 픽업존 할당, 빌지 UI
5. 설비 3종 먼저: 팝퍼기(게이지 미니게임), 음료 디스펜서, 핫도그. 나머지 설비는 같은 베이스 클래스로 M2 이후 추가
6. 수령 판정(OrderJudge)과 임시 평판·수익 기록
7. 손님 기본 FSM(입장 줄, 픽업 대기 군중, 호출 시 픽업대로 이동)은 단순 이동으로 구현

### M2 (12/25\~12/31)

1. 입장 줄과 입장 검표(일반 등급만 먼저)
2. 상영 세션(입장, 상영, 퇴장)과 1관 고정 인터벌 진행
3. 상영 중 체크(온도, 무전)와 돌발 이벤트 1\~2종(영사실 스위치)
4. 퇴장 청소(좌석 확률 이벤트)와 분실물
5. 일일 정산 화면(매출, 지출, 평판 변화)
6. 하루 길이 결정

### M2.5 (1/1\~1/6, 기능 동결)

1. 업그레이드와 메뉴 해금(UpgradeData 기반)
2. 2관과 3관, 시간표 드래그 편성 UI
3. 청불 등급과 신분증 미니게임(일정이 부족하면 1순위로 제외)
4. 평판의 유입·티켓 효과, 엔딩과 폐업, 무한 모드
5. 세이브와 로드, 타이틀과 설정, 첫 실행 고지

### M3 (1/7\~1/8)

동결한 기능으로 중간빌드를 만들고, 밸런스 시뮬레이션(일일 수익 곡선)으로 BalanceTable을 1차 조정합니다. 새 기능은 추가하지 않습니다.

### M4 (1/9\~1/13)

에셋 교체와 라이팅, 사운드, UI 폴리싱, 버그 수정, 빌드 3회 이상 점검. 새 기능은 추가하지 않습니다.

### 일정이 밀릴 때 버리는 순서

청불 신분증 미니게임 → 분실물 → 3관 → 돌발 이벤트 종류 축소 → 메뉴 뒤 차수 해금 일부

## 4. 클래스와 데이터 구조 초안

### 4.1 전체 구조

| 계층 | 클래스 | 역할 |
| :-- | :-- | :-- |
| 코어 | `GameManager` | 하루 상태 머신(Prep, Open, Settlement)과 캠페인 진행 |
| 코어 | `TimeManager` | 게임 시간, 배속, 시간 이벤트(이벤트 버스로 통지) |
| 코어 | `EconomyManager` | 잔고와 거래 내역(매점, 티켓, 인건비, 재료비), 연속 적자 일수 |
| 코어 | `ReputationManager` | 별점 계산과 손님 유입 배율, 티켓 배율 |
| 코어 | `SaveSystem` | 정산 시점 JSON 저장(`SaveData` 하나로 직렬화) |
| 플레이어 | `PlayerController`, `PlayerInteractor`, `PlayerHands` | 이동, 레이캐스트 상호작용, 휴대 슬롯 |
| 상호작용 | `IInteractable`, `ICarryable` | 클릭과 집기의 공통 인터페이스 |
| 설비 | `Equipment`(베이스) → `Popper`, `Fryer`, `Microwave`, `Grill`, `Dispenser`, `CoffeeMachine` | 상태(대기, 조리 중, 완료)와 진행 게이지 |
| 주문 | `Order`, `OrderLine`, `OrderManager`, `PickupZone`, `Tray`, `OrderJudge` | 주문 생성, 할당, 트레이 적재, 수령 판정 |
| 손님 | `Customer`(FSM), `QueueLane`(티켓, 주문, 픽업, 입장 4종), `CustomerSpawner` | 줄 서기와 순서, 인내심, 유입 간격 |
| 상영 | `ScreeningManager`, `ScreeningSession`, `ScreenRoom`, `Seat`, `Timetable` | 회차 진행, 좌석 청소 이벤트, 시간표 |
| 돌발 | `IncidentManager` | 영사 고장, 길 잃은 손님, 컴플레인, 분실물 |
| UI | `MonitorUI`, `BillUI`, `SettlementUI`, `TimetableEditorUI`, `HUD` | 화면 표시만 담당하고 로직은 갖지 않음 |

### 4.2 데이터 (ScriptableObject)

| SO | 주요 필드 |
| :-- | :-- |
| `GameConfig` | 하루 시작·종료 시각, 현실 초당 게임 분, 캠페인 일수, 시작 자금, 목표 매출, 목표 평판 |
| `MenuItemData` | id, 이름, 카테고리, 가격, 조리 시간, 필수 부자재 목록, 해금 단계, 프리팹 |
| `ComboData` | id, 구성 품목과 수량, 가격 |
| `MovieData` | id, 가상 제목, 등급, 상영 시간, 구매 비용, 티켓 단가, 인기도 |
| `ScreenData` | 좌석 배치, 일반관 또는 프리미엄관, 티켓 단가 배율, 청결 기준 |
| `UpgradeData` | id, 분류, 비용, 선행 조건, 효과 종류와 수치 |
| `BalanceTable` | 좌석 청소 확률, 손님 유입 곡선, 인내심 계수, 평판 증감값 |

### 4.3 핵심 설계 원칙

- 모든 수치(확률, 가격, 시간)는 SO에 두고 코드에 넣지 않습니다. 밸런싱 시간을 줄이는 핵심입니다.
- 시스템 간 통신은 C# 이벤트(`OnOrderCompleted`, `OnScreeningEnded`, `OnDayEnded` 등)로 하고, 싱글턴은 코어 매니저로 제한합니다.
- 수령 판정은 `Tray`의 내용과 `Order`를 비교하는 순수 함수로 만들면 테스트하기 쉽습니다.
- 세이브 대상은 잔고, 일차, 평판, 해금 목록, 구매한 영화, 시간표, 설비 레벨뿐입니다(영업 중 상태는 저장하지 않음).

### 4.4 클래스 다이어그램

정규 줄은 입장 줄(`EntryQueue`) 하나뿐입니다. 티켓 구매와 카운터 주문 손님은 `IncidentManager`가 만드는 돌발 이벤트이고, 픽업 대기는 줄이 아니라 `PickupCrowd`(대기 군중)입니다. 같은 내용이 `docs/class-diagram.md`에도 있습니다.

```mermaid
classDiagram
    direction LR
    class GameManager {
        +DayState State
        +int CurrentDay
        +StartDay()
        +EndDay()
    }
    class TimeManager {
        +float GameMinutes
        +Action~int~ OnMinuteTick
    }
    class EconomyManager {
        +int Balance
        +int NegativeDays
        +AddIncome(source, amount)
        +AddExpense(source, amount)
        +bool IsBankrupt()
    }
    class ReputationManager {
        +float Stars
        +Apply(delta)
        +float InflowMultiplier()
        +float TicketMultiplier()
    }
    class SaveSystem {
        +SaveAtSettlement(SaveData)
        +SaveData Load()
    }
    class GameConfig {
        <<ScriptableObject>>
        +int OpenHour
        +int CloseHour
        +float SecondsPerGameHour
        +int CampaignDays
        +int TargetRevenue
        +float TargetStars
    }
    class MenuItemData {
        <<ScriptableObject>>
        +MenuCategory Category
        +int Price
        +float CookSeconds
        +UnlockTier Tier
        +ItemData[] RequiredSides
    }
    class ItemData {
        <<ScriptableObject>>
        +string Id
        +string DisplayName
        +ItemKind Kind
        +bool CanInspect
        +GameObject Prefab
    }
    ItemData <|-- MenuItemData
    class ComboData {
        <<ScriptableObject>>
        +ComboLine[] Lines
        +int Price
    }
    class MovieData {
        <<ScriptableObject>>
        +string FakeTitle
        +Rating Rating
        +int RunMinutes
        +int TicketPrice
        +float Popularity
    }
    class ScreenData {
        <<ScriptableObject>>
        +int Seats
        +float TicketMultiplier
        +ScreenType Type
    }
    class UpgradeData {
        <<ScriptableObject>>
        +int Cost
        +UpgradeEffect Effect
    }
    class BalanceTable {
        <<ScriptableObject>>
        +float[] SeatEventChance
        +AnimationCurve InflowByHour
        +float PatienceFactor
    }
    class PlayerController {
        +Move()
        +Look()
    }
    class PlayerInteractor {
        +IInteractable Target
        +Interact()
    }
    class PlayerHands {
        +ICarryable[] Slots
        +Pick(item)
        +Drop()
    }
    class IInteractable {
        <<interface>>
        +CanInteract(hands) bool
        +Interact(player)
    }
    class ICarryable {
        <<interface>>
        +OnPicked()
        +OnDropped()
    }
    class Equipment {
        <<abstract>>
        +EquipState State
        +float Progress
        +StartWork()
    }
    class Popper
    class Fryer
    class Microwave
    class Grill
    class Dispenser
    class CoffeeMachine
    class OrderManager {
        +Order[] Pending
        +Order Create()
        +Assign(order, zone)
        +Call(order)
    }
    class Order {
        +int Number
        +OrderLine[] Lines
        +float Patience
        +OrderState State
    }
    class OrderLine {
        +MenuItemData Item
        +int Count
    }
    class PickupZone {
        +Tray Tray
        +Order Assigned
    }
    class Tray {
        +Dictionary Contents
    }
    class OrderJudge {
        <<static>>
        +Judge(order, tray) JudgeResult
    }
    class Customer {
        +CustomerState State
        +Order Order
    }
    class CustomerSpawner {
        +Spawn()
    }
    class EntryQueue {
        +Enqueue(customer)
        +Release()
    }
    class PickupCrowd {
        +Join(customer)
        +CallToCounter(order)
    }
    class ScreeningManager {
        +Timetable Table
        +StartSession(movie, room)
    }
    class ScreeningSession {
        +MovieData Movie
        +SessionPhase Phase
    }
    class ScreenRoom {
        +Seat[] Seats
        +bool ProjectorOk
    }
    class Seat {
        +SeatEvent[] Events
        +Clean()
    }
    class Timetable {
        +Slot[] Slots
    }
    class IncidentManager {
        +Trigger(IncidentType)
    }
    GameManager --> TimeManager
    GameManager --> EconomyManager
    GameManager --> ReputationManager
    GameManager --> SaveSystem
    GameManager --> GameConfig
    ReputationManager ..> BalanceTable
    PlayerController --> PlayerInteractor
    PlayerController --> PlayerHands
    PlayerInteractor ..> IInteractable
    PlayerHands o-- ICarryable
    IInteractable <|.. Equipment
    IInteractable <|.. PickupZone
    ICarryable <|.. Tray
    Equipment <|-- Popper
    Equipment <|-- Fryer
    Equipment <|-- Microwave
    Equipment <|-- Grill
    Equipment <|-- Dispenser
    Equipment <|-- CoffeeMachine
    OrderManager o-- Order
    Order o-- OrderLine
    OrderLine --> MenuItemData
    ComboData ..> MenuItemData
    OrderManager --> PickupZone
    PickupZone --> Tray
    OrderJudge ..> Order
    OrderJudge ..> Tray
    OrderJudge ..> EconomyManager
    OrderJudge ..> ReputationManager
    CustomerSpawner --> Customer
    CustomerSpawner ..> BalanceTable
    Customer --> Order
    EntryQueue o-- Customer
    PickupCrowd o-- Customer
    PickupCrowd ..> OrderManager
    ScreeningManager --> Timetable
    ScreeningManager o-- ScreeningSession
    ScreeningSession --> MovieData
    ScreeningSession --> ScreenRoom
    ScreenRoom --> ScreenData
    ScreenRoom o-- Seat
    ScreeningManager ..> EconomyManager
    EntryQueue ..> ScreeningManager
    IncidentManager ..> ScreeningManager
    IncidentManager ..> Customer
    UpgradeData ..> EconomyManager
    SaveSystem ..> UpgradeData
```

### 4.5 오브젝트(GameObject) 계층 다이어그램

> 아래는 목표 설계다. 현재 `Cinema_Main`의 실제 계층은 [gameobject-hierarchy.md](gameobject-hierarchy.md)의 "Current scene"을 본다.

메인 씬 `Cinema_Main`의 구조입니다. M1에서는 회색 박스(Primitive 또는 ProBuilder)로 맵을 만들고, 에셋 교체는 각 오브젝트의 `Visual` 자식만 바꾸도록 해서 로직 스크립트는 루트에 둡니다. 같은 내용이 `docs/gameobject-hierarchy.md`에도 있습니다.

```mermaid
flowchart TD
    Scene["Scene: Cinema_Main"]
    Scene --> Systems["_Systems"]
    Scene --> Player["Player"]
    Scene --> Env["Environment"]
    Scene --> Lobby["Lobby"]
    Scene --> Halls["Hallway and Screens"]
    Scene --> Crowd["Customers"]
    Scene --> UI["UI Canvas"]
    Systems --> GM["GameManager"]
    Systems --> TM["TimeManager"]
    Systems --> EM["EconomyManager"]
    Systems --> RM["ReputationManager"]
    Systems --> OM["OrderManager"]
    Systems --> SM["ScreeningManager"]
    Systems --> IM["IncidentManager"]
    Systems --> SV["SaveSystem"]
    Player --> Cam["PlayerCamera"]
    Cam --> HandSlots["HandSlots: Left, Right"]
    Cam --> Ray["InteractRay"]
    Player --> PC["PlayerController"]
    Env --> Light["Lighting"]
    Env --> NavMesh["NavMeshSurface"]
    Env --> Gray["GrayboxGeometry"]
    Lobby --> Counter["Counter"]
    Lobby --> Kitchen["Kitchen"]
    Lobby --> Pickup["PickupArea"]
    Lobby --> Storage["Storage"]
    Lobby --> LostBox["LostAndFoundBox"]
    Lobby --> EntryGate["EntryGate"]
    Counter --> Monitor["OrderMonitor"]
    Counter --> Pos["Register"]
    Kitchen --> Popper["Popper"]
    Kitchen --> Fryer["Fryer"]
    Kitchen --> Micro["Microwave"]
    Kitchen --> Grill["Grill"]
    Kitchen --> Disp["Dispenser"]
    Kitchen --> Fridge["Fridge"]
    Pickup --> Zone1["PickupZone_1 (Tray)"]
    Pickup --> Zone2["PickupZone_2 (Tray)"]
    Pickup --> Zone3["PickupZone_3 (Tray)"]
    Pickup --> WaitArea["PickupCrowdArea"]
    EntryGate --> EQ["EntryQueue"]
    EntryGate --> Checker["TicketCheckPoint"]
    Halls --> SeatBin["SeatReturnBin"]
    Halls --> Screen1["ScreenRoom_1"]
    Halls --> Screen2["ScreenRoom_2 (locked)"]
    Halls --> Screen3["ScreenRoom_3 (locked)"]
    Halls --> Booth["ProjectionBooth: ControlPanel"]
    Screen1 --> Seats["Seats: Seat x30"]
    Screen1 --> Thermo["Thermometer"]
    Crowd --> Spawner["CustomerSpawner"]
    Crowd --> Spawn["SpawnPoints"]
    Crowd --> Pool["CustomerPool"]
    UI --> HUD["HUD: Clock, Balance, Stars"]
    UI --> BillUI["BillUI"]
    UI --> MonitorUI["MonitorUI"]
    UI --> Settle["SettlementUI"]
    UI --> TableUI["TimetableEditorUI"]
```

## 5. 미결 사항과 위험

1. **고정비:** 시작 자금은 0원이고 하루 고정비는 두지 않기로 확정했습니다. 잔고가 마이너스가 될 수 있는 경로(재료비 선지출 등)와 폐업 규칙의 연결은 이슈 #32에서 정합니다.
2. **목표 매출 X원:** M2.5에서 확정하고, M3 1차 밸런스의 일일 수익 곡선으로 검증해 조정합니다.
3. **하루 길이:** M2 끝에 플레이해 보고 정합니다. 그때까지는 설정값으로만 존재합니다.
4. **손님 군중 연출:** 줄은 입장 줄 하나뿐이고 픽업 대기는 군중으로 처리해 위험이 줄었습니다. 티켓 구매와 카운터 주문은 돌발 이벤트로만 나옵니다. 그래도 인원이 많으므로 모델 2\~3종 재사용과 단순 NavMesh 이동으로 시작합니다.
5. **에셋 연결:** 구입한 에셋의 스타일이 섞이므로 라이팅과 머티리얼 통일은 M4 초반이 아니라 M2에 한 번 시험해 두는 것이 안전합니다.

## 6. 튜토리얼 리뷰 반영 (12/19 확정 규칙)

튜토리얼 시나리오 문서와 수정된 기획서(CinemaRush)를 리뷰하고 인터뷰한 결과입니다. 아래 규칙이 위 1\~5절과 다르면 이 절이 우선합니다.

| 항목 | 확정 내용 |
| :-- | :-- |
| 튜토리얼 구현 방식 | `TutorialStep` 데이터를 순서대로 실행하는 진행기. 단계 추가는 데이터 수정만으로 가능하게 만듭니다 |
| M1 튜토리얼 범위 | #7\~#21(팝콘부터 호출까지)에 소스 단계를 추가해 구현. #1\~#6(점장, 캐릭터, 출근 기계, 명찰)은 M2로 미루고 M1에서는 디버그 패널로 건너뜁니다 |
| 캐릭터 | 4\~5종 중 선택. 1인칭이라 모델이 보이는 곳이 없으므로 출근 기계 화면의 2D 얼굴 초상화만 필요합니다 |
| 1일차 | 주문 3\~4건 처리 후 퇴근. 매출은 잔고에 들어갑니다. 튜토리얼 3일은 캠페인 15일과 별도로 셉니다 |
| 2일차 | 매점 주문 생성을 끄고 어셔 업무만 합니다. 일반 영화는 검표가 없고 **청불 영화만** 검표합니다 |
| 청불 검표 | 입장 시작 시각에 게이트에서 입장 손님의 표와 신분증(사진과 출생연도)을 대조하는 미니게임. 미니게임 수가 많아 M2.5 구현이며 일정이 밀리면 첫 번째로 줄이는 후보입니다 |
| 필수 품목 | 메뉴와 수량에 더해 **부자재(소스, 뚜껑 등)** 도 필수. 소스는 소스 보관 서랍에서 \[E\]로 하나씩 꺼내 \[C\]로 트레이에 놓습니다. 튜토리얼의 핫도그에도 이 단계를 추가합니다 |
| 수령 판정 | 필수 품목이 하나라도 빠지면 해당 빌지 매출 0원(벌금 없음) + 평판 하락. 예전의 15\~20% 진상 환불 규칙은 삭제 |
| 인내심 | 인내심이 0이 되면 손님이 떠나고 평판이 떨어집니다 |
| 재고 | 품목별 개수로 관리하고 한 번 사면 10개(해당 재료 주문 10건분). 1일차에는 각 10개가 있고 팔 때마다 줄어듭니다 |
| 옥수수 | 포대 단위로 구매(약 5일에 한 번). 포대 1개 = 옥수수 컵 25회. 컵 1회 = 팝퍼기 1회 조리(라지 8회분)로 가정합니다 |
| 영업 준비 필수 | 주문 모니터 켜기 하나(켜지 않으면 영업 시작 불가). 소다타워·팝퍼기·튀김기 켜기는 필수가 아니며, 켜지 않은 머신은 첫 사용 시 예열 애니메이션 후 사용 가능 |
| 매니저 NPC | 사무실에서 \[E\]로 호출하면 진상 손님이 있는 카운터로 가서, 외계어 말풍선 대화를 몇 번 나누고 자동 해결. M2.5에서 구체화 |
| 탄 팝콘 체험 (12/21 확정) | 튜토리얼 #15에서 첫 팝콘을 의도적으로 태웁니다. 완료 후 15초 동안 팝퍼기 전원 스위치를 잠그고(튜토리얼 전용 `InteractionLock`), 탄 팝콘 발생 시 잠금 해제 → `[E]` 청소 → #15-1에서 재조리 후 제때 끄기를 교육합니다. 18초/15초 값은 기존 ScriptableObject를 그대로 쓰고 튜토리얼에서 바꾸지 않습니다. 필요한 `StepCondition`: `OnPopcornBurnt`(탄 팝콘 발생 대기), `OnCleanCompleted`(청소 완료 대기) |
| 디버그 패널 | **M1 최우선.** 튜토리얼 건너뛰기, 시간 건너뛰기, 돈과 아이템 지급 |

### 6.1 M1 작업 목록 변경

1. 디버그 패널 (가장 먼저)
2. 회색 박스 맵, 플레이어 이동과 시점, 호버링 UI와 Emission 강조
3. 인벤토리(메인/서브 슬롯), \[E\]/\[F\]/\[C\]/\[T\]/\[Q\]/\[V\]/\[R\] 조작
4. 팝퍼기(옥수수 담기 → 솥에 넣기 → 18초 조리 → 15초 안에 전원 끄기, 안 끄면 탄 팝콘) + 팝콘 퍼담기 게이지
5. 튀김기와 전자레인지(병렬 조리), 핫도그 조립, 소스 보관 서랍(머스타드·케창·피클을 \[E\]로 하나씩 꺼내 \[C\]로 트레이에 놓기, 필수 품목)
6. 주문 모니터, 영수증 출력, 픽업존 할당, 빌지 체크리스트
7. 소다컵과 뚜껑, 호출과 수령 판정
8. `TutorialStep` 진행기와 튜토리얼 #7\~#21

### 6.2 추가 클래스 구조

```mermaid
classDiagram
    direction LR
    class TutorialManager {
        +TutorialStep Current
        +Advance()
        +Skip()
    }
    class TutorialStep {
        <<ScriptableObject>>
        +string Id
        +string Instruction
        +HighlightTarget[] Highlights
        +StepCondition Condition
    }
    class StepCondition {
        <<abstract>>
        +IsMet() bool
    }
    class ItemData {
        <<ScriptableObject>>
        +string Id
        +ItemKind Kind
        +bool CanInspect
    }
    class Inventory {
        +ItemInstance MainSlot
        +ItemInstance SubSlot
        +Swap()
        +Discard()
    }
    class StockManager {
        +Dictionary Stock
        +bool TryConsume(itemId, count)
        +Buy(itemId, bulkCount)
    }
    class MachineReadyState {
        +bool IsPoweredOn
        +PlayWarmup()
    }
    class HoverUI {
        +Show(keyHint, description)
    }
    class HighlightEffect {
        +SetYellow()
        +SetWhite()
        +Clear()
    }
    class ManagerNPC {
        +CallToCounter(counter)
        +ResolveComplaint()
    }
    class AgeCheckMinigame {
        +Show(ticket, idCard)
        +bool IsValid()
    }
    class DebugPanel {
        +SkipTutorial()
        +SkipTime()
        +AddMoney(amount)
        +GiveItem(itemId)
    }
    TutorialManager --> TutorialStep
    TutorialStep --> StepCondition
    TutorialManager ..> HighlightEffect
    PlayerInteractor ..> HoverUI
    PlayerInteractor ..> HighlightEffect
    PlayerHands --> Inventory
    Inventory o-- ItemData
    StockManager ..> ItemData
    Equipment --> MachineReadyState
    IncidentManager ..> ManagerNPC
    ScreeningManager ..> AgeCheckMinigame
    DebugPanel ..> TutorialManager
    DebugPanel ..> TimeManager
    DebugPanel ..> EconomyManager
    DebugPanel ..> Inventory
```

### 6.3 추가 확인 결과 (12/19 확정)

- 옥수수 컵 1회 = 팝퍼기 1회 조리(라지 8회분) → 맞음, 확정
- 2일차 어셔 교육에는 청불 영화를 편성 → 확정
- 튜토리얼 3일 동안은 폐업 판정을 하지 않음 → 확정. 튜토리얼 매출은 잔고에 반영됨

## 7. 디자인 패턴 적용 계획 

| 패턴 | 적용 위치 | 구현 메모 |
| :-- | :-- | :-- |
| 상태 | 하루 진행(준비, 영업, 마감, 정산), 설비(대기, 조리 중, 완료, 탄 상태), 손님, 상영 세션, 튜토리얼 진행 | 공통 `IState`와 `StateMachine<T>` 하나를 재사용 |
| 옵저버 | 시스템 간 통지(`OnOrderCompleted`, `OnScreeningEnded`, `OnDayEnded` 등) | 매니저별 C# `event` 기본, 여러 곳이 구독하는 일 시작·종료 등은 정적 `EventBus` 하나 |
| 오브젝트 풀 | 손님, 좌석 쓰레기·팝콘, 영수증, 주문 모니터 목록 항목, 효과음 | `UnityEngine.Pool.ObjectPool<T>` 내장 풀 사용 |
| 팩토리 | 주문(`OrderFactory`), 손님(`CustomerFactory`), 아이템 인스턴스(`ItemFactory`), 좌석 청소 이벤트 | 데이터(ScriptableObject)로부터 생성 |
| 전략 | 수령 판정 규칙(`IJudgeRule`), 평판 증감 계산, 손님 유입 곡선, 돌발 이벤트 효과 | 규칙이 바뀔 수 있는 곳만 적용 |
| MVP | 주문 모니터, 빌지 체크리스트, 정산, 시간표 편성, 재고 구매 | Model은 순수 C# 데이터, View는 uGUI 패시브 클래스. HUD 같은 단순 UI는 제외 |
| 싱글턴 | `GameManager`, `TimeManager`, `EconomyManager`, `ReputationManager`, `SaveSystem` 5개만 | 나머지는 참조로 연결 |
| 더티 플래그 | 빌지·주문 모니터 갱신, 평판에서 파생되는 유입 배율 | 변경이 있을 때만 다시 계산하는 `DirtyValue<T>` |

### 7.1 기술 결정

- **UI:** uGUI를 사용합니다. 
- **씬:** 타이틀 씬과 `Cinema_Main` 씬을 분리합니다. 세이브 로딩은 타이틀 씬에서 합니다.
- **입력:** Input System 6.7.0(프로젝트 기본값)을 사용합니다.

### 7.2 패턴 클래스 구조

```mermaid
classDiagram
    direction LR
    class IState {
        <<interface>>
        +Enter()
        +Tick()
        +Exit()
    }
    class StateMachine {
        +IState Current
        +ChangeState(state)
        +Tick()
    }
    class DayState
    class EquipmentState
    class CustomerState
    class SessionPhase
    class EventBus {
        <<static>>
        +Subscribe~T~(handler)
        +Publish~T~(evt)
    }
    class PoolService {
        +ObjectPool~Customer~ Customers
        +ObjectPool~Litter~ Litters
        +ObjectPool~Receipt~ Receipts
    }
    class OrderFactory {
        +Create(day, popularity) Order
    }
    class CustomerFactory {
        +Create() Customer
    }
    class ItemFactory {
        +Create(itemData) ItemInstance
    }
    class IJudgeRule {
        <<interface>>
        +Evaluate(order, tray) JudgeResult
    }
    class RequiredItemRule
    class ExtraItemRule
    class DirtyValue {
        +bool IsDirty
        +T Value
        +Set(value)
    }
    class OrderMonitorModel
    class OrderMonitorPresenter
    class OrderMonitorView
    class BillModel
    class BillPresenter
    class BillView
    IState <|.. DayState
    IState <|.. EquipmentState
    IState <|.. CustomerState
    IState <|.. SessionPhase
    StateMachine o-- IState
    IJudgeRule <|.. RequiredItemRule
    IJudgeRule <|.. ExtraItemRule
    OrderMonitorPresenter --> OrderMonitorModel
    OrderMonitorPresenter --> OrderMonitorView
    BillPresenter --> BillModel
    BillPresenter --> BillView
    BillModel --> DirtyValue
    OrderFactory ..> EventBus
    CustomerFactory ..> PoolService
```

### 7.3 마일스톤별 반영

- **M1:** `StateMachine`, `EventBus`, `PoolService`, `OrderFactory`, `ItemFactory`, `IJudgeRule`, 빌지·주문 모니터 MVP + 더티 플래그, 싱글턴 매니저 5개 뼈대
- **M2:** `CustomerFactory`와 손님 풀, 상영 세션 상태, 정산 MVP
- **M3:** 시간표 편성 MVP, 재고 구매 MVP, 평판 전략(유입 곡선 포함)

## 8. 참고: 새 물체를 스테인리스로 표현하기

코드: `Assets/Editor/KitchenSteelBuilder.cs`. 외부 에셋은 색 팔레트 텍스처를 함께 쓰므로, 팔레트의 회색 칸만 금속으로 바꾼 재질(`Steel_Pandazole`, `Steel_Office`, `Steel_BurgerShop`)을 씬의 설비에 입힌다. `Assets/Imported/`의 원본은 바꾸지 않는다.

### 8.1 위 세 팔레트를 쓰는 물체 (원본 재질이 `Panda Mat`, `PandaMat_URP`, `PolygonOffice_01_A`, `T_`)

1. 플레이 모드가 아닌 상태에서 `Cinema_Main` 씬에 물체를 배치한다.
2. `KitchenSteelBuilder`의 `Targets`에 계층 경로를 추가한다. 예: `"Lobby/Kitchen/새설비"`
3. 컵·거름망처럼 스테인리스가 아닌 자식이 있으면 `Excluded`에 이름 일부를 추가한다.
4. 메뉴 `CinemaRush/주방 설비 스테인리스 적용`을 실행한다.
5. 메뉴 `CinemaRush/주방 반사 프로브 배치`를 실행한다. 금속은 반사 프로브를 비추므로 배치가 바뀌면 다시 굽는다.

한두 개만 바꿀 때는 Inspector에서 `Assets/Materials/Steel_*.mat` 중 원본 팔레트에 맞는 것을 직접 지정해도 된다. 팔레트가 다른 `Steel_*` 재질을 넣으면 색이 깨진다.

### 8.2 다른 재질을 쓰는 물체

- **색 팔레트 텍스처:** `Sources`에 `{ "원본 재질 이름", "Steel_새이름" }`을 추가하면 재질과 텍스처가 만들어진다.
- **단색 재질:** 텍스처 없이 URP Lit 재질을 `Metallic 1`, `Smoothness 0.62`, 밝은 회색으로 둔다(`Dispenser_Steel` 참고).

### 8.3 주의

- 회색 판정은 채도 0.18 미만, 명도 0.24~0.76이다. 흰색과 검정은 바뀌지 않는다.
- 광택은 `SteelSmoothness`, 밝기는 `BuildMaterial`의 `light` 식으로 조절한다.
- 생성된 텍스처는 `Assets/Imported/0Selected/props/Generated/`에 저장된다. 에셋 저장소(`CinemaRush-Assets`)에도 커밋한다.
