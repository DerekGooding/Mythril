# Art and sound credits

Where every shipped image and sound comes from and the licence that allows shipping it. Add a line here with every new asset. Nothing from Hunyuan3D, HY-Motion or MusicGen may ship.

## Sources

| Source | Licence | Used for |
| --- | --- | --- |
| Own work | The project's own | Everything not listed below |
| MPFB2 and MakeHuman assets | CC0 (the MPFB2 program itself is GPL and isn't shipped) | Bodies and base clothes |
| CMU Graphics Lab motion capture, clip 16_15 | Free for any use, including commercial | The walk |
| Z-Image Turbo | Apache 2.0 | Concept drawings (not shipped) and three icons |
| Stable Diffusion XL base 1.0 | CreativeML Open RAIL++-M, commercial use allowed | Location backgrounds, the Treant Guardian and the story pictures |

## Assets

In `Mythril.Blazor/wwwroot/assets/world`:

| File | Made from |
| --- | --- |
| `protagonist_*.png`, `wifu_*.png`, `himbo_*.png` | MPFB2 bodies and base clothes, with outfits, hair and tools of our own, posed and rendered in Blender. The walk is CMU 16_15; every other action is our own. |
| `goblin.png`, `elder.png`, `foreman.png`, `villager.png`, `miners.png`, `lostminers.png` | MPFB2 bodies, reshaped or dressed and animated by us |
| `bat.png`, `spider.png`, `slime.png`, `thornling.png`, `sandshark.png`, `guardian.png`, `shade.png`, `slaghound.png`, `pagemoth.png`, `bellcrab.png`, `stormkite.png`, `crystal_warden.png`, `construct.png`, `sovereign.png`, `storm_warden.png`, `tide_warden.png`, `hearth.png`, `forge.png`, `spring.png`, `briarfire.png`, `veil.png`, `voidorb.png`, `tear.png`, `fissure.png`, `fallen.png`, `pylon.png`, `dive.png`, `fournotes.png`, `crucible.png`, `rod.png`, `hollow.png`, `echostag.png`, `breach.png`, `heartnote.png`, `sparktrail.png`, `riftdoor.png`, `beacons.png`, `stormleash.png`, `shoresparks.png`, `sparkbowl.png`, `greatforge.png`, `rootawake.png`, `sluice.png`, `bellows.png`, `stormlantern.png`, `mendmill.png` | Own work, modelled and animated by script |
| `village.png`, `greenwood_forest.png`, `forgotten_mines.png`, `ancient_ruins.png`, `ancient_library.png`, `sacred_grove.png`, `sun_drenched_plains.png`, `hidden_oasis.png`, `tidal_caverns.png` | SDXL, reduced to the game's palette |
| `crystal_peaks.png`, `mythril_sanctum.png`, `void_rift.png`, `old_foundry.png`, `drowned_belfry.png`, `stormspire.png`, `quiet_fields.png`, `the_far_shore.png` | SDXL, recoloured and reduced to the game's palette, with the landmarks and some of the floors built by us: the crystals, the sealed door, the tear, the crucible, the bells, the copper cap, the floating steps, the lightning, the green hill and the field, the holes in the sky, the beach and the figure in the water |
| `treant.png` | SDXL for the tree, cut out and recoloured by us, with a face drawn by hand |
| `props.png`, `tiles.png` | Own work |

In `Mythril.Blazor/wwwroot/assets/story`, the still pictures of the acts:

| File | Made from |
| --- | --- |
| `the_quiet_forge_opening.png` | SDXL, reduced to the game's palette |
| `the_quiet_forge_closing.png` | SDXL, turned to night and given its fire by us |
| `four_notes_opening.png` | SDXL, with a sky of dusk by us, reduced to the game's palette |
| `four_notes_closing.png` | SDXL, recoloured by us, with the four notes in the door drawn by hand |
| `what_was_taken_opening.png` | SDXL, without its colours except for the last strip, with the windmills, the hills and the dead tree by us |
| `what_was_taken_closing.png` | SDXL, with the forge, its light, the meadow and the six notes drawn by script |

In `Mythril.Blazor/wwwroot/assets/sprites`:

| File | Made from |
| --- | --- |
| `basic_gem.png`, `fire_shard.png`, `log.png` | Z-Image Turbo, reduced to the game's palette |
| `gold.png`, `mana_leaf.png`, `ancient_bark.png`, `moonberry.png`, `potion.png`, `herb.png`, `fire_i.png`, `ice_i.png`, `lightning_i.png`, `web.png`, `ice_shard.png`, `crystal_shards.png`, `slime.png`, `iron_ore.png`, `lost_parchment.png`, `mythril_spark.png`, `water_i.png`, `cure_i.png`, `earth_i.png`, `haste_i.png`, `blue_coral.png`, `leather.png`, `solar_essence.png`, `sun-baked_scale.png`, `oasis_scale.png`, `luminous_algae.png`, `pure_water_crystal.png`, `root_note.png`, `archive_fragment.png`, `fire_ii.png`, `ice_ii.png`, `lightning_ii.png`, `earth_ii.png`, `water_ii.png`, `shadow_i.png`, `void_shard.png`, `void_essence.png`, `mythril_aegis.png`, `sovereign_core.png`, `slag.png`, `iron_ingot.png`, `mythril_component.png`, `conduit.png`, `storm_feather.png`, `bell_bronze.png`, `cipher_tome.png`, `stone_note.png`, `tide_note.png`, `storm_note.png`, `heart_note.png`, `hollow_ash.png`, `echo_glass.png`, `first_song.png`, `cure_ii.png`, `haste_ii.png`, `shadow_ii.png`, `magma.png`, `tempest.png`, `radiance.png`, `tuning_fork.png` | Own work |

In `Mythril.Blazor/wwwroot/assets/sound`:

| File | Made from |
| --- | --- |
| `axe-1.wav`, `axe-2.wav`, `axe-3.wav`, `strike-1.wav`, `strike-2.wav`, `strike-3.wav`, `gather-1.wav`, `gather-2.wav`, `gather-3.wav`, `pickaxe.wav`, `defeat.wav`, `complete.wav`, `unlock.wav`, `craft.wav`, `equip.wav`, `refused.wav`, `full.wav`, `story.wav`, `tap.wav`, `ready.mp3`, `research.mp3`, `party.mp3`, `boss.mp3`, `victory.mp3`, `act-opens.mp3`, `act-closes.mp3`, `note-root.mp3`, `note-stone.mp3`, `note-tide.mp3`, `note-storm.mp3`, `note-heart.mp3` | Own work: calculated from sine waves and filtered noise by `tools/sound/effects.mjs`, without samples or AI models. The MP3 files are encoded with LAME, which isn't shipped |
| `world-0.mp3`, `world-1.mp3`, `world-2.mp3`, `world-3.mp3`, `world-4.mp3`, `world-5.mp3`, `forest-0.mp3`, `forest-1.mp3`, `plains-0.mp3`, `plains-1.mp3`, `mine-0.mp3`, `mine-1.mp3`, `water-0.mp3`, `water-1.mp3`, `library-0.mp3`, `library-1.mp3`, `boss-0.mp3`, `silence-0.mp3`, `silence-1.mp3`, `shore-0.mp3`, `ending-0.mp3` | Own work: composed by us and calculated by `tools/sound/music.mjs`, without samples or AI models. Encoded with LAME, which isn't shipped |
| `forest.mp3`, `plains.mp3`, `mine.mp3`, `water.mp3`, `library.mp3`, `silence.mp3` in `ambience` | Own work: calculated from filtered noise and short tones by `tools/sound/ambience.mjs`, without samples or AI models. Encoded with LAME, which isn't shipped |

The small pictures of the panels (`World/PixelIcons.cs`) and their frames (`css/pixel.css`) are our own work.

## Fonts

`Mythril.Blazor/wwwroot/assets/fonts/jersey-10.woff2` is Jersey 10 by the Soft Type Project Authors, under the SIL Open Font License 1.1, whose text ships beside it as `jersey-10-OFL.txt`. Ours holds only the letters for Latin languages. Each pixel of a letter is 75 of its 1400 units, so its edges are hard only at a size of 56/3 pixels, or a multiple of that. The notices, the story card and the names on the map use it, and the names, headings and buttons of the panels.

`Mythril.Blazor/wwwroot/assets/fonts/ark-pixel-12.woff2` is Ark Pixel (12px, proportional, Latin) by TakWolf, under the SIL Open Font License 1.1, whose text ships beside it as `ark-pixel-12-OFL.txt`. Ours holds only the letters for Latin languages. It is sharp at 12px and its multiples. The sentences in the panels use it.

Pixelify Sans and Jersey 15 are under the same licence, so they may ship too if their licence texts do.

## World manifest

`assets/world/manifest.json` tells `js/world-art.js` what there is to draw. Whatever it doesn't name is drawn as a placeholder shape.

- `sheets`: an image with frames of `frame` pixels in `columns` columns. `anchor` is the point of a frame that stands on the ground, and `heights` is how far each outfit reaches above it. A clip has its first frame `start`, its number of `frames`, its `fps`, and optionally the `order` in which they play.
- `heroes`: the sheets of a hero for the map and for scenes. Clips are named `outfit/action`, and `base` is the outfit without a cadence.
- `outfits`: the cadences that have an outfit, in the order in which they are acquired. The last one that a hero has equipped decides their look.
- `tasks`: what a hero does during a quest, and what stands `at` that many pixels from them: a `prop`, a `monster` with the clips `idle`, `hit` and `defeated`, or the sheet of a person or thing `beside` them with the clip `idle`. The first of several heroes works to the left, so everything is drawn for a hero who faces right. A monster with `back` is so large that it stands behind all heroes, and in the middle of the scene, with the one who fights it on its left and everyone else beside them or on its right.
- `sprites`: the props, as x, y, width and height in the `props` image.
- `tiles`: the ground of the map.
- `scenes`: the background of a location. Heroes stand at its `anchor`, and `top` and `bottom` fill what a tall or wide screen leaves over. Until every one-time quest there that has a `story` is done, the scene is drawn with less colour. `muted` says how much less, from 0 to 1, and most places leave it out.

## Sound manifest

`assets/sound/manifest.json` tells `js/sound.js` what there is to hear. Whatever is missing is silent.

- `effects`: a file for each effect, or a list of takes that are played in turn. Those named in `GameSound` follow what happens in the game, in lower case, `tap` is for buttons and `defeat` for a monster that falls.
- `work`: the effect of a clip, and the frame of it in which the tool or hand arrives. `onMonster` replaces the effect in a hunt.
- `music`: a looping track for each kind of region, and `World` for the map. A region with `null` has that of the map. `versions` are files of the same length: the map has one for each number of notes recovered, from none, and a region has one for before and one for after its own note. `Boss` plays in the scene of a fight whose monster has `back` in the world manifest. The loop runs from `start` to `end`, in seconds. What `tools/sound/music.mjs` prints belongs here.
  `Ending` is played `once`, when an act with `song` closes.
- `places`: locations that don't sound like the rest of their region, and the name of what they have in `music` and `ambience` instead. The second version of their music plays once the place is restored.
- `ambience`: a quiet loop for each kind of region, in the same form as `music`. It follows the volume of the effects, and the map has none.
