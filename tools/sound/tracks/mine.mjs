// The five notes low and slow, with a far hammer, for everything under the ground.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    Bm Bm G G Em Em F#m F#m
    Bm Bm G D Em G A Bm
    G D/F# Em Bm G D/F# A Bm`);
const isCalm = bar => bar >= 16;

const tune = melody(`
    B3:2 D4:1 F#4:1 | A4:1.5 F#4:.5 F#4:2 | B3:2 D4:1 G4:1 | F#4:3 -:1 | E4:2 G4:1 B4:1 | A4:1.5 G4:.5 E4:2 | F#4:4 | . |
    B3:2 D4:1 F#4:1 | A4:1.5 F#4:.5 D5:2 | B4:2 G4:2 | A4:3 -:1 | G4:2 E4:2 | D4:2 B3:2 | C#4:2 E4:2 | B3:3 -:1 | .*8`, beats);
const answer = melody(`
    .*3 | -:2 B4:1 D5:1 | E5:4 | B4:4 | C#5:4 | A4:2 C#5:2 | D5:4 | F#5:4 | D5:4 | F#5:4 | G5:4 | D5:4 | E5:4 | D5:4 |
    D5:1 B4:1 G4:2 | A4:4 | G4:1 B4:1 E5:2 | D5:4 | B4:1 D5:1 G5:2 | F#5:4 | E5:2 C#5:2 | B4:4`, beats);
const hammer = eachBar(chords, beats, (chord, bar, at) => bar % 2 ? [] : [{ at: at + 1, length: 1, note: chord.notes[2] + 24 }, { at: at + 2.5, length: 1, note: chord.notes[2] + 24, level: 0.4 }]);
const bells = melody('.*16 | B5:2 D6:2 | F#6:4 | E6:2 G5:2 | F#5:4 | B5:2 D6:2 | A5:4 | E6:2 A5:2 | F#5:4', beats);

const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 2, null, 5, null, 3, null] : [0, null, 1, 2, null, 6, 3, null], n => [0.9, 0, 0.6, 0.5, 0.6, 0.5, 0.5, 0][n]);
const bass = eachBar(chords, beats, (chord, bar, at) => [{ at, length: 3, note: chord.bass }, { at: at + 3, length: 1, note: chord.fifth }]);
const pulse = eachBar(chords, beats, (chord, bar, at) => isCalm(bar) ? [] : [{ at, length: 0.3, note: 0 }, { at: at + 2.5, length: 0.3, note: 0, level: 0.5 }]);

/** The second part wakes with the Stone Note. */
export default {
    name: 'mine', tempo: 72, beats, bars: chords.length,
    parts: [
        [
            { instrument: 'harp', notes: harp, level: 0.95, pan: 0.25, loose: true },
            { instrument: 'chords', notes: held(chords, beats), level: 0.55, pan: -0.15 },
            { instrument: 'bass', notes: bass, level: 0.4, loose: true },
            { instrument: 'horn', notes: tune, level: 0.7, pan: -0.05, loose: true },
            { instrument: 'bell', notes: hammer, level: 0.28, pan: 0.6 },
            { instrument: 'drum', notes: pulse, level: 0.4 },
        ],
        [
            { instrument: 'strings', notes: answer, level: 0.65, pan: 0.3 },
            { instrument: 'bell', notes: bells, level: 0.6, pan: -0.45 },
        ],
    ],
};
