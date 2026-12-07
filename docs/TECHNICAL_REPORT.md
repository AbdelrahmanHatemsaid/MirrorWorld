# Mirror World — Technical & Graphics Report

## 1. Reflection Mathematics (`MirrorTransform` & `Camera2D`)

In **Mirror World**, the horizontal mirror line sits at `y = 0` in world space:
- **Real World** occupies `y ∈ [0, 288]` (`24 × 9` tiles at `32 px` per tile).
- **Mirror World** occupies `y ∈ [-288, 0]`.

Rather than duplicating sprite geometry or maintaining separate upside-down asset sheets, a single homogeneous transformation matrix ([MirrorTransform.cs](../src/MirrorLogic/MirrorTransform.cs)) governs both visual reflection and physics symmetry:

$$
M_{\text{reflect}} = \begin{bmatrix}
1 & 0 & 0 & 0 \\
0 & -1 & 0 & 0 \\
0 & 0 & 1 & 0 \\
0 & 0 & 0 & 1
\end{bmatrix}
$$

Applying $p' = p \cdot M_{\text{reflect}}$ maps $(x, y, 0, 1) \mapsto (x, -y, 0, 1)$, and double reflection restores the identity transformation:

$$
M_{\text{reflect}} \cdot M_{\text{reflect}} = I_4
$$

### Symmetric Orthographic Projections
[Camera2D.cs](../src/Rendering/Camera2D.cs) pairs $M_{\text{reflect}}$ with two complementary orthographic projections:
- **Real World (`mirrorY: false`):** maps $[0, 768] \times [0, 288] \to [-1, 1]^2$, placing `y = 0` at the **bottom** of the top viewport (flush against the mirror line).
- **Mirror World (`mirrorY: true`):** maps $[0, 768] \times [-288, 0] \to [-1, 1]^2$, placing `y = 0` at the **top** of the bottom viewport (also flush against the mirror line).

### Inverted Physics & One-Way Platform Invariants
- **Gravity Inversion:** [PhysicsSystem.cs](../src/Player/PhysicsSystem.cs) parameterizes vertical dynamics by `gravitySign` (`+1` for Real, `-1` for Mirror):
  - Acceleration: $a_y = -g \cdot \text{gravitySign}$ ($g = 980\text{ px/s}^2$)
  - Jump impulse: $v_{y,0} = v_{\text{jump}} \cdot \text{gravitySign}$ ($v_{\text{jump}} = 460\text{ px/s}$)
- **One-Way Platforms & Sync:** [CollisionResolver.cs](../src/World/Collision/CollisionResolver.cs) treats `TileType.Platform` and `TileType.WorldOnlyPlatform` as directional landing surfaces (top face in Real World, underside in Mirror World) so ledges never snag characters horizontally. [MirrorSyncService.cs](../src/MirrorLogic/MirrorSyncService.cs) locks horizontal displacement across `WorldPair` so both reflections always remain vertically aligned.

---

## 2. Subsystem Architecture & Module Boundaries

Logic modules (`World`, `Player`, `MirrorLogic`, `Core`) never call OpenGL (`GL.*`). All GPU resources reside in `src/Rendering/`, cross-module interactions flow through `MirrorWorld.Core` interfaces and `GameEventBus`, and every `src/` file stays strictly under 200 lines.

```mermaid
flowchart TB
    Program["Program.cs (Composition Root)"] --> Game
    Program --> Core

    subgraph Game["MirrorWorld.Game (src/Game/)"]
        GSM["GameStateManager"]
        Screens["MenuScreen / PlayingScreen / OutcomeScreen"]
        UI["HudRenderer + BitmapFont"]
        GSM --> Screens
        Screens --> UI
    end

    subgraph Logic["Headless Simulation (No OpenGL Calls)"]
        ML["MirrorLogic: MirrorTransform, WorldPair, MirrorSyncService"]
        PL["Player: Character, PhysicsSystem, KeyboardInputProvider"]
        WL["World: LevelLoader, TileMap, CollisionResolver, Spike, Key, Door, WinCondition"]
        ML --> PL
        ML --> WL
        PL --> WL
    end

    subgraph Rendering["OpenGL 3.3 Core Layer (src/Rendering/)"]
        RN["ShaderProgram, Texture2D, SpriteBatch, Camera2D, ViewportLayout, FrameBuffer, MirrorShimmerPass, LevelRenderer"]
    end

    subgraph Core["Shared Contracts & Lifecycle (src/Core/)"]
        CR["IGameSystem, IInputProvider, IHazard, IInteractable, IGameScreen, GameEventBus, GameContext, GameConstants, GameWindow"]
    end

    Game --> ML
    Game --> Rendering
    Logic --> Core
    Rendering --> Core
```

### Key Decoupling Patterns
- **Event Bus (`GameEventBus`):** `Key.OnTrigger` publishes `KeyCollectedEvent`; `Door` subscribes independently, allowing a key in the Mirror World to unlock a door in the Real World (Level 3 & Level 4) with zero direct reference between `Key` and `Door`.
- **Polymorphism (`IHazard`, `IInteractable`, `IGameScreen`):** `HazardEvaluator`, `WinCondition`, and `GameStateManager` operate against interfaces instead of giant switch statements.
- **Deterministic GPU Disposal:** `GameResources` and `GameContext.DisposeResources()` dispose `FrameBuffer`, `ShaderProgram`, `Texture2D`, and `SpriteBatch` buffers in reverse creation order during `GameWindow.OnUnload`.

---

## 3. Multi-Pass OpenGL 3.3 Rendering Pipeline

[ViewportLayout.cs](../src/Rendering/ViewportLayout.cs) computes aspect-preserving `RealViewport` (top) and `MirrorViewport` (bottom) rectangles centered in the window (`960×360` each at `1280×720`):

```mermaid
flowchart LR
    P1["Pass 1: Real World\nBeginWorldPass(RealViewport)\nCamera2D(mirrorY=false)\nDirect to Default Backbuffer"] --> P2
    P2["Pass 2: Mirror World Capture\nFrameBuffer.Bind()\nCamera2D(mirrorY=true) * scale(1,-1)\nDraws into RGBA8 Texture"] --> P3
    P3["Pass 3: Shimmer Composite\nMirrorShimmerPass(MirrorViewport)\nmirror.vert + mirror.frag\nWave + Tint + Edge Glow"] --> P4
    P4["Pass 4: Seam & HUD\nEndScissorPass(FullContentViewport)\nPulsing Mirror Line + HudRenderer"]
```

---

## 4. Verification & Headless Test Suite

Because physics, mirror transformations, collision, level parsing, hazards, interactables, and screen state transitions do not call OpenGL, the entire **82-test xUnit suite** runs headlessly in under 1 second:
- **Core & Events:** `GameEventBus`, `GameContext` reverse-order `IDisposable` cleanup, `GameConstants`
- **Rendering Math & Shaders:** `SpriteRegion`, `SpriteBatch` quad/index packing, `ViewportLayout`, `Camera2D`, `MirrorShimmerPass` quad/shader uniform verification
- **Input & Physics:** `KeyboardInputProvider` DI, `CollisionResolver` axis-separated sliding & one-way platforms, normal vs. inverted gravity clamping
- **Mirror Logic & Progression:** `MirrorTransform` double-flip identity, `WorldPair` sync, `Spike` directional hitboxes, cross-world `Key`→`Door` unlocking, and **complete spawn-to-door playthrough simulations for Levels 1–4** (`LevelProgressionTests`)

### Capturing Gameplay Screenshots
To record screenshots for submission/reports, launch the game locally (`dotnet run --project src/MirrorWorld.csproj`), play through Levels 1–4, and save captures (e.g., via `Win + Shift + S` or PrintScreen) into `docs/screenshots/`:
- `01_menu.png` — Title & shimmering background preview
- `02_level2_hazards.png` — Asymmetric Real vs. Mirror spikes
- `03_level3_key_below.png` — Mirror World key & Real World door with HUD (`Level 3 - key 0/1`)
- `04_level4_crossroads.png` — World-only amber/cyan platforms finale
