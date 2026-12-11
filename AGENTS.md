# Specialized Agents for Mythril

This project uses agentic workflows to maintain its health and quality.

## Available Sub-Agents
- **codebase_investigator**: Architectural mapping and root-cause analysis.
- **cli_help**: Support for Gemini CLI features.

## Health Mandates
- **Monolith Prevention**: Files must be under 250 lines.
- **Test Coverage**: Minimum 70%. Currently maintained >89%.
- **Documentation**: Staleness is tracked locally. Must be updated every 8 file changes.
- **Feedback Integrity**: Every cleared item in `docs/feedback/` or `docs/errors/` must have a corresponding technical resolution file in `docs/resolution/`.

## Architecture & State
- **ResourceManager**: Core game engine managing quests, locations, and global state.
- **JunctionManager**: Handles character-cadence assignments and stat calculations.
- **InventoryManager**: Manages items, spells, and capacity enforcement.
- **Persistence**: Automated via `PersistenceService`.
- **Theming**: UI styles are standardized using CSS variables. Components should always use variables (e.g., `var(--card-bg)`).

## Testing Infrastructure
- **Headless Testing**: `Mythril.Headless` verifies game logic and data integrity.
- **Live Diagnostics**: `TestRunner.razor` provides runtime state snapshots and automated visual theme audits.

## Recent Improvements (December 2026)
- **Pure DI & Zero-Dependency Domain**: Replaced `ContentHost` (`SimpleInjection`) and `Newtonsoft.Json` with injected `GameContent`, pure `GameStore` reducers, typed `IGameTask`, and `HiddenCadenceRules`.
- **ViewModel & Component Limits**: Added `DashboardViewModel` (`PeriodicTimer` loop, no JS `eval`), `AppInitializerService`, and decomposed `Home.razor` & `CharacterDisplay.razor` below 150 markup / 100 code-behind / 5 inject limits.
- **FF8 Exclusive Spells & Reset Polish**: Enforced 1-to-1 global spell-to-stat junctioning with Spend-to-Weaken warnings and immediate snackbar queue clearing on reset.
- **Spatial Travel & Location-Wide Cadence Auras**: Added `TravelService` shortest-path biome travel (`TravelTask`, mobility abilities `Deep Dive`, `Wayfinder`, `Riftstep`) and `LocationAuraService` co-location synergies (`Essence Harvest` `+25%` drops, `Bastion` `-10%` stat gates, `Lethal Cadence` `-15%` quest time).
- **Zero-Exemption DevOps**: Removed `IGNORED_FILES`, enforced `TreatWarningsAsErrors`, branch coverage (`>=60%`), 100% quest reachability + 0 infinite loops, and hard-gated GitHub Pages CI/CD.
