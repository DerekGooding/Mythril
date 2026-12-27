// The theme of the map in slow motion and high up, for the Far Shore, where everything that was taken came from.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    D5 Gmaj D5 Gmaj Bm Gmaj Em Asus
    D5 Gmaj D/F# G Em D/F# Asus D5
    G D/F# Em Bm G D/F# Em Asus`);

const tune = melody(`
    D5:2 F#5:2 | A5:3 -:1 | B5:3 A5:1 | F#5:3 -:1 | D5:2 F#5:2 | A5:2 B5:2 | E5:4 | . |
    D5:2 F#5:2 | A5:3 -:1 | B5:1 A5:1 F#5:2 | D5:3 -:1 | E5:2 G5:2 | F#5:2 D5:2 | E5:4 | D5:3 -:1 | .*8`, beats);
const bells = melody(`
    . | . | . | -:1 D6:1 F#6:1 A6:1 | . | . | -:1 B5:1 E6:1 G6:1 | A6:4 | . | . | . | -:1 D6:1 G6:1 B6:1 | . | . | -:1 D6:1 A6:2 | . |
    B5:2 D6:2 | F#6:4 | G6:2 E6:2 | D6:4 | B5:2 G6:2 | A6:4 | G6:2 B6:2 | A6:4`, beats);
const low = melody(`.*8 | F#4:4 | G4:4 | A4:4 | B4:4 | B4:4 | A4:4 | A4:4 | F#4:4 | D4:1 F#4:1 A4:1 B4:1 | D5:4 | B4:4 | F#4:4 | G4:4 | A4:4 | G4:4 | E4:4`, beats);

export default {
    name: 'shore', tempo: 66, beats, bars: chords.length,
    parts: [[
        { instrument: 'harp', notes: broken(chords, beats, 0.5, bar => bar % 2 ? [6, null, 3, null, 2, null, 1, null] : [0, null, 2, null, 3, null, 6, null], () => 0.55), level: 1, pan: -0.3, loose: true },
        { instrument: 'chords', notes: held(chords, beats, [1, 2]), level: 0.6, pan: 0.15 },
        { instrument: 'bass', notes: eachBar(chords, beats, (chord, bar, at) => [{ at, length: 4, note: chord.bass }]), level: 0.26 },
        { instrument: 'flute', notes: tune, level: 0.6, pan: -0.05, loose: true },
        { instrument: 'strings', notes: low, level: 0.5, pan: 0.35 },
        { instrument: 'bell', notes: bells, level: 0.5, pan: 0.45 },
    ]],
};
