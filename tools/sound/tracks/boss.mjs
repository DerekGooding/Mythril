// The five notes against a wall of low strings, for the fights with the wardens. A fight takes many minutes, so it drives without shouting.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    Bm Bm G G Em Em F#m F#m
    Bm A/C# D G Em Bm A F#m
    G A Bm Bm G A D F#m
    Em G Bm A Em G A F#m
    Bm Bm G F#m`);
const isCalm = bar => bar >= 24 && bar < 32;

const tune = melody(`
    .*4 | B3:3 D4:1 | E4:3 D4:1 | C#4:2 A3:2 | F#3:3 -:1 |
    D4:1 F#4:1 A4:1.5 B4:.5 | C#5:2 A4:2 | D5:1.5 C#5:.5 A4:2 | B4:3 -:1 | G4:1 B4:1 E5:2 | D5:2 B4:2 | C#5:1.5 B4:.5 A4:2 | F#4:3 -:1 |
    D4:1 G4:1 B4:2 | C#5:2 E5:2 | F#5:3 D5:1 | B4:3 -:1 | D5:2 B4:1 D5:1 | E5:2 C#5:2 | D5:1 A4:1 F#4:2 | C#4:3 -:1 |
    .*12`, beats);
const above = melody(`
    .*8 | F#5:4 | E5:4 | F#5:4 | D5:4 | B4:4 | F#5:4 | E5:4 | C#5:4 | B5:4 | A5:4 | F#5:2 B5:2 | F#5:4 | G5:4 | A5:4 | F#5:4 | C#5:4 |
    E5:3 G5:1 | D5:4 | F#5:3 D5:1 | C#5:4 | B4:3 E5:1 | D5:4 | C#5:4 | A4:4 | B4:4 | F#5:4 | D5:4 | C#5:4`, beats);
const bells = melody('.*24 | E5:2 B5:2 | G5:2 D6:2 | F#5:2 B5:2 | E5:2 C#6:2 | G5:2 E6:2 | D6:2 B5:2 | A5:2 E6:2 | C#6:2 A5:2 | .*4', beats);

const drive = eachBar(chords, beats, (chord, bar, at) => isCalm(bar)
    ? [{ at, length: 2, note: chord.bass }, { at: at + 2, length: 2, note: chord.fifth }]
    : [0, 0.5, 1.5, 2, 3, 3.5].map((b, i) => ({ at: at + b, length: 0.5, note: i === 5 ? chord.fifth : chord.bass, level: i % 3 ? 0.7 : 1 })));
const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 2, null, 3, null, 2, null] : [0, 2, 3, 2, 6, 3, 2, 3], n => [0.8, 0.4, 0.5, 0.4, 0.55, 0.4, 0.5, 0.4][n]);
const drums = eachBar(chords, beats, (chord, bar, at) => isCalm(bar) ? [{ at, length: 0.3, note: 0, level: 0.7 }] : [0, 1.5, 2, 3.5].map(b => ({ at: at + b, length: 0.3, note: 0, level: b % 2 ? 0.55 : 1 })));
const beat = eachBar(chords, beats, (chord, bar, at) => isCalm(bar) ? [] : [0.5, 1, 1.5, 2.5, 3, 3.5].map(b => ({ at: at + b, length: 0.1, note: 0, level: b % 1 ? 0.6 : 1 })));

export default {
    name: 'boss', tempo: 104, beats, bars: chords.length,
    parts: [[
        { instrument: 'bass', notes: drive, level: 0.45, loose: true },
        { instrument: 'harp', notes: harp, level: 0.75, pan: -0.3, loose: true },
        { instrument: 'chords', notes: held(chords, beats), level: 0.6, pan: 0.15 },
        { instrument: 'horn', notes: tune, level: 0.75, pan: -0.1, loose: true },
        { instrument: 'strings', notes: above, level: 0.65, pan: 0.35 },
        { instrument: 'bell', notes: bells, level: 0.55, pan: 0.45 },
        { instrument: 'drum', notes: drums, level: 0.5 },
        { instrument: 'shaker', notes: beat, level: 0.3, pan: 0.4, loose: true },
    ]],
};
