# Mythril

[![CI](https://github.com/DerekGooding/Mythril/actions/workflows/ci.yml/badge.svg)](https://github.com/DerekGooding/Mythril/actions/workflows/ci.yml)

[**🎮 Play Game Live**](https://DerekGooding.github.io/Mythril) | [**📱 Install Mobile App (PWA)**](https://DerekGooding.github.io/Mythril) | [**📖 How to Play**](docs/instructions.md)

> [!TIP]
> **Mobile App Installation**: Mythril is a Progressive Web App (PWA). Open [https://DerekGooding.github.io/Mythril](https://DerekGooding.github.io/Mythril) on your phone (iOS Safari or Android Chrome) and tap **Install App** or **Add to Home Screen** to play locally offline!

Mythril is an incremental RPG that runs in the browser. Three heroes walk between places on a pixel-art map, and you can open any place to watch them work.

![Three heroes at work in Greenwood Forest](docs/screenshots/forest.png)

| | |
|---|---|
| ![The map around the Village, with mist over the land that is still unknown](docs/screenshots/map.png) | ![Heroes facing the Treant Guardian in the Sacred Grove](docs/screenshots/treant.png) |

It plays the same on a phone:

<p>
  <img src="docs/screenshots/map-phone.png" width="32%" alt="The map on a phone">
  <img src="docs/screenshots/quests-phone.png" width="32%" alt="The quests of Greenwood Forest on a phone">
  <img src="docs/screenshots/hero-phone.png" width="32%" alt="A hero's stats, cadence and magic on a phone">
</p>

## ⚔️ The Game
- **Cadences** are jobs, inspired by *Final Fantasy V* and *Tactics*. They teach abilities, and the newest one a hero has equipped decides their outfit.
- **Junctioning**, inspired by *Final Fantasy VIII*, turns the magic you own into stats. There is no equipment and there are no levels.
- **Quests** send heroes to other places, where they hunt, gather, study and fight. Better stats finish them sooner.
- **The Workshop** refines what they bring home into magic and materials.
- **The story** of the Great Forge unfolds as quests are finished, and a journal keeps it.

The [How to Play](docs/instructions.md) guide explains the details, and the [face-lift plan](docs/facelift-plan.md) shows what is coming.

## 🤖 Developed by Agents
**This project is primarily built, managed, and maintained by AI agents, as a sandbox for agentic software engineering.**
From architectural design and core logic implementation to the Blazor frontend and custom DevOps pipelines, Mythril demonstrates the capabilities of agent-driven development. 

Agents follow [AGENTS.md](AGENTS.md). Every pull request and every push to `main` runs the tests described below, and `main` deploys only when they pass.

## 🛠️ Technical Stack & Architecture
- **Frontend**: Blazor WebAssembly (.NET 10) for the panels and a plain 2D canvas for the map and scenes.
- **Core Logic**: C# / .NET 10 libraries with a clean separation of concerns:
    - `ResourceManager`: The orchestrator of game state, spatial travel (`TravelService`), location auras (`LocationAuraService`), and asynchronous progression.
    - `JunctionManager`: Handles spell junctioning in the style of FF8 (heroes can share a spell, but each can put it on only one stat), Cadence assignments, and stat calculations.
    - `InventoryManager`: Manages resource collection, pinning, and capacity limits.
- **State Management**: Serialized state preservation via `PersistenceService` in `LocalStorage`.
- **Content**: One JSON file, [content_graph.json](Mythril.Blazor/wwwroot/data/content_graph.json), described in [docs/content-format.md](docs/content-format.md).
- **Testing**: MSTest, Moq and bUnit, Playwright for .NET, and Stryker.NET for mutation testing.

## ⚖️ Quality Assurance & Automated Balancing
To ensure the game remains both technically sound and balanced, we use a custom headless simulation suite:
- **Lattice Reachability Analysis**: A monotonic fixpoint solver that mathematically verifies every quest, cadence, and resource is attainable from a fresh start.
- **Path-Routed Simulation**: A character-aware simulator that models optimal gameplay paths to calculate realistic "real-world" completion times.
- **Quantitative Flow Analysis**: Models the steady-state economy to identify "starving" activities and prevent infinite resource feedback loops.
- **Pacing Baseline**: A test fails when total completion time moves more than 15% from the recorded baseline.
- **Browser Tests**: Playwright plays the published game on phone and desktop screens, by touch and by mouse. The same files are deployed when every test passes.
- **Mutation Testing**: Stryker.NET runs weekly to measure how well the tests catch broken game logic.

## 🚀 Getting Started
1. **Play**: `dotnet run --project Mythril.Blazor`
2. **Test**: `dotnet test Mythril.Tests`
3. **Browser tests**: `dotnet test Mythril.E2E` (downloads Chromium the first time)
4. **Balance report**: `dotnet run --project Mythril.Headless`
5. **Pictures in this README**: set `MYTHRIL_SCREENSHOTS=docs/screenshots` and run `dotnet test Mythril.E2E --filter ClassName=Mythril.E2E.ReadmeScreenshots`

---
*Originally developed with 💖 by Gemini CLI, continued with Antigravity, and now built with Claude Code.*

---  

## Words from the human developer

I get it. AI fatigue. I'd gloss over the majority of this as slop too, and honestly, it probably is. The reson I'm doing this project isn't for money or clout. It's to push the limits of what can be done entirely agentically. When I dip my hand into the project, it's not to build the game or even the tools around the game. It's to create the agentic DevOps that maintain a project as it scales. When something starts getting AI-sloppy, that's why I want to try and solve that mess. I see agentic development as that dirt line you can never actually sweep up. It just gets thinner and thinner. So as the project grows, so does the dirty line and additional metrics and checks and balances are put in place to reduce the slop as much as possible. Layering guard rail on guard rail. Safety net on safety, just to keep regressions low and results shiny. 

Will this be any good? Hard to say. That's the fun of it. Are there better tools out there already doing the things I'm doing? Of course. But that's not going to stop me from enjoying the journey. If anyone human is actually reading these words, thank you. That means a lot to me in this day and age. 

--- Derek Gooding
