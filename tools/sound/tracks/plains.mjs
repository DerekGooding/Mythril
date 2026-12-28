// The five notes as a walking song, for the village and the open land.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    D G D A Bm G Em A
    D G D A Bm G A D
    G D/F# Em D G D/F# A A
    Bm F#m G D Em G Asus A`);
const isCalm = bar => bar >= 24;

const five = 'D4:.5 F#4:.5 A4:1 A4:.5 B4:.5 A4:1 | B4:1 D5:1 B4:1 G4:1';
const tune = melody(`
    ${five} | F#4:1.5 E4:.5 D4:2 | E4:1 F#4:1 E4:2 | F#4:.5 A4:.5 B4:1 D5:2 | B4:1 A4:1 G4:2 | G4:1 F#4:1 E4:1 G4:1 | A4:3 -:1 |
    ${five} | F#4:1.5 E4:.5 D4:2 | E4:1 A4:1 C#5:2 | D5:1 C#5:1 B4:2 | D5:1 B4:1 G4:2 | A4:1 G4:.5 F#4:.5 E4:2 | D4:3 -:1 |
    B4:1.5 A4:.5 G4:2 | A4:1 B4:1 D5:2 | E5:1.5 D5:.5 B4:2 | A4:3 -:1 | B4:1.5 A4:.5 G4:1 B4:1 | A4:1 F#4:1 D4:2 | E4:1 F#4:1 A4:2 | E4:3 -:1 |
    .*8`, beats);
const answer = melody(`
    .*2 | -:2 A5:1 F#5:1 | C#5:4 | .*2 | -:2 B5:1 G5:1 | E5:1 C#5:1 A4:2 |
    D5:4 | D5:2 G5:2 | F#5:4 | E5:4 | F#5:4 | G5:4 | E5:2 C#5:2 | D5:4 |
    D5:4 | D5:4 | G5:4 | F#5:4 | D5:4 | F#5:4 | C#5:4 | E5:4 |
    D5:1 F#5:1 A5:2 | C#5:2 A5:2 | B5:3 G5:1 | F#5:4 | G5:2 E5:2 | D5:4 | E5:2 D5:2 | C#5:4`, beats);
const bells = melody('.*7 | -:2 E6:1 A5:1 | .*7 | -:1 F#6:1 A6:1 D6:1 | .*7 | -:2 A5:1 E6:1 | .*3 | -:1 A5:1 D6:1 F#6:1 | .*3 | -:1 E6:1 C#6:1 A5:1', beats);
const horn = melody(`
    .*8 | F#3:4 | G3:4 | A3:4 | A3:4 | B3:4 | B3:4 | C#4:4 | A3:4 | B3:4 | A3:4 | B3:4 | A3:4 | B3:4 | A3:4 | C#4:4 | C#4:4 |
    D4:4 | C#4:4 | B3:4 | A3:4 | B3:4 | B3:4 | D4:4 | C#4:4`, beats);

const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 2, 3, null, 6, null, 3] : [0, null, 2, 3, 1, null, 3, 6], n => [0.85, 0, 0.5, 0.55, 0.65, 0.5, 0.45, 0.5][n]);
const bass = eachBar(chords, beats, (chord, bar, at) => isCalm(bar) ? [{ at, length: 4, note: chord.bass }]
    : [{ at, length: 1.5, note: chord.bass }, { at: at + 2, length: 1.5, note: chord.fifth }]);

/** The second part wakes with the Storm Note. */
export default {
    name: 'plains', tempo: 96, beats, bars: chords.length,
    parts: [
        [
            { instrument: 'harp', notes: harp, level: 0.9, pan: -0.25, loose: true },
            { instrument: 'chords', notes: held(chords, beats), level: 0.45, pan: 0.15 },
            { instrument: 'bass', notes: bass, level: 0.38, loose: true },
            { instrument: 'flute', notes: tune, level: 0.75, pan: -0.05, loose: true },
        ],
        [
            { instrument: 'strings', notes: answer, level: 0.6, pan: 0.35 },
            { instrument: 'horn', notes: horn, level: 0.4, pan: -0.35 },
            { instrument: 'bell', notes: bells, level: 0.5, pan: 0.45 },
        ],
    ],
};
