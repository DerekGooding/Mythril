// The theme of the game, for the map. Its first bars walk up the five notes of the story: Root D, Stone F#, Tide A, Storm B, Heart D.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    D Bm G D/F# G D Em A
    D Bm G D/F# Em D/F# A D
    Bm G A F#m G A Bm Asus
    G D/F# Em A G D/F# Em Asus`);
const isCalm = bar => bar >= 24;

const five = 'D4:1 F#4:1 A4:2 | B4:1.5 A4:.5 F#4:2 | D4:1 F#4:1 A4:1 B4:1 | D5:3 -:1';
const tune = melody(`
    ${five} | D5:1.5 C#5:.5 B4:2 | A4:1 B4:1 F#4:2 | G4:1 F#4:1 E4:1 F#4:.5 E4:.5 | E4:3 -:1 |
    ${five} | E5:1.5 D5:.5 B4:2 | A4:1 F#4:1 A4:2 | G4:1.5 F#4:.5 E4:1 C#4:1 | D4:3 -:1 |
    F#5:3 E5:1 | D5:2 B4:2 | E5:3 D5:1 | A4:3 -:1 | B4:2 D5:2 | C#5:2 A4:2 | B4:1 A4:1 F#4:2 | E4:3 -:1 | .*8`, beats);
const farBells = melody('D5:4 | . | F#5:4 | . | A5:4 | .*3 | D5:4 | . | F#5:4 | . | B5:4 | A5:4 | . | D5:4 | . | D5:4 | .*2 | B5:4 | . | F#5:4 | .*9', beats);
const above = melody(`
    F#5:4 | D5:4 | B4:2 D5:2 | A4:4 | D5:4 | F#5:2 E5:2 | B5:2 E5:2 | C#5:4 |
    F#5:4 | D5:4 | B4:2 D5:2 | A4:4 | G5:4 | F#5:2 D5:2 | E5:2 C#5:2 | D5:4 |
    B4:4 | G4:4 | C#5:2 A4:2 | C#5:4 | G4:4 | E5:4 | D5:4 | D5:2 E5:2 |
    B4:4 | A4:4 | G4:4 | A4:2 C#5:2 | D5:4 | A4:4 | B4:4 | D5:2 E5:2`, beats);
const bells = melody(`
    .*3 | -:1 D6:1 F#6:1 A6:1 | .*3 | -:1 A5:1 C#6:1 E6:1 | .*3 | -:1 D6:1 F#6:1 A6:1 | .*3 | -:1 A6:1 F#6:1 D6:1 | .*8 |
    D5:2 F#5:2 | A5:4 | B5:4 | . | D6:2 B5:2 | A5:4 | F#5:2 G5:2 | E5:4`, beats);
const horn = melody(`
    .*8 | F#3:2 A3:2 | D4:4 | B3:4 | A3:4 | B3:4 | A3:4 | C#4:2 A3:2 | A3:4 |
    D4:4 | D4:4 | C#4:3 E4:1 | C#4:4 | D4:4 | E4:4 | D4:4 | D4:2 E4:2 |
    .*4 | D4:1 F#4:1 A4:1 B4:1 | D5:3 A4:1 | G4:4 | D4:2 E4:2`, beats);

const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 2, null, 5, null, 6, null] : bar % 2 ? [0, 2, 3, 6, 7, 6, 3, 2] : [0, 1, 2, 3, 6, 3, 2, 1],
    n => [0.8, 0.45, 0.55, 0.5, 0.6, 0.45, 0.5, 0.4][n]);
const bass = eachBar(chords, beats, (chord, bar, at) => isCalm(bar)
    ? [{ at, length: 4, note: chord.bass }]
    : [{ at, length: 1.5, note: chord.bass }, { at: at + 2.5, length: 0.5, note: chord.bass }, { at: at + 3, length: 1, note: chord.bass > 43 ? chord.bass : chord.bass + 7 }]);
const beat = eachBar(chords, beats, (chord, bar, at) => bar < 8 || isCalm(bar) ? [] : [0.5, 1.5, 2.5, 3.5].map(b => ({ at: at + b, length: 0.1, note: 0 })));
const pulse = eachBar(chords, beats, (chord, bar, at) => bar < 8 || isCalm(bar) ? [] : [{ at, length: 0.3, note: 0 }]);

/** One part for the start, and one for each note that the player recovers. */
export default {
    name: 'world', tempo: 76, beats, bars: chords.length,
    parts: [
        [
            { instrument: 'harp', notes: harp, level: 1, pan: -0.2, loose: true },
            { instrument: 'chords', notes: held(chords, beats), level: 0.6, pan: 0.15 },
            { instrument: 'bell', notes: farBells, level: 0.6, pan: 0.3 },
        ],
        [{ instrument: 'bass', notes: bass, level: 0.45, loose: true }],
        [{ instrument: 'flute', notes: tune, level: 0.85, pan: -0.08, loose: true }],
        [{ instrument: 'strings', notes: above, level: 0.62, pan: 0.35 }],
        [
            { instrument: 'bell', notes: bells, level: 0.8, pan: 0.45 },
            { instrument: 'shaker', notes: beat, level: 0.32, pan: 0.4, loose: true },
            { instrument: 'drum', notes: pulse, level: 0.4 },
        ],
        [{ instrument: 'horn', notes: horn, level: 0.62, pan: -0.3 }],
    ],
};
