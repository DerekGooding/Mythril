// Almost nothing, for the land in the north that has lost its sound. When a place there is restored, someone hums the five notes again.
import { broken, eachBar, harmony, held, melody } from '../compose.mjs';

const beats = 4;
const chords = harmony('B5 B5 E5 E5 D5 D5 E5 B5 B5 B5 G G E5 D5 B5 B5 G D5 E5 B5');

const far = melody('F#5:4 | .*4 | A5:4 | .*2 | F#5:4 | .*2 | D5:4 | .*3 | B5:4 | .*4', beats);
const hum = melody(`
    . | D4:1 F#4:1 A4:2 | B4:2 G4:2 | F#4:2 E4:2 | D4:1 F#4:1 A4:2 | D5:3 A4:1 | B4:4 | . |
    . | D4:1 F#4:1 A4:2 | B4:2 D5:2 | B4:2 G4:2 | E4:1 G4:1 B4:2 | A4:3 F#4:1 | D4:2 B3:2 | . |
    G4:1 A4:1 B4:2 | A4:2 F#4:2 | E4:2 D4:2 | B3:4`, beats);
const choir = eachBar(chords, beats, (chord, bar, at) => [{ at, length: beats, note: chord.notes[1] + 12 }]);
const low = eachBar(chords, beats, (chord, bar, at) => bar % 2 ? [] : [{ at, length: 6, note: chord.bass > 43 ? chord.bass - 12 : chord.bass }]);

export default {
    name: 'silence', tempo: 58, beats, bars: chords.length, loudness: [-28, -22],
    parts: [
        [
            { instrument: 'chords', notes: held(chords, beats, [0, 1]), level: 0.8, pan: -0.1 },
            { instrument: 'bass', notes: low, level: 0.2 },
            { instrument: 'bell', notes: far, level: 0.5, pan: 0.5 },
        ],
        [
            { instrument: 'clarinet', notes: hum, level: 0.55, pan: -0.05, loose: true },
            { instrument: 'harp', notes: broken(chords, beats, 1, [0, 2, null, 5], n => [0.7, 0.5, 0, 0.5][n]), level: 0.8, pan: -0.3, loose: true },
            { instrument: 'strings', notes: choir, level: 0.35, pan: 0.35 },
        ],
    ],
};
