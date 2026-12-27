# Mythril

[![CI](https://github.com/DerekGooding/Mythril/actions/workflows/ci.yml/badge.svg)](https://github.com/DerekGooding/Mythril/actions/workflows/ci.yml)

[**🎮 Play Game Live**](https://DerekGooding.github.io/Mythril) | [**📱 Install Mobile App (PWA)**](https://DerekGooding.github.io/Mythril) | [**📖 How to Play**](docs/instructions.md)

> [!TIP]
> **Mobile App Installation**: Mythril is a Progressive Web App (PWA). Open [https://DerekGooding.github.io/Mythril](https://DerekGooding.github.io/Mythril) on your phone (iOS Safari or Android Chrome) and tap **Install App** or **Add to Home Screen** to play locally offline!

Mythril is a .NET 10 Blazor-based incremental RPG designed as a **sandbox for Agentic Software Engineering**. 

## 🤖 Developed by Agents
**This project is primarily built, managed, and maintained by AI agents.**
From architectural design and core logic implementation to the Blazor frontend and custom DevOps pipelines, Mythril demonstrates the capabilities of agent-driven development. 

Agents follow [AGENTS.md](AGENTS.md). Every pull request and every push to `main` runs the tests described below, and `main` deploys only when they pass.

## 🛠️ Technical Stack & Architecture
- **Frontend**: Blazor WebAssembly (.NET 10) utilizing advanced Flexbox/Grid layouts for full-viewport stability.
- **Core Logic**: C# 13 / .NET 10 Libraries with a clean separation of concerns:
    - `ResourceManager`: The orchestrator of game state, spatial travel (`TravelService`), location auras (`LocationAuraService`), and asynchronous progression.
    - `JunctionManager`: Handles exclusive 1-to-1 FF8 spell junctioning, Cadence assignments, and stat calculations.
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
- **Browser Tests**: Playwright plays a quest in the published game, reloads to check the save, and checks the layout on seven screen sizes.
- **Mutation Testing**: Stryker.NET runs weekly to measure how well the tests catch broken game logic.

## ⚔️ Game Overview (Brief)
Mythril features a job-based progression system where you manage a party of characters.
- **Cadences**: Specialized jobs that grant unique abilities through research.
- **Junctioning**: A tactile drag-and-drop system to assign refined magic to character stats for massive bonuses.
- **World Progression**: Asynchronous quests that unlock new locations, refined through a workshop system.
- **Journaling**: A persistent historical log of all character activities and achievements.

*For detailed gameplay mechanics, see the [How to Play](docs/instructions.md) guide.*

## 🚀 Getting Started
1. **Play**: `dotnet run --project Mythril.Blazor`
2. **Test**: `dotnet test Mythril.Tests`
3. **Browser tests**: `dotnet test Mythril.E2E` (downloads Chromium the first time)
4. **Balance report**: `dotnet run --project Mythril.Headless`

---
*Originally developed with 💖 by Gemini CLI, now powered by Antigravity and Gemini models.*

---  

## Words from the human developer

I get it. AI fatigue. I'd gloss over the majority of this as slop too, and honestly, it probably is. The reson I'm doing this project isn't for money or clout. It's to push the limits of what can be done entirely agentically. When I dip my hand into the project, it's not to build the game or even the tools around the game. It's to create the agentic DevOps that maintain a project as it scales. When something starts getting AI-sloppy, that's why I want to try and solve that mess. I see agentic development as that dirt line you can never actually sweep up. It just gets thinner and thinner. So as the project grows, so does the dirty line and additional metrics and checks and balances are put in place to reduce the slop as much as possible. Layering guard rail on guard rail. Safety net on safety, just to keep regressions low and results shiny. 

Will this be any good? Hard to say. That's the fun of it. Are there better tools out there already doing the things I'm doing? Of course. But that's not going to stop me from enjoying the journey. If anyone human is actually reading these words, thank you. That means a lot to me in this day and age. 

--- Derek Gooding
