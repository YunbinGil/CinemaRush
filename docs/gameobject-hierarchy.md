# GameObject Hierarchy (Object Diagram)

Scene layout for the main gameplay scene `Cinema_Main`. M1 uses gray-box (primitive or ProBuilder) geometry. Asset swaps only touch `Visual` children, so logic scripts stay on the root of each object.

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

    Halls --> SheetRack["SheetRack"]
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

## Current scene (M1, #77)

The diagram above is the target design. This is what `Cinema_Main` holds now.

```text
Systems/Orders
Player
Environment/
  GrayboxGeometry/{Perimeter, InteriorWalls}/<wall group>/Visual/{Wall_NN, Door_NN, Upper_*}
  GrayboxGeometry/Ceiling/Visual/Ceiling_01
  Lighting/{Directional Light, Global Volume}
  Lighting/Lamps/{Kitchen/Pendant_NN, <area>/Industrial{1,2}_NN}  (area: Hall, ScreenRooms,
            Corridor, West, Storage, Office, East, Console, Restroom, StaffCorridor)
  Grid, NavMesh
Lobby/
  EntryGate/{TicketCheckPoint, Item_Broom}
  Counter/{DrawerUnit, CounterTop, OrderMonitor, LostAndFoundBox, Items, payment terminals, monitor, computer setup}
  Kitchen/{Fryer, Microwave, PopperSet, SodaDispenser_Main, SodaDispenser_West, Fridge_Single,
           Fridge_Double, KitchenCabinet_01..06, tables, griller, props and stock piles}
  PickupArea/{PickupZone_1..5, PickupCustomerZone, PickupCrowdArea}
  Storage/{Shelf_1..3, SmallStorage_Shelf, WestShelf_01..03}
  Office/{OfficeRoom, OfficeWalls, OfficeInteriorWalls, ConsoleRoom/ControlPanel, ConsoleWalls,
          Door_Office_Tutorial, Door_Office}
  Customers/{SpawnPoint, ExitPoint}
Hallway and Screens/{SheetRack, BroomStand, RestroomHall, Restroom, StaffCorridor, ...}  (StaffCorridor links the hall to ConsoleRoom;
  the closed area north of it is reserved for screen 3)
UI
_Debug
```

`Kitchen/Dispenser_Graybox` and `Kitchen/Fridge` are kept, disabled.

## Notes
- Scene roots are `Systems`, `Player`, `Environment`, `Lobby`, `UI` (canvases and `EventSystem`) and `_Debug`. Loose items on the counter go under `Lobby/Counter/Items`.
- Prefab candidates: `Equipment` (one prefab per type), `PickupZone`, `Seat`, `ScreenRoom`, `Customer`.
- Screens 2 and 3 are disabled until unlocked and are enabled by `UpgradeData` effects.
- `PickupCrowdArea` is a NavMesh zone where waiting customers scatter. They walk to the pickup zone when called.
- Ticket purchase and counter order customers have no fixed location. `IncidentManager` spawns them at the counter as events.
