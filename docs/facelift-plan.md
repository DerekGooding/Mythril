# Face-lift plan

The goal is a 16-bit pixel art world as the main screen, and 6 to 8 hours of content. The owner's choices are in [design-decisions.md](design-decisions.md).

Work goes live on `main` as it is finished, without waiting for a phase to end. The owner plays the live game and gives feedback from there. All tests must pass first, and existing saves must keep loading.

## Phase 1: Foundations

Little of this is visible, but later phases depend on it.

- [x] Complete tasks in the game loop, whether or not anything is on screen.
- [x] Make the simulator play like a real party: three workers, the real starting stats of 10, real spell stack sizes, every input of a recipe, and gold from the workshop. Today's 129-minute result depends on these errors.
- [ ] Redesign progression from start to finish: the stat formula, when each stat can be raised, unlock order, quest times, costs and rewards. Today 29 of the 48 quests are first finished after minute 121 of the simulated run, the hour-long final boss shrinks to about 27 seconds at its required stats, and early tasks use stats the player can't raise yet. The proposal is in [progression-design.md](progression-design.md). The owner approved it on 2026-12-26. The formula and stages 1 to 4 are built; stages 5 and 6 come with the Phase 5 content.
- [x] Give Mountain Crush, Master Slayer and Mass Refine an effect.
- [x] Close the unlimited Cure I and Ancient Bark loop, and make the simulator detect loops like it.
- [x] Move travel routes, map positions and hidden cadence thresholds from code into the content file.
- [x] Let content be renamed without breaking saves.

Done when: a simulated three-hero run has no gap of more than 15 minutes without something new, and the new pacing baseline is agreed.

## Phase 2: Style test

The owner approved the look on 2026-12-27.

- [x] One hero in three outfits (no cadence, Recruit and Arcanist), built in 3D and rendered to sprites: walking, idle and chopping.
- [x] One animated monster that isn't humanoid, to prove that creatures can be made.
- [x] One location background, a set of ground tiles and eight item icons, all in one 32-colour palette.
- [x] A mock-up of the map screen on desktop and phone, using that art.

## Phase 3: First playable slice

- [x] A map of the Village, Greenwood Forest and the road between them, with all three heroes. Other locations stay reachable through a list.
- [x] A scene for each of the two locations, showing who is there and what they are doing.
- [x] Quests, party, inventory, cadences and workshop as panels: from the side on desktop, from the bottom on phones.
- [x] Assigning by tapping a location, a quest and a hero, as well as by dragging. The same for junctioning.

The world is the main screen since 2026-12-27. The old screen stays at `?world=0` for one release, with a link to it in the menu. Everything it does can be done in the new one, except switching to the light theme, which is dropped.

Locations without art get a simple scene in the colours of their region (`wwwroot/js/world-plain.js`). It gives way by itself as soon as a location is in `assets/world/manifest.json`.

Done when: it holds 30 frames per second on the owner's phone, which is still to be tried.

## Phase 4: The whole world

- [ ] Map, scenes and art for all 12 current locations.
- [ ] An outfit for each of the 10 cadences on each hero. The equipped cadence with the highest priority sets the look.
- [ ] Animated monsters for every hunting quest.
- [ ] Icons for every item, stat, ability and cadence. 13 of the 40 items have none today.
- [x] Sound effects. Sounds and music each have a volume control in the menu, and music is off until the player turns it on. Work is heard only in its scene, and a sound that keeps coming back gets quieter.
- [ ] A music loop for the map and for each kind of region. The player for them is ready: `assets/sound/manifest.json` has a place for each track.
- [ ] Remove the old screen, `?world=0`, its links and the light theme, once the new screen has been live for one release.

## Phase 5: Content and story

Three acts, each released on its own with its story, locations, quests, cadence abilities, recipes, art and music.

- [ ] Act 1: today's early and middle game, with its empty stretches filled.
- [x] Act 2: the industrial and elemental chains (roadmap item 7), the Ancient Library (item 8) and party quests (item 6).
- [ ] Act 3: today's late game spread out into a proper finale, with surge quests (item 5).

The acts are planned in detail in [story-and-content.md](story-and-content.md).

Done when: the simulator and the owner's own playthrough both land at 6 to 8 hours.

## How art is made

- Characters are 3D models rendered down to sprites, because sprites generated directly can't be animated consistently. Backgrounds, icons and portraits are generated as still images.
- Tiles are 16 pixels, heroes 32 on the map and 48 in scenes, and scenes 320 by 180. Art is scaled only by whole numbers.
- The map and scenes are drawn on a plain 2D canvas. Blazor sends it a snapshot when a task starts or ends, and the canvas animates in between.
- Only models whose output may be shipped are used. The asset pipeline's `asset_pipeline_queue_3d` tool runs Hunyuan3D, whose output may not be, so 3D goes through `cast_build.py`.

## Team

- **Systems engineer**: game rules, simulator, saves and content data.
- **World engineer**: the map, scenes, panels, input and sound. Also owns browser tests and performance.
- **Art director**: style, sprites, backgrounds, icons and music from the asset pipeline.

The lead plans, reviews each change, merges and deploys.
