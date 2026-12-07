# Mirror World

A **2D dual-world OpenGL platformer** built in **C# (.NET 8)** and **OpenTK 4.8.2** (OpenGL 3.3 Core).

One keyboard drives **two characters** stacked around a glowing mirror line:
- **Real World (top viewport):** normal gravity and layout.
- **Mirror World (bottom viewport):** reflected via `scale(1, -1)` with inverted gravity, an FBO wave-shimmer post-processing pass, and an asymmetric level layout.

Collect the key and reach the door by satisfying **both worlds at once**.

---

## Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`8.0.x`)
- OpenGL 3.3 Core–compatible graphics driver (Windows, Linux, or macOS)

## Build, Test & Run
```bash
# Restore and build (0 warnings, 0 errors enforced)
dotnet restore
dotnet build

# Run headless xUnit suite (82 tests, no OpenGL window required)
dotnet test

# Launch the game
dotnet run --project src/MirrorWorld.csproj
```

## Controls
| Action | Keys |
|---|---|
| **Move Left / Right** | `A` / `D` or `←` / `→` |
| **Jump / Start / Confirm** | `Space`, `W`, or `↑` |
| **Restart Level** | `R` |
| **Quit** | `Esc` |

## Levels
| # | Level | Mechanic Introduced | File |
|---|---|---|---|
| 1 | **First Reflection** | Inverted gravity jump symmetry (no hazards) | [level1_first_reflection.json](assets/levels/level1_first_reflection.json) |
| 2 | **Different Ground** | World-only spike hazards | [level2_different_ground.json](assets/levels/level2_different_ground.json) |
| 3 | **Key Below** | Cross-world unlock (Mirror key unlocks Real door via `GameEventBus`) | [level3_key_below.json](assets/levels/level3_key_below.json) |
| 4 | **Crossroads** | World-only amber/cyan platforms requiring coordinated landings | [level4_crossroads.json](assets/levels/level4_crossroads.json) |

## Repository Layout
```text
MirrorWorld/
├── assets/
│   ├── levels/              # JSON levels (level1_first_reflection.json ... level4_crossroads.json)
│   ├── shaders/             # GLSL 330 Core shaders (sprite.vert/frag, mirror.vert/frag)
│   └── sprites/             # Pixel-exact RGBA atlases (tileset, characters, items, font)
├── docs/
│   └── TECHNICAL_REPORT.md  # Reflection maths, architecture diagrams, and OpenGL pipeline
├── project plan/            # Engineering specification (MirrorWorld_Engineering_Plan.md/.pdf)
├── src/
│   ├── Program.cs           # Composition root and input DI wiring
│   ├── Core/                # Contracts, GameEventBus, GameContext, GameConstants, GameWindow
│   ├── Rendering/           # ShaderProgram, Texture2D, SpriteBatch, Camera2D, ViewportLayout, FrameBuffer, MirrorShimmerPass, LevelRenderer
│   ├── MirrorLogic/         # MirrorTransform, WorldPair, MirrorSyncService
│   ├── World/               # LevelLoader, LevelData, TileMap, CollisionResolver, Spike, Key, Door, WinCondition
│   ├── Player/              # Character, PhysicsSystem, KeyboardInputProvider, CharacterRenderer
│   └── Game/                # GameStateManager, GameResources, Screens (Menu/Playing/Outcome), HudRenderer, BitmapFont
└── tests/
    └── MirrorWorld.Tests/   # 82 headless xUnit tests
```

## Documentation & Engineering Standards
- **Technical Report (Maths, Diagrams & Pipeline):** [docs/TECHNICAL_REPORT.md](docs/TECHNICAL_REPORT.md)
- **Asset Atlas & JSON Schema:** [assets/README.md](assets/README.md)
- **Engineering Plan:** [MirrorWorld_Engineering_Plan.md](project%20plan/MirrorWorld_Engineering_Plan.md)
- Every `.cs` file in `src/` stays under **200 lines** using Newspaper Layout, with `TreatWarningsAsErrors` enabled and strict decoupling between game logic and OpenGL.
