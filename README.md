#  BUGS & GUNS 🔫

<div align="center">

[![Unity Version](https://img.shields.io/badge/Unity-6000.3-black?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/)
[![C#](https://img.shields.io/badge/Code-C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![URP](https://img.shields.io/badge/Render-URP-blue?style=for-the-badge&logo=unity&logoColor=white)](https://unity.com/srp/universal-render-pipeline)

**An isometric roguelite shooter built around modular, data-driven and scalable game systems: procedural graph-based maps, a composable card system, enemy object pooling and event-driven combat.**

*Survive five increasingly difficult days in a bug-infested house that is rebuilt every time you leave it.*

</div>

---

## 🎬 Gameplay Preview

<div align="center">
 <img width="600" height="338" alt="BugsAnd Guns-Demo (1)" src="https://github.com/user-attachments/assets/c979c051-b0ea-4788-b0f3-9fd0ca0eb2ae" />

</div>

<br>

<table>
  <tr>
    <td align="center"><i>📸 [ Screenshot: combat ]</i></td>
    <td align="center"><i>📸 [ Screenshot: card selection ]</i></td>
    <td align="center"><i>📸 [ Screenshot: minimap exploration ]</i></td>
  </tr>
  <tr>
    <td align="center"><b>Room Encounters</b></td>
    <td align="center"><b>Card Upgrades</b></td>
    <td align="center"><b>Fog-of-War Minimap</b></td>
  </tr>
</table>

---

## 🧭 Engineering at a Glance

| System | Technique | What it buys |
| :--- | :--- | :--- |
| **Map Generation** | Undirected graph, recursive backtracking, BFS validation | A new, always-completable layout every day |
| **Card System** | ScriptableObject strategy pattern and composition | New upgrades authored in the Inspector |
| **Enemy Lifecycle** | Object pooling with full state reset | Enemies are recycled instead of destroyed |
| **Spawning** | Multi-stage NavMesh validation, done once per encounter | Enemies only spawn where they can reach you |
| **Combat Flow** | State machine driven by C# events | No per-frame polling for wave progress |
| **On-Hit Effects** | Interface dispatch with a `readonly struct` context | New weapon behaviors without editing the gun |

---

## 🧠 Design Philosophy

1. **Data first, GameObjects second.** The map exists as a pure graph before a single room is instantiated, so it can be validated, rejected and regenerated cheaply.
2. **Content is data, behavior is code.** Designers tune cards, stats and room pools through assets and Inspector fields.
3. **Systems announce, they don't reach in.** Wave, card, spawn and enemy systems talk through events, and the UI is a listener.
4. **Pay once, not every frame.** Expensive work (map building, NavMesh baking, spawn validation) happens at level or encounter boundaries, not during the firefight.
5. **Fail open, never trap the player.** If spawning fails or no cards remain, the room unlocks and the run continues.

---

## ⚙️ Gameplay Engineering & Architecture

### 1. 🗺️ Graph-Based Procedural Map Generation

* **The Problem:** Placing rooms at random easily produces overlaps, unreachable areas, an exit next to the spawn, or a corridor that plays the same way every time.
* **The Solution:** Generation is split into a **logical layer** (graph data) and a **physical layer** (Unity prefabs). The layout is solved and validated entirely in data, then built.

```mermaid
flowchart LR
    A["Recursive backtracking<br/>lays a grid path"] --> B["Path becomes<br/>a room graph"]
    B --> C["Optional loop edges<br/>validated with BFS"]
    C --> D["Room prefabs<br/>instantiated"]
    D --> E["Doors linked<br/>by direction"]
    E --> F["NavMesh baked<br/>at runtime"]
    F --> G["Minimap built from<br/>the same graph"]
```

**Guaranteed main path (recursive backtracking)**
* A self-avoiding walk on a 2D grid places each room, trying the four directions from a random starting one.
* If the walk traps itself, it unwinds and tries another branch instead of restarting from scratch. This keeps generation correct as room counts grow.
* Every room sits on this path, so **no room can ever be disconnected**.

**Loops with rules (breadth-first search)**
* A straight path is predictable, so later days can add shortcut edges between grid-adjacent rooms, creating alternate routes and loops (from Day 3 onward).
* Each shortcut is added **tentatively**, BFS recomputes every room's shortest distance from the start, and the edge is **rolled back** if it breaks either rule:
  * The exit must be at least **3 doors away**, forcing at least two combat rooms.
  * The exit must be **strictly the farthest room** on the map.
* Per-room door limits are enforced (Start: 3, Combat: 4, Exit: 1), so the graph never asks for a door a prefab doesn't have.
* Loop generation is **capped at 20 attempts** and falls back to the valid main path, so loading can never hang.

**Decoupling topology from world space**
* Rooms are physically spaced in a line along the X axis, while their **logical grid positions** decide which doors connect and how the minimap draws.
* Doors teleport the player to their partner's entry point.
* **Why it matters:** room art can never overlap regardless of the layout the algorithm produces, and level designers build each room in isolation.

**Variety without repetition**
* Room selection uses a three-tier filter: unused this run → unused this day → any.
* With 7 combat rooms and at most 6 combat slots in a day, **no combat room repeats within a day**.

**Safe runtime rebuilds**
* Old rooms are deactivated before `Destroy` (which is deferred to the end of the frame), so dead geometry never leaks into the new NavMesh.
* `Physics.SyncTransforms()` runs before baking so navigation matches the new room positions.
* The exit trigger only **queues** the next day. `LevelManager` rebuilds in `Update`, never tearing down the level from inside a physics callback.

**Scaling difficulty**

| Day | Rooms | Combat Rooms | Enemies per Room |
| :-: | :-: | :-: | :-: |
| 1 | 4 | 2 | 5 |
| 2 | 5 | 3 | 7 |
| 3 | 6 | 4 | 9 |
| 4 | 7 | 5 | 11 |
| 5 | 8 | 6 | 13 |

<table>
  <tr>
    <td align="center"><i>📸 [ Day 1 minimap ]</i></td>
    <td align="center"><i>📸 [ Day 5 minimap with loops ]</i></td>
  </tr>
  <tr>
    <td align="center"><b>Day 1</b></td>
    <td align="center"><b>Day 5</b></td>
  </tr>
</table>

---

### 2. 🃏 Modular, Data-Driven Card System

* **The Problem:** Hardcoding upgrades as `if (hasRapidFire)` checks scatters card logic across movement, shooting and UI code, and every new card makes it worse.
* **The Solution:** A card is a **ScriptableObject asset** holding a list of **effect assets**. The manager applies effects without knowing what any of them do.

```mermaid
classDiagram
    class CardPool
    class CardDefinition
    class CardEffect {
        <<abstract>>
        +Apply(CardContext)
    }
    class StatModifierEffect
    class BurnOnHitEffect
    class IOnHitEffect {
        <<interface>>
        +OnHit(HitContext)
    }
    CardPool o-- CardDefinition
    CardDefinition o-- CardEffect
    CardEffect <|-- StatModifierEffect
    CardEffect <|-- BurnOnHitEffect
    IOnHitEffect <|.. BurnOnHitEffect
```

**Strategy pattern and composition**
* Each `CardEffect` implements its own `Apply`. There is no type-checking or `switch` over card names.
* Cards **compose** multiple effects: *Hot Rod* is simply a speed modifier plus a fire-rate modifier, with zero new code.
* Effects receive a narrow `CardContext` (stats and on-hit effects only), which limits what a card is able to touch.

**Two families of upgrades**
* **Passive stat modifiers** change Move Speed, Fire Rate, Damage or Range.
* **Behavioral effects** register an `IOnHitEffect` that runs when a bullet connects.

**Non-destructive stat math**
* Base values are never overwritten. Modifiers are stored separately and tagged with their source, so temporary or removable buffs are supported by design.
* Final value: `(base + flat bonuses) × (1 + sum of percent bonuses)`.
* **Why it matters:** percentages add instead of compounding. Four *Heavy Rounds* give +100% damage, not +144%, which keeps balance predictable.

**Fair offers (weighted sampling without replacement)**
* Each card has a tunable `weight`. A selected card is removed from the candidates, so **one offer never shows duplicates**.
* Cards at their `maxStacks` are filtered out, which also bounds how large the modifier list can grow.

**Guardrails for content authors**
* `OnValidate` warns about missing IDs, empty effects and duplicate IDs **in the editor**.
* The same data is re-validated at runtime before an offer is built.
* Ownership counts live in `CardManager`, not on the assets, so **no run state leaks into ScriptableObjects** between play sessions.

**Decoupled UI**
* `CardManager` raises `OfferReady` and `CardPicked`. `CardSelectionUI` only listens and reports a choice back.
* The UI pauses the game, then **restores the previous** time scale and cursor state.
* A frame guard stops the click that picks a card from also firing the gun.

| Card | Rarity | Effect | Max Stacks |
| :--- | :-: | :--- | :-: |
| Mr. Speedy | Common | +15% move speed | 5 |
| Rapid Fire | Common | +20% fire rate | 4 |
| Heavy Rounds | Common | +25% damage | 4 |
| Hot Rod | Common | +10% move speed and fire rate | 3 |
| Burn | Rare | 10 damage per second for 3 seconds | 1 |

<div align="center">
  <i>📸 [ GIF: choosing a card and seeing the upgrade in action ]</i>
</div>

---

### 3. ♻️ Enemy Object Pooling

* **The Problem:** Calling `Instantiate` and `Destroy` for every enemy creates CPU cost on spawn and garbage for the collector to clean up, which shows up as hitches mid-fight.
* **The Solution:** A **grow-on-demand pool**. An inactive enemy is reused if one exists, and a new one is created only when all are busy. Death deactivates the enemy instead of destroying it.
* **The Payoff:** A full five-day clear spawns **200 enemies** from a pool that never needs more than **13 instances**.

**Pool hygiene (where pooling bugs usually hide)**

| Recycled state | How it is reset |
| :--- | :--- |
| Health and death flag | `Respawned()` restores both |
| Movement speed | Re-rolled from the **prefab's** speed, so random variation never accumulates across reuses |
| Burn status | Cleared and removed in `OnDisable` |
| Position | Set **before** reactivation, so the enemy never flashes at its old location |
| Event subscriptions | Unsubscribed on death and on teardown |

---

### 4. 🎯 Efficient Spatial Queries & Validated Spawning

* **The Problem:** A random point on the floor might be inside furniture, on top of a table, cut off from the player, or right on top of them.
* **The Solution:** Every candidate must pass a filter pipeline, ordered so that the most expensive test runs last.

| Stage | Check | Prevents |
| :-: | :--- | :--- |
| 1 | `NavMesh.SamplePosition` within 1 unit | Non-walkable points |
| 2 | Height within 0.4 of the floor | Spawning on furniture |
| 3 | Inside the room bounds | Spawning outside the room |
| 4 | At least 2 units from the player | Unfair instant damage |
| 5 | `NavMesh.CalculatePath` is complete | Enemies stranded behind obstacles |

**Performance choices**
* Validation runs **once per encounter**, not once per frame.
* A **single `NavMeshPath` object is reused** across all candidates rather than allocating one per attempt.
* The search is **hard-capped at 100 attempts**, and valid positions are cycled if there are fewer than needed.
* Queries use the enemy agent's own `agentTypeID` and `areaMask`, so "valid" means valid for *that* enemy.

**Shooting and aiming**
* The gun and laser sight share **one raycast method**, so the laser shows exactly what the shot will hit.
* Trigger colliders are ignored, so door and damage sensors never block bullets.
* Mouse aiming intersects a **mathematical plane** at gun height, avoiding a physics query against the floor and correcting for the angled camera.

---

### 5. 🔁 Event-Driven Wave State Machine

* **The Problem:** Checking every frame whether all enemies are dead is wasteful and prone to double-triggering rewards.
* **The Solution:** An explicit state machine advanced by events (`EnemySpawned`, `Died`, `CardPicked`). `WaveManager` has no `Update` loop.

```mermaid
stateDiagram-v2
    [*] --> Starting
    Starting --> Spawning: enter uncleared room
    Spawning --> WaitingForEnemies: all spawned
    WaitingForEnemies --> ChoosingCard: all defeated
    ChoosingCard --> Intermission: card picked
    Intermission --> Spawning: next room
```

* Living enemies are tracked in a `HashSet`, so the same enemy can't be counted twice.
* Pending and living enemies are counted separately, so killing the first enemy before the second spawns doesn't end the wave early.
* Doors lock during combat and cleared rooms stay cleared.
* Spawning is staggered with a coroutine to spread the cost over time.
* The HUD updates only when something changes.

---

### 6. 🔥 Extensible Combat Pipeline

* **The Problem:** If the gun knows about every status effect, each new effect means editing shooting code.
* **The Solution:** The gun loops over `IOnHitEffect` implementations and passes each a `HitContext`, a `readonly struct` passed by `in` reference to avoid copies.

**Burn, built to be frame-rate independent**
* Damage is applied in fixed ticks from accumulated time, so burn deals the same total at 30 FPS or 240 FPS.
* Re-hitting an enemy **refreshes** the duration instead of stacking damage.
* The tick timer is **not reset** on refresh, so rapid fire can't keep pushing the next tick away.

---

### 7. 🧩 Graph-Driven Minimap

* Built directly from the same `RoomData` graph as the level, so it **cannot drift out of sync** with the real layout.
* **Fog of war:** visiting a room reveals its neighbors without exposing the whole map.
* The current room stays centered, and colors mark current, unexplored, start and exit rooms.
* It redraws only on room transitions.

<div align="center">
  <i>📸 [ GIF: minimap revealing rooms ]</i>
</div>

---

### 8. ✨ Game Feel & Robustness

* **Device hot-swapping:** aiming switches between mouse and gamepad live, with a stick dead zone against drift.
* **Frame-rate independent movement** with normalized input, so diagonals aren't faster.
* **Teleport-aware animation:** directional animations come from actual displacement, and large jumps from door teleports are ignored.
* **Fair damage:** overlapping enemies don't multiply contact damage.
* **Exploit-proof healing:** a `HashSet` of `(day, room)` pairs grants recovery only on first visits.
* **Risk and reward:** furniture is destructible but costs points, with `Breakable` attached automatically by hierarchy convention.
* **Layered audio:** one-shot effects and the looping damage sound use separate sources, so stopping one never cuts off the other.

---

## 📈 Built to Scale

| To add... | You need to... | Code changes |
| :--- | :--- | :-: |
| A new stat upgrade card | Create effect and card assets, add to the pool | **None** |
| A multi-effect card | List several effects on one card | **None** |
| A new combat room | Build a prefab with `NorthDoor`, `SouthDoor`, `EastDoor`, `WestDoor` and a `Floor`, then add it to the list | **None** |
| Different wave pacing | Edit `WaveManager` Inspector values | **None** |
| A new on-hit behavior | Subclass `CardEffect` and implement `IOnHitEffect` | One new class |

---

## 🛠️ Technical Stack

* **Engine:** Unity 6000.3 (Universal Render Pipeline)
* **Language:** C#
* **Unity Systems:** AI Navigation (NavMesh), Input System, ScriptableObjects, TextMesh Pro, uGUI
* **Key Patterns:** Object Pooling, Strategy, Observer (C# events), State Machine, Component Composition, Singleton Managers
* **Algorithms:** Recursive Backtracking, Breadth-First Search, Weighted Random Sampling

---

## 🔍 For Code Reviewers (Running Locally)

1. **Clone the repository:**

       git clone https://github.com/FolaAdesanya13/Bugs-Guns.git

2. **Open in Unity:** in **Unity Hub**, select **Add project from disk** and choose the cloned folder (recommended: **Unity 6000.3.10f1**).
3. **Play:** open `Assets/Scenes/BugsAndGuns.unity` and press Play.

**Where to look first**

| Folder or file | Contents |
| :--- | :--- |
| `Assets/scripts/MapGeneration/` | Graph generation, doors, rooms, minimap |
| `Assets/scripts/Cards/` | Card data, effects and selection UI |
| `Assets/scripts/Waves/` | Encounter state machine |
| `Assets/scripts/EnemySpawn.cs` | Object pool and spawn validation |
| `Assets/scripts/Combat/`, `Assets/scripts/Stats/` | Hit effects, health and stat modifiers |

📄 [Final Report](Assets/Documentation/Final_Report.pdf) · 🎨 [Asset Credits](Assets/Documentation/AssetCredits.pdf)

---

## 👥 Authors

* **Fola Adesanya**:
  * Email: folaadesanya13@gmail.com
  * Phone number: 443-514-9221
  * LinkedIn: https://www.linkedin.com/in/fola-adesanya/
* **Anthony Qi**: *[ Anthony's role / systems ]*
  * GitHub: https://github.com/AnthonyQi
