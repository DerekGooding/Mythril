# Mythril

[![Deploy Blazor to GitHub Pages](https://github.com/DerekGooding/Mythril/actions/workflows/deploy.yml/badge.svg)](https://github.com/DerekGooding/Mythril/actions/workflows/deploy.yml)
![Tests](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_tests.json)
![Coverage](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_coverage.json)
![Monoliths](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_monoliths.json)
![Docs](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_docs.json)
![UI Integrity](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_ui.json)
![Reachability](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_simulation.json)
![Economy](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_sustainability.json)
![Optimal Completion](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_game_time.json)
![Mobile Responsive](https://img.shields.io/endpoint?url=https://DerekGooding.github.io/Mythril/health/shield_responsive.json)

[**🎮 Play Game Live**](https://DerekGooding.github.io/Mythril) | [**📱 Install Mobile App (PWA)**](https://DerekGooding.github.io/Mythril) | [**📖 How to Play**](docs/instructions.md)

> [!TIP]
> **Mobile App Installation**: Mythril is a Progressive Web App (PWA). Open [https://DerekGooding.github.io/Mythril](https://DerekGooding.github.io/Mythril) on your phone (iOS Safari or Android Chrome) and tap **Install App** or **Add to Home Screen** to play locally offline!

Mythril is a .NET 10 Blazor-based incremental RPG designed as a **sandbox for Agentic Software Engineering**. 

## 🤖 Developed by Agents
**This project is primarily built, managed, and maintained by AI agents.**
From architectural design and core logic implementation to the Blazor frontend and custom DevOps pipelines, Mythril demonstrates the capabilities of agent-driven development. 

### Agentic Principles
- **Mandate-Driven**: All development adheres to the foundational rules in [GEMINI.md](GEMINI.md).
- **Self-Validating**: Agents are responsible for the entire lifecycle: implementation, test generation, and health validation.
- **Architectural Integrity**: Heavy use of modular partial classes and specialized managers to prevent code rot and monoliths.
- **Agentic DevOps**: A custom health suite (`scripts/check_health.py`) enforces strict technical standards on every commit.

## 🛠️ Technical Stack & Architecture
- **Frontend**: Blazor WebAssembly (.NET 10) utilizing advanced Flexbox/Grid layouts for full-viewport stability.
- **Core Logic**: C# 13 / .NET 10 Libraries with a clean separation of concerns:
    - `ResourceManager`: The orchestrator of game state, spatial travel (`TravelService`), location auras (`LocationAuraService`), and asynchronous progression.
    - `JunctionManager`: Handles exclusive 1-to-1 FF8 spell junctioning, Cadence assignments, and stat calculations.
    - `InventoryManager`: Manages resource collection, pinning, and capacity limits.
- **State Management**: Serialized state preservation via `PersistenceService` in `LocalStorage`.
- **Content Management**: A Python-based **Content Manager Module** (`modules/contentManager`) provides a GUI for rapidly editing game data (Quests, Items, Cadences, Refinements) with built-in validation and automated backups.
- **Testing**: Comprehensive suite using MSTest, Moq, and bUnit. Line coverage is maintained at **>75%**.

## ⚖️ Quality Assurance & Automated Balancing
To ensure the game remains both technically sound and balanced, we use a custom headless simulation suite:
- **Lattice Reachability Analysis**: A monotonic fixpoint solver that mathematically verifies every quest, cadence, and resource is attainable from a fresh start.
- **Path-Routed Simulation**: A character-aware simulator that models optimal gameplay paths to calculate realistic "real-world" completion times.
- **Quantitative Flow Analysis**: Models the steady-state economy to identify "starving" activities and prevent infinite resource feedback loops.
- **Monolith Prevention**: Automated enforcement of a 250-line limit for all source files.

## ⚔️ Game Overview (Brief)
Mythril features a job-based progression system where you manage a party of characters.
- **Cadences**: Specialized jobs that grant unique abilities through research.
- **Junctioning**: A tactile drag-and-drop system to assign refined magic to character stats for massive bonuses.
- **World Progression**: Asynchronous quests that unlock new locations, refined through a workshop system.
- **Journaling**: A persistent historical log of all character activities and achievements.

*For detailed gameplay mechanics, see the [How to Play](docs/instructions.md) guide.*

## 🚀 Recent Updates (December 2026)
- **Pure DI & Unified Content Graph**: Replaced static `ContentHost` (`SimpleInjection`) and `Newtonsoft.Json` with an injected `GameContent` aggregate and unified `System.Text.Json` `ContentLoader` shared across Blazor, Headless, and parallel MSTest suites.
- **ViewModel & Component Hardening**: Introduced `DashboardViewModel` (single-threaded `PeriodicTimer` game loop, zero JS `eval()`), `AppInitializerService`, typed `IGameTask`/`IDroppable` contracts, and decomposed `Home.razor` / `CharacterDisplay.razor` to satisfy strict 150/100/5-inject limits.
- **FF8 Exclusive Spell Allocation & Spend-to-Weaken**: Enforced global 1-to-1 spell-to-stat junctioning with owner badges, steal notifications, Spend-to-Weaken card warnings, and immediate snackbar queue clearing on game reset.
- **Zero-Exemption Agentic DevOps & Hard-Gated CI**: Eliminated `IGNORED_FILES`, enabled `TreatWarningsAsErrors`, wired real `FlowSimulator.DetectInfiniteLoops()`, fixed the `items.json` schema bug unlocking all 48/48 quests, and hard-gated GitHub Actions CI/CD with Playwright console-error assertions.

## 🚀 Getting Started
1. **Build**: `dotnet build`
2. **Test**: `dotnet test`
3. **Health Check**: `python scripts/check_health.py`
4. **Run CMS**: `python modules/contentManager/app.py` (Requires Streamlit)
5. **Run Game**: `dotnet run --project Mythril.Blazor`

---
*Originally developed with 💖 by Gemini CLI, now powered by Antigravity and Gemini models.*

---  

## Words from the human developer

I get it. AI fatigue. I'd gloss over the majority of this as slop too, and honestly, it probably is. The reson I'm doing this project isn't for money or clout. It's to push the limits of what can be done entirely agentically. When I dip my hand into the project, it's not to build the game or even the tools around the game. It's to create the agentic DevOps that maintain a project as it scales. When something starts getting AI-sloppy, that's why I want to try and solve that mess. I see agentic development as that dirt line you can never actually sweep up. It just gets thinner and thinner. So as the project grows, so does the dirty line and additional metrics and checks and balances are put in place to reduce the slop as much as possible. Layering guard rail on guard rail. Safety net on safety, just to keep regressions low and results shiny. 

Will this be any good? Hard to say. That's the fun of it. Are there better tools out there already doing the things I'm doing? Of course. But that's not going to stop me from enjoying the journey. If anyone human is actually reading these words, thank you. That means a lot to me in this day and age. 

--- Derek Gooding
