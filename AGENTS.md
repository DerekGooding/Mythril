# Mythril

An incremental RPG in .NET 10 and Blazor WebAssembly, played at https://DerekGooding.github.io/Mythril. The project is built by AI agents; its owner sets the direction.

## Projects

- `Mythril.Data`: all game rules. `GameStore` holds an immutable `GameState` and changes it only through actions in its reducer. `ResourceManager`, `JunctionManager` and `InventoryManager` sit on top of it.
- `Mythril.Blazor`: the UI. Logic belongs in `ViewModels/`, `Services/` or `Mythril.Data`, not in components.
- `Mythril.Headless`: the balance simulation, which plays the game through `Mythril.Data` with three simulated heroes.
- `Mythril.Tests`: MSTest and bUnit tests, including the rules for game content and source.
- `Mythril.E2E`: Playwright tests that play the published game in a browser.

## Commands

```
dotnet test Mythril.Tests                  # fast; run after every change
dotnet test Mythril.E2E                    # publishes the game and tests it in Chromium, which it installs itself
dotnet run --project Mythril.Blazor        # play locally
dotnet run --project Mythril.Headless      # full balance report in output/
cd Mythril.Tests; dotnet stryker           # mutation tests, 10+ minutes; run `dotnet tool restore` first
```

## Workflow

- Features and content are committed to `main`. Pushing `main` deploys the game when CI passes, so run both test projects first.
- Tooling, refactoring and cleanup go on a branch.
- A bug fix comes with a test that fails without the fix.
- When a check fails, fix the cause. Lowering a threshold or loosening a check needs the owner's agreement.

## Game content

- `Mythril.Blazor/wwwroot/data/content_graph.json` is the only content file. Its format is in `docs/content-format.md`.
- A test fails when total completion time moves more than 15% from `Mythril.Tests/pacing_baseline.json`. Update the baseline only when the change in pacing is intended, and say so in the commit.
- `docs/design-decisions.md` records the owner's rulings on game design. Read it before changing mechanics or balance. If it doesn't answer a design question, ask the owner, then record the answer there.
- `docs/game_design_roadmap.md` lists planned work and `docs/Playtest_Feedback.md` holds the owner's own notes.

## Code

- Warnings are errors. Tests find elements by `data-testid`, so give new interactive elements one.
- The game loop, `DashboardViewModel.TickOnceAsync`, finishes tasks. Components only show state and pass on what the player does, because they may not be on screen. `Home.razor` renders `PartyPanel` twice, for mobile and desktop.
- The world screen is the main screen (`Mythril.Blazor/World` and `wwwroot/js/world.js`). Blazor sends it snapshots; it must not render or call JavaScript on every tick. `?world=0` opens the old screen, which will be removed.
- Changing the save format means updating both `SaveAsync` and `LoadAsync` in `PersistenceService`, and existing saves must still load.
- Prefer small, focused files, but don't split a class only to make a file shorter.
