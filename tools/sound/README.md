# Sound tools

These scripts make every sound of the game. The build doesn't use them, and they aren't published: only `Mythril.Blazor/wwwroot` is.

```
npm ci                                                                  # once, for the MP3 encoder
node effects.mjs ../../Mythril.Blazor/wwwroot/assets/sound              # all effects, a few seconds
node music.mjs ../../Mythril.Blazor/wwwroot/assets/sound/music world    # one track, or all without a name, about a minute each
node music.mjs --measure world                                          # only measures
node ambience.mjs ../../Mythril.Blazor/wwwroot/assets/sound/ambience   # the ambience of all places
node clashes.mjs world                                                  # looks for wrong notes
```

- `tracks/`: the music, one file for each track. Its `parts` are added one by one, and each step is a version of the track.
- `compose.mjs`: turns written melodies and chords into notes.
- `instruments.mjs`: the instruments and the echo.
- `audio.mjs`: files, loudness, peaks and spectrum.

The same script always makes the same file. After a change, copy `start` and `end` into `assets/sound/manifest.json`, which [art-credits.md](../../docs/art-credits.md) explains, and add new files to the credits there. The measurements can't tell whether something sounds good: a person has to listen.
