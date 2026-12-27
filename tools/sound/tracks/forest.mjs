// The five notes as a slow dance in B minor, for the woods.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 3;
const chords = harmony(`
    Bm G D A Bm Em F#m F#m
    Bm G D A G A Bm Bm
    D A/C# Bm Bm G D/F# Em F#m
    D A G D Em A Bm Bm
    Em G D A Em G F#m F#m`);
const isCalm = bar => bar >= 32;

const five = 'D4:2 F#4:1 | A4:2 B4:1 | D5:3 | C#5:1 B4:1 A4:1';
const tune = melody(`
    ${five} | B4:2 F#4:1 | G4:2 E4:1 | F#4:3 | . |
    ${five} | B4:2 D5:1 | C#5:2 A4:1 | B4:3 | . |
    F#5:3 | E5:2 D5:1 | D5:3 | B4:1 A4:1 F#4:1 | G4:2 B4:1 | A4:2 F#4:1 | E4:3 | F#4:3 |
    F#5:3 | E5:2 C#5:1 | D5:2 B4:1 | A4:3 | G4:1 A4:1 B4:1 | E5:2 C#5:1 | B4:3 | . | .*8`, beats);
const answer = melody(`
    .*4 | F#5:3 | E5:3 | A5:3 | F#5:1 E5:1 C#5:1 | .*4 | B5:3 | A5:3 | F#5:3 | D5:1 F#5:1 A5:1 |
    A4:3 | A4:3 | F#4:3 | D4:3 | D5:3 | D5:3 | B4:3 | A4:3 | A4:3 | A4:3 | G4:3 | F#4:3 | E4:3 | E4:3 | D4:1 F#4:1 A4:1 | B4:3 |
    . | G5:2 B5:1 | A5:3 | E5:3 | G5:2 B5:1 | D6:3 | C#6:2 A5:1 | F#5:3`, beats);
const bells = melody(`
    .*7 | -:1 C#6:1 A5:1 | .*7 | -:1 F#6:1 D6:1 | .*15 | -:1 D6:1 B5:1 | E5:3 | D5:3 | F#5:3 | A5:3 | E5:3 | B5:3 | A5:3 | F#5:3`, beats);

const bass = eachBar(chords, beats, (chord, bar, at) => [
    { at, length: 2, note: chord.bass },
    { at: at + 2, length: 1, note: chord.bass > 43 ? chord.bass : chord.bass + 7 }]);
const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 3, null, 6, null] : [0, 2, 3, 6, 3, 2], n => [0.8, 0.45, 0.55, 0.5, 0.5, 0.4][n]);

/** The second part wakes with the forest's own note. */
export default {
    name: 'forest', tempo: 92, beats, bars: chords.length,
    parts: [
        [
            { instrument: 'harp', notes: harp, level: 0.85, pan: -0.25, loose: true },
            { instrument: 'chords', notes: held(chords, beats), level: 0.5, pan: 0.15 },
            { instrument: 'bass', notes: bass, level: 0.38, loose: true },
            { instrument: 'clarinet', notes: tune, level: 0.75, pan: -0.05, loose: true },
        ],
        [
            { instrument: 'flute', notes: answer, level: 0.6, pan: 0.3, loose: true },
            { instrument: 'bell', notes: bells, level: 0.45, pan: 0.45 },
            { instrument: 'strings', notes: held(chords, beats, [3]), level: 0.4, pan: -0.35 },
        ],
    ],
};
