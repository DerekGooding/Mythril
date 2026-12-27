// Makes the sound effects from sine waves and filtered noise, and measures them. node effects.mjs <output folder>
import fs from 'node:fs';
import path from 'node:path';
import { decibel, loudestMoment, mp3, truePeak, wav } from './audio.mjs';

const RATE = 32000, TURN = 2 * Math.PI;
const NOTES = [293.66, 369.99, 440, 493.88, 587.33].map(f => f * 2); // The five of the story: D, F#, A, B, D.
const BRASS = [1, 0.7, 0.5, 0.32, 0.2, 0.12, 0.07];
const BELL = [1, 0.35, 0.12, 0.05], SOFT = [1, 0, 0.16, 0, 0.05]; // Harmonics.

let seed = 1;
const random = () => {
    seed = (seed * 1664525 + 1013904223) >>> 0;
    return seed / 2147483648 - 1;
};
const silence = seconds => new Float64Array(Math.round(seconds * RATE));
const swell = (t, attack, decay) => t < 0 ? 0 : t < attack ? t / attack : Math.exp(-(t - attack) / decay);
const at = (value, t) => typeof value === 'function' ? value(t) : value;

/** Adds a tone that dies away. `f`, its frequency, may change with time. */
function tone(out, { start = 0, f, attack = 0.002, decay = 0.1, level = 1, harmonics = [1] }) {
    let phase = 0;
    for (let i = Math.round(start * RATE); i < out.length; i++) {
        const t = i / RATE - start;
        phase += at(f, t) / RATE;
        const e = swell(t, attack, decay);
        if (t > attack && e < 1e-4) break;
        let v = 0;
        harmonics.forEach((h, k) => { if (h) v += h * Math.sin(TURN * phase * (k + 1)); });
        out[i] += v * e * level;
    }
}

/** Adds noise around the frequency `f`; the higher `q`, the narrower. */
function noise(out, { start = 0, f, q = 1, attack = 0.001, decay = 0.03, level = 1 }) {
    let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
    const end = Math.min(out.length, Math.round((start + 1) * RATE));
    for (let i = Math.round(start * RATE); i < end; i++) {
        const t = i / RATE - start, w = TURN * at(f, t) / RATE, alpha = Math.sin(w) / (2 * q), x = random();
        const y = (alpha * x - alpha * x2 + 2 * Math.cos(w) * y1 - (1 - alpha) * y2) / (1 + alpha);
        x2 = x1; x1 = x; y2 = y1; y1 = y;
        out[i] += y * swell(t, attack, decay) * level;
    }
}

function echo(out, seconds, feedback, level) {
    const n = Math.round(seconds * RATE), wet = new Float64Array(out.length);
    let dull = 0;
    for (let i = n; i < out.length; i++) {
        dull += 0.45 * ((out[i - n] + wet[i - n] * feedback) - dull);
        wet[i] = dull;
    }
    for (let i = 0; i < out.length; i++) out[i] += wet[i] * level;
}

/** One of the lost notes: it swells out of silence, rings for long, and its octave answers. */
function note(i) {
    const out = silence(2.8), f = NOTES[i];
    tone(out, { f: f / 2, attack: 0.35, decay: 0.7, level: 0.35, harmonics: SOFT });
    tone(out, { start: 0.3, f, attack: 0.004, decay: 0.7, level: 0.4, harmonics: BELL });
    tone(out, { start: 0.3, f: f * 1.004, attack: 0.004, decay: 0.7, level: 0.2 });
    tone(out, { start: 0.75, f: f * 2, attack: 0.004, decay: 0.35, level: 0.1, harmonics: BELL });
    echo(out, 0.22, 0.5, 0.4);
    return out;
}

/**
 * How loud each effect is, as the loudest tenth of a second in LUFS, and how it is made. What repeats all day is quieter. An effect with `takes` is
 * made that many times, a little different each time, and the game plays them in turn. A `long` one becomes an MP3, because it may start a moment later.
 */
const EFFECTS = {
    axe: { loud: -22, takes: 3, make(take) {
        const out = silence(0.28), p = [1, 0.93, 1.08][take];
        noise(out, { f: 2300 * p, q: 0.7, decay: 0.007, level: 1.1 });
        noise(out, { f: 1150 * p, q: 1.3, decay: 0.022, level: 1.5 });
        [[392, 0.6, 0.05], [611, 0.5, 0.038], [947, 0.36, 0.026], [1480, 0.2, 0.015]].forEach(([f, level, decay], i) =>
            tone(out, { f: f * p * (1 + (take - 1) * 0.013 * i), decay, level, attack: 0.0008 }));
        tone(out, { f: t => 130 + 90 * Math.exp(-t / 0.015), decay: 0.035, level: 0.32 });
        if (take !== 1) noise(out, { start: 0.07 + 0.02 * take, f: 2600, q: 1.4, decay: 0.01, level: 0.16 });
        return out;
    } },
    strike: { loud: -22, takes: 3, make(take) {
        const out = silence(0.24), p = [1, 1.1, 0.92][take];
        noise(out, { f: t => (2600 * Math.exp(-t / 0.03) + 650) * p, q: 0.8, decay: 0.03, level: 1.7 });
        noise(out, { f: 1500 * p, q: 1.6, attack: 0.0015, decay: 0.016, level: 1.2 });
        tone(out, { f: t => (330 + 420 * Math.exp(-t / 0.016)) * p, decay: 0.036, level: 0.55, harmonics: [1, 0, 0.25] });
        tone(out, { f: t => 90 + 110 * Math.exp(-t / 0.02), decay: 0.04, level: 0.35 });
        return out;
    } },
    gather: { loud: -27, takes: 3, make(take) {
        const out = silence(0.38), late = [0, 0.012, -0.01][take], p = [1, 0.9, 1.12][take];
        [[0, 1700, 0.7], [0.06, 2500, 0.7], [0.125, 1400, 1], [0.19 + late, 2100, 0.6], [0.245 + late, 2800, 0.3]].forEach(([start, f, level]) =>
            noise(out, { start, f: f * p, q: 0.9, attack: 0.01, decay: 0.026, level }));
        tone(out, { start: 0.125, f: t => (430 + 230 * Math.min(1, t / 0.03)) * p, attack: 0.004, decay: 0.045, level: 0.3, harmonics: [1, 0.2] });
        return out;
    } },
    pickaxe: { loud: -23, make() {
        const out = silence(0.36);
        noise(out, { f: 4200, q: 0.9, decay: 0.005, level: 0.9 });
        [[2093, 0.5, 0.075], [3170, 0.3, 0.055], [4710, 0.16, 0.035], [6230, 0.08, 0.02]].forEach(([f, level, decay]) =>
            tone(out, { f, level: level * 0.75, decay, attack: 0.0008 }));
        noise(out, { f: 1300, q: 1, decay: 0.028, level: 1 });
        tone(out, { f: t => 95 + 80 * Math.exp(-t / 0.02), decay: 0.045, level: 0.75 });
        noise(out, { start: 0.09, f: 3000, q: 1.2, decay: 0.012, level: 0.16 });
        noise(out, { start: 0.15, f: 2300, q: 1.2, decay: 0.014, level: 0.1 });
        return out;
    } },
    defeat: { loud: -21, make() {
        const out = silence(0.58);
        [587.33, 440, 349.23, 220].forEach((f, i) =>
            tone(out, { start: i * 0.075, f: t => f * (1 - 0.35 * t), decay: i === 3 ? 0.11 : 0.05, level: 0.5, harmonics: [1, 0, 0.3, 0, 0.14] }));
        noise(out, { start: 0.2, f: t => 2400 * Math.exp(-t / 0.12) + 300, q: 0.7, attack: 0.02, decay: 0.085, level: 0.85 });
        echo(out, 0.09, 0.3, 0.22);
        return out;
    } },
    complete: { loud: -20, make() {
        const out = silence(0.72);
        [0, 1, 2].forEach(i => tone(out, { start: i * 0.085, f: NOTES[i], decay: i === 2 ? 0.17 : 0.09, level: 0.5, harmonics: SOFT }));
        tone(out, { start: 0.17, f: NOTES[2] * 2, decay: 0.09, level: 0.09 });
        echo(out, 0.13, 0.35, 0.3);
        return out;
    } },
    unlock: { loud: -19, make() {
        const out = silence(1.15);
        NOTES.forEach((f, i) => tone(out, { start: i * 0.09, f, decay: i === 4 ? 0.26 : 0.12, level: 0.42, harmonics: BELL }));
        tone(out, { start: 0.36, f: NOTES[0], decay: 0.24, level: 0.2, harmonics: SOFT });
        tone(out, { start: 0.36, f: NOTES[2], decay: 0.24, level: 0.18, harmonics: SOFT });
        [2, 3, 4].forEach((note, i) => tone(out, { start: 0.46 + i * 0.05, f: NOTES[note] * 2, decay: 0.07, level: 0.07 }));
        echo(out, 0.14, 0.4, 0.32);
        return out;
    } },
    craft: { loud: -21, make() {
        const out = silence(0.55);
        [0, 0.14].forEach((start, i) => {
            noise(out, { start, f: 3000, q: 0.9, decay: 0.006, level: 0.6 });
            [[1174.7, 0.42, 0.09], [2794, 0.2, 0.06], [4180, 0.1, 0.04]].forEach(([f, level, decay]) =>
                tone(out, { start, f: f * (i ? 1.122 : 1), level, decay, attack: 0.0008 }));
            tone(out, { start, f: 190, decay: 0.022, level: 0.35 });
        });
        tone(out, { start: 0.26, f: NOTES[4], decay: 0.09, level: 0.22, harmonics: SOFT });
        echo(out, 0.1, 0.3, 0.2);
        return out;
    } },
    equip: { loud: -23, make() {
        const out = silence(0.32);
        noise(out, { f: 2200, q: 1, attack: 0.006, decay: 0.02, level: 0.6 });
        noise(out, { start: 0.07, f: 3600, q: 1.6, decay: 0.008, level: 0.7 });
        tone(out, { start: 0.07, f: NOTES[0], decay: 0.04, level: 0.32, harmonics: SOFT });
        tone(out, { start: 0.13, f: NOTES[2], decay: 0.065, level: 0.36, harmonics: SOFT });
        return out;
    } },
    boss: { loud: -18, long: true, make() {
        const out = silence(1.4);
        [0, 0.28].forEach((start, i) => {
            tone(out, { start, f: t => 62 + 70 * Math.exp(-t / 0.03), decay: 0.2, level: 0.8 });
            noise(out, { start, f: 700, q: 0.8, decay: 0.03, level: 0.7 });
            tone(out, { start, f: [NOTES[3], NOTES[1]][i] / 4, attack: 0.02, decay: i ? 0.4 : 0.14, level: 0.4, harmonics: BRASS });
            tone(out, { start, f: [NOTES[3], NOTES[3]][i] / 2, attack: 0.02, decay: i ? 0.4 : 0.14, level: 0.3, harmonics: BRASS });
        });
        echo(out, 0.16, 0.4, 0.3);
        return out;
    } },
    victory: { loud: -18, long: true, make() {
        const out = silence(1.9);
        [[0, 0], [0.12, 1], [0.24, 2], [0.36, 3], [0.54, 4]].forEach(([start, i]) => {
            const last = i === 4;
            tone(out, { start, f: NOTES[i] / 2, attack: 0.012, decay: last ? 0.5 : 0.1, level: 0.4, harmonics: BRASS });
            tone(out, { start, f: NOTES[i], attack: 0.004, decay: last ? 0.4 : 0.1, level: 0.2, harmonics: BELL });
        });
        [NOTES[1] / 2, NOTES[2] / 2].forEach(f => tone(out, { start: 0.54, f, attack: 0.02, decay: 0.45, level: 0.22, harmonics: BRASS }));
        echo(out, 0.15, 0.4, 0.3);
        return out;
    } },
    party: { loud: -21, long: true, make() {
        const out = silence(0.6);
        [0, 0.1, 0.2].forEach((start, i) => {
            noise(out, { start, f: 1500, q: 1, decay: 0.012, level: 0.5 });
            tone(out, { start, f: [NOTES[0], NOTES[2], NOTES[4]][i] / 2, attack: 0.006, decay: i === 2 ? 0.14 : 0.06, level: 0.4, harmonics: BRASS });
        });
        return out;
    } },
    story: { loud: -28, make() {
        const out = silence(0.4);
        noise(out, { f: t => 2200 + 2500 * t, q: 0.8, attack: 0.05, decay: 0.05, level: 0.5 });
        tone(out, { start: 0.08, f: NOTES[2], attack: 0.01, decay: 0.08, level: 0.2, harmonics: SOFT });
        return out;
    } },
    'act-opens': { loud: -22, long: true, make() {
        const out = silence(2.6);
        [[0, NOTES[0] / 4], [0, NOTES[2] / 4], [0.5, NOTES[0] / 2], [1, NOTES[1] / 2]].forEach(([start, f]) =>
            tone(out, { start, f, attack: 0.4, decay: 0.7, level: 0.3, harmonics: BRASS }));
        [0, 1, 2].forEach(i => tone(out, { start: 0.5 + i * 0.3, f: NOTES[i], decay: 0.4, level: 0.2, harmonics: BELL }));
        echo(out, 0.2, 0.45, 0.35);
        return out;
    } },
    'act-closes': { loud: -22, long: true, make() {
        const out = silence(2.6);
        [4, 3, 2, 0].forEach((note, i) => tone(out, { start: i * 0.26, f: NOTES[note], decay: i === 3 ? 0.7 : 0.35, level: 0.25, harmonics: BELL }));
        [NOTES[0] / 4, NOTES[2] / 4, NOTES[0] / 2].forEach(f => tone(out, { start: 0.78, f, attack: 0.15, decay: 0.6, level: 0.26, harmonics: BRASS }));
        echo(out, 0.2, 0.45, 0.35);
        return out;
    } },
    ...Object.fromEntries(['root', 'stone', 'tide', 'storm', 'heart'].map((name, i) => ['note-' + name, { loud: -19, long: true, make: () => note(i) }])),
    ready: { loud: -25, long: true, make() {
        const out = silence(0.5);
        [NOTES[2], NOTES[3], NOTES[2] * 2].forEach((f, i) => tone(out, { start: i * 0.06, f, decay: i === 2 ? 0.12 : 0.05, level: 0.35, harmonics: SOFT }));
        return out;
    } },
    research: { loud: -20, long: true, make() {
        const out = silence(0.7);
        [0, 2, 3, 4].forEach((i, n) => tone(out, { start: n * 0.07, f: NOTES[i], decay: n === 3 ? 0.17 : 0.07, level: 0.4, harmonics: BELL }));
        noise(out, { f: 5000, q: 1.2, attack: 0.03, decay: 0.06, level: 0.12 });
        echo(out, 0.12, 0.3, 0.25);
        return out;
    } },
    refused: { loud: -25, make() {
        const out = silence(0.18);
        [0, 0.07].forEach((start, i) => tone(out, { start, f: [NOTES[1], NOTES[0]][i] / 2, decay: 0.03, level: 0.5, harmonics: [1, 0, 0.35, 0, 0.18] }));
        return out;
    } },
    full: { loud: -25, make() {
        const out = silence(0.3);
        [0, 0.09].forEach(start => tone(out, { start, f: t => NOTES[2] / 2 * (1 - 0.5 * t), decay: 0.045, level: 0.5, harmonics: [1, 0.2, 0.3] }));
        noise(out, { f: 900, q: 1, attack: 0.01, decay: 0.03, level: 0.3 });
        return out;
    } },
    tap: { loud: -30, make() {
        const out = silence(0.06);
        tone(out, { f: t => 520 + 300 * Math.exp(-t / 0.008), attack: 0.0015, decay: 0.011, level: 1 });
        noise(out, { f: 1800, q: 1, decay: 0.003, level: 0.15 });
        return out;
    } },
};

const folder = process.argv[2];
if (!folder) throw new Error('Which folder?');
fs.mkdirSync(folder, { recursive: true });
const rows = [];
for (const [name, { loud, takes = 1, long = false, make }] of Object.entries(EFFECTS)) {
    for (let take = 0; take < takes; take++) {
        seed = 7 + take * 101;
        const samples = make(take), fade = Math.round(Math.max(0.012 * RATE, samples.length * 0.15));
        for (let i = 0; i < fade; i++) samples[samples.length - 1 - i] *= i / fade;
        samples[0] = 0;
        const gain = 10 ** ((loud - loudestMoment(samples, RATE)) / 20), out = samples.map(v => v * gain), peak = decibel(truePeak([out]));
        if (peak > -3) throw new Error(`${name} is too close to clipping: ${peak.toFixed(1)} dB`);
        const file = `${name}${takes > 1 ? `-${take + 1}` : ''}.${long ? 'mp3' : 'wav'}`, bytes = long ? await mp3([out], RATE, 64) : wav([out], RATE);
        fs.writeFileSync(path.join(folder, file), bytes);
        rows.push({ file, seconds: (out.length / RATE).toFixed(2), kB: (bytes.length / 1024).toFixed(1), LUFS: loud, peak: peak.toFixed(1) });
    }
}
console.table(rows);
