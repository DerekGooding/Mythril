// The First Song, heard once: the five notes one by one, a sixth that nobody had heard before, E, and then the whole theme.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony(`
    D5 D5 D5 D5
    D Bm G D/F# G D Em A
    D Bm G D/F# Em A
    G A D5 D5 D5 D5`);
const isOpen = bar => bar < 4, isLast = bar => bar >= 20;

const notes = melody('D5:2 F#5:2 | A5:2 B5:2 | D6:4 | E6:4 | .*14 | D5:1 F#5:1 A5:1 B5:1 | D6:1 -:1 E6:2 | .*4', beats);
const tune = melody(`
    .*4 | D4:1 F#4:1 A4:2 | B4:1.5 A4:.5 F#4:2 | D4:1 F#4:1 A4:1 B4:1 | D5:3 -:1 | D5:1.5 C#5:.5 B4:2 | A4:1 B4:1 F#4:2 | G4:1 F#4:1 E4:1 F#4:.5 E4:.5 | E4:3 -:1 |
    D5:1 F#5:1 A5:2 | B5:1.5 A5:.5 F#5:2 | D5:1 F#5:1 A5:1 B5:1 | A5:3 -:1 | G5:1.5 F#5:.5 E5:2 | E5:2 C#5:2 | D5:2 B4:2 | C#5:2 E5:2 | D5:4 | .*3`, beats);
const above = melody(`
    .*4 | F#5:4 | D5:4 | B4:2 D5:2 | A4:4 | D5:4 | F#5:2 E5:2 | B5:2 E5:2 | C#5:4 | F#4:4 | D5:4 | B4:4 | A4:4 | B4:4 | A4:4 | B4:4 | A4:4 | F#4:4 | A4:4 | .*2`, beats);
const horn = melody(`
    .*4 | .*4 | B3:4 | A3:4 | G3:4 | A3:4 | F#3:2 A3:2 | D4:4 | B3:4 | A3:4 | B3:4 | E4:2 C#4:2 | D4:4 | E4:4 | D4:1 F#4:1 A4:2 | D4:4 | .*2`, beats);

const bass = eachBar(chords, beats, (chord, bar, at) => isOpen(bar) || bar > 21 ? [] : isLast(bar) ? [{ at, length: 4, note: chord.bass }]
    : [{ at, length: 1.5, note: chord.bass }, { at: at + 2.5, length: 0.5, note: chord.bass }, { at: at + 3, length: 1, note: chord.fifth }]);
const harp = broken(chords, beats, 0.5, bar => isOpen(bar) || bar > 21 ? [] : bar === 21 ? [0, 1, 2, 3, 4, 5, 6, 7] : [0, 1, 2, 3, 6, 3, 2, 1], n => [0.8, 0.45, 0.55, 0.5, 0.6, 0.45, 0.5, 0.4][n]);
const pulse = eachBar(chords, beats, (chord, bar, at) => bar < 12 || isLast(bar) ? [] : [{ at, length: 0.3, note: 0 }]);

export default {
    name: 'ending', tempo: 90, beats, bars: chords.length, isLoop: false,
    parts: [[
        { instrument: 'bell', notes, level: 0.9, pan: 0.2 },
        { instrument: 'chords', notes: held(chords, beats).filter(n => n.at >= 8 && n.at < 88), level: 0.6, pan: 0.15 },
        { instrument: 'harp', notes: harp, level: 0.95, pan: -0.25, loose: true },
        { instrument: 'bass', notes: bass, level: 0.42, loose: true },
        { instrument: 'flute', notes: tune, level: 0.85, pan: -0.05, loose: true },
        { instrument: 'strings', notes: above, level: 0.62, pan: 0.35 },
        { instrument: 'horn', notes: horn, level: 0.62, pan: -0.3 },
        { instrument: 'drum', notes: pulse, level: 0.4 },
    ]],
};
