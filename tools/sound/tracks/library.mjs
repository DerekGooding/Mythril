// The five notes with much room between them, for old places where somebody once wrote everything down.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    Em Bm G D Em Bm A A
    G D/F# Em Bm G D/F# Asus A
    Em D/F# G A Em G Asus Bm`);
const isCalm = bar => bar >= 16;

const tune = melody(`
    B4:2 G4:1 E4:1 | F#4:3 -:1 | D4:1 G4:1 B4:2 | A4:3 -:1 | B4:2 E5:1 D5:1 | D5:2 B4:2 | A4:1 B4:1 C#5:2 | A4:3 -:1 |
    D5:2 B4:1 G4:1 | A4:2 F#4:2 | G4:1 B4:1 E5:2 | D5:3 -:1 | B4:2 G4:2 | A4:1 F#4:1 D4:2 | E4:2 D4:2 | E4:3 -:1 | .*8`, beats);
const song = melody(`
    .*3 | -:2 D5:1 F#5:1 | G5:4 | F#5:4 | E5:4 | C#5:4 | B4:1 D5:1 G5:2 | F#5:4 | B4:2 G5:2 | F#5:2 D5:2 | D5:4 | F#5:4 | E5:2 A5:2 | C#5:4 |
    D5:1 E5:1 B5:2 | A5:4 | B5:2 G5:2 | A5:4 | B4:1 E5:1 G5:2 | B5:4 | A5:2 D5:2 | B4:4`, beats);
const bells = melody(`
    D6:4 | . | . | F#5:4 | . | . | E6:4 | . | D6:4 | . | . | F#6:4 | . | . | A5:4 | . | B5:2 G5:2 | F#5:4 | D6:2 B5:2 | E6:4 | G5:2 B5:2 | D6:4 | A5:2 E6:2 | D6:4`, beats);
const above = eachBar(chords, beats, (chord, bar, at) => [{ at, length: beats, note: chord.notes[3] }, { at, length: beats, note: chord.notes[2] + 12 }]);

const harp = broken(chords, beats, 0.5, bar => isCalm(bar) ? [0, null, 2, null, null, 5, null, null] : [0, null, 2, null, 3, null, 6, null], n => [0.8, 0, 0.55, 0, 0.55, 0.5, 0.5, 0][n]);
const bass = eachBar(chords, beats, (chord, bar, at) => [{ at, length: 4, note: chord.bass }]);

/** The second part wakes with the Heart Note. */
export default {
    name: 'library', tempo: 70, beats, bars: chords.length,
    parts: [
        [
            { instrument: 'harp', notes: harp, level: 0.8, pan: -0.3, loose: true },
            { instrument: 'chords', notes: held(chords, beats), level: 0.65, pan: 0.15 },
            { instrument: 'bass', notes: bass, level: 0.34, loose: true },
            { instrument: 'clarinet', notes: tune, level: 0.62, pan: -0.05, loose: true },
            { instrument: 'bell', notes: bells, level: 0.4, pan: 0.45 },
        ],
        [
            { instrument: 'flute', notes: song, level: 0.6, pan: 0.2, loose: true },
            { instrument: 'strings', notes: above, level: 0.32, pan: -0.35 },
        ],
    ],
};
