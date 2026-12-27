// Turns written music into notes: { at, length } in beats and `note` as a MIDI number.

const STEPS = { C: 0, D: 2, E: 4, F: 5, G: 7, A: 9, B: 11 };

export function pitch(name) {
    const [, letter, sharp, octave] = /^([A-G])(#?)(\d)$/.exec(name);
    return STEPS[letter] + (sharp ? 1 : 0) + 12 * (Number(octave) + 1);
}

/** Bars of the same length, separated by |. A bar is a list of note:beats, in which - is a rest. "." is an empty bar, and ".*8" are eight of them. */
export function melody(text, beats) {
    const notes = [];
    let bar = 0;
    for (const written of text.split('|').map(b => b.trim())) {
        const empty = /^\.(?:\*(\d+))?$/.exec(written);
        if (empty) {
            bar += Number(empty[1] ?? 1);
            continue;
        }
        let at = bar * beats;
        for (const [name, length] of written.split(/\s+/).map(n => n.split(':'))) {
            if (name !== '-') notes.push({ at, length: Number(length), note: pitch(name) });
            at += Number(length);
        }
        bar++;
        if (Math.abs(at - bar * beats) > 1e-9) throw new Error(`Bar ${bar} isn't ${beats} beats long: ${written}`);
    }
    return Object.assign(notes, { bars: bar });
}

const CHORDS = {
    'D': 'D2 D3 A3 D4 F#4', 'D/F#': 'F#2 F#2 D3 A3 D4', 'Bm': 'B2 B2 F#3 B3 D4', 'G': 'G2 G2 D3 B3 D4', 'Em': 'E2 E3 B3 E4 G4', 'A': 'A2 A2 E3 A3 C#4',
    'A/C#': 'C#2 C#3 A3 C#4 E4', 'F#m': 'F#2 F#2 C#3 A3 C#4', 'Asus': 'A2 A2 E3 A3 D4', 'Dsus': 'D2 D3 A3 D4 G4', 'Gmaj': 'G2 G2 D3 B3 F#4',
    'E5': 'E2 E3 B3 E4 F#4', 'B5': 'B2 B2 F#3 B3 C#4', 'D5': 'D2 D3 A3 D4 A4',
};

const FIFTHS = { 'D/F#': 'A2', 'A/C#': 'E2' }; // Of the chord and not of its bass note.

/** One chord for each bar: its bass note, a second one that fits it, and four notes from low to high. */
export const harmony = text => text.trim().split(/[\s|]+/).map(name => {
    if (!CHORDS[name]) throw new Error(`Unknown chord ${name}`);
    const [bass, ...notes] = CHORDS[name].split(' ').map(pitch);
    return { name, bass, fifth: FIFTHS[name] ? pitch(FIFTHS[name]) : bass > 43 ? bass - 5 : bass + 7, notes };
});

/** Calls `write` for every bar with its chord, its number and the beat at which it starts, and collects the notes it returns. */
export const eachBar = (chords, beats, write) => chords.flatMap((chord, bar) => write(chord, bar, bar * beats));

/** The middle notes of each chord, held for the bar. */
export const held = (chords, beats, which = [1, 2]) => eachBar(chords, beats, ({ notes }, bar, at) => which.map(i => ({ at, length: beats, note: notes[i] })));

/** Broken chords. `pattern` lists the notes of the chord to play, one every `step` beats, with 4 and up an octave higher; null is a rest. */
export const broken = (chords, beats, step, pattern, level = () => 1) => eachBar(chords, beats, ({ notes }, bar, at) => {
    const line = typeof pattern === 'function' ? pattern(bar) : pattern;
    return line.flatMap((i, n) => i === null ? [] : [{ at: at + n * step, length: step, note: notes[i % 4] + 12 * Math.floor(i / 4), level: level(n) }]);
});
