// The five notes in long breaths over broken chords that rise and fall like waves, for the sea and the oasis.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 3;
const chords = harmony(`
    G D/F# G A Bm A/C# D D
    G D/F# G A Bm G A A
    Em Bm G D Em Bm A A
    G A Bm A/C# D G Em Asus
    G D/F# Em Asus`);
const isCalm = bar => bar >= 32;

const tune = melody(`
    D5:3 | F#5:2 E5:1 | D5:2 B4:1 | C#5:3 | D5:2 F#5:1 | E5:3 | D5:3 | A4:3 |
    D5:3 | F#5:2 E5:1 | D5:2 B4:1 | E5:3 | F#5:2 D5:1 | B4:3 | C#5:2 B4:1 | A4:3 |
    G4:2 B4:1 | D5:2 B4:1 | B4:1 A4:1 G4:1 | A4:3 | G4:2 B4:1 | F#5:2 D5:1 | E5:3 | . |
    D4:1 G4:1 B4:1 | C#5:3 | D5:1 F#5:1 B4:1 | A4:3 | D4:1 F#4:1 A4:1 | B4:2 D5:1 | E5:2 B4:1 | A4:3 | .*4`, beats);
const low = melody(`
    .*8 | B3:3 | A3:3 | B3:3 | C#4:3 | D4:3 | D4:3 | C#4:3 | C#4:3 | B3:3 | D4:3 | D4:3 | A3:3 | B3:3 | D4:3 | C#4:3 | E4:3 |
    D4:3 | C#4:3 | D4:3 | E4:3 | F#4:3 | D4:3 | E4:3 | D4:3 | D4:3 | D4:3 | B3:3 | E4:3`, beats);
const bells = melody(`
    .*3 | -:1 E6:1 A5:1 | .*2 | -:1 A5:1 D6:1 | F#6:3 | .*3 | -:1 E6:1 A5:1 | .*2 | -:1 C#6:1 E6:1 | A6:3 | .*7 | -:1 E6:1 C#6:1 | .*7 | -:1 D6:1 A5:1 |
    D5:1 G5:1 B5:1 | A5:3 | B5:2 G5:1 | E5:3`, beats);
const shine = eachBar(chords, beats, (chord, bar, at) => [{ at, length: beats, note: chord.notes[3] + (chord.notes[3] < 64 ? 12 : 0) }]);

const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 2, null, 6, null] : bar % 2 ? [7, 6, 5, 3, 2, 1] : [0, 1, 2, 3, 5, 6], n => [0.7, 0.45, 0.5, 0.55, 0.5, 0.45][n]);
const bass = eachBar(chords, beats, (chord, bar, at) => [{ at, length: 3, note: chord.bass }]);

/** The second part wakes with the Tide Note. */
export default {
    name: 'water', tempo: 80, beats, bars: chords.length,
    parts: [
        [
            { instrument: 'harp', notes: harp, level: 0.9, pan: -0.2, loose: true },
            { instrument: 'chords', notes: held(chords, beats), level: 0.55, pan: 0.2 },
            { instrument: 'bass', notes: bass, level: 0.36, loose: true },
            { instrument: 'flute', notes: tune, level: 0.7, pan: 0.05, loose: true },
        ],
        [
            { instrument: 'horn', notes: low, level: 0.5, pan: -0.35 },
            { instrument: 'strings', notes: shine, level: 0.35, pan: 0.35 },
            { instrument: 'bell', notes: bells, level: 0.6, pan: 0.45 },
        ],
    ],
};
