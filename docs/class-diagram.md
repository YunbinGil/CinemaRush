# Class Diagram

Cinema part-time job simulator, Unity 6000.7.1f1. Core managers, data (ScriptableObject), player, orders, customers, screenings.
Customer rules (from review comments): only the **entry queue** is a real line. Ticket purchase and counter order are rare **events** (IncidentManager). Pickup waiting area is a **crowd** near the counter, not a line. A customer walks to the counter when called.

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
        +bool TrySpend(source, amount)
        +Charge(source, amount)
        +DayLedger CloseDay(day)
        +bool IsBankrupt()
    }
    class SettlementManager {
        +RecordIncident(type, resolved, starsDelta, reward)
        +Action~DayReport~ DayClosed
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
    SettlementManager --> EconomyManager
    SettlementManager --> ReputationManager
    IncidentManager ..> SettlementManager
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

## Notes
- Systems talk through C# events (`OnOrderCompleted`, `OnScreeningEnded`, `OnDayEnded`). Only the core managers are singletons.
- `OrderJudge` is a pure function of `Order` and `Tray`, so it is easy to unit test.
- All numbers live in ScriptableObjects (`GameConfig`, `BalanceTable`, data assets), not in code.
- Ticket purchase and counter order customers are spawned by `IncidentManager` as rare events. They are not part of the regular `CustomerSpawner` flow.
