// The instruments of the music. Every tone is calculated: harmonics, soft noise, and nothing sampled.
import { biquad } from './audio.mjs';

export const RATE = 32000; // As on a 16-bit console.
const TURN = 2 * Math.PI;

let seed = 1;
export const reseed = value => { seed = value; };
/** The same numbers every time, from -1 to 1. */
export const random = () => {
    seed = (seed * 1664525 + 1013904223) >>> 0;
    return seed / 2147483648 - 1;
};

const frequency = note => 440 * 2 ** ((note - 69) / 12);
const scale = (samples, by) => samples.map(v => v * by);

/**
 * A tone from its harmonics. With `decay` it dies away like a string, its high harmonics first. Without, it falls to `sustain` within about `fall`
 * seconds and ends with the note. `detune` adds a second tone beside the first.
 */
function tone(note, length, { harmonics, attack, decay = 0, bright = 0.9, fall = 1, sustain = 1, release, vibrato = 0, detune = 0, breath = 0, pick = 0 }) {
    const pitch = frequency(note), out = new Float64Array(Math.round((length + release) * RATE));
    const heard = harmonics.map((level, k) => ({ level, times: k + 1 })).filter(h => h.level && pitch * h.times < RATE * 0.42);
    let phase = 0, second = 0, air = 0;
    for (let i = 0; i < out.length; i++) {
        const t = i / RATE;
        const bend = vibrato * Math.min(1, Math.max(0, (t - 0.25) / 0.4)) * Math.sin(TURN * 5.1 * t);
        phase += pitch * (1 + bend) / RATE;
        second += pitch * (1 + detune + bend) / RATE;
        let level = t < attack ? t / attack : decay ? Math.exp(-(t - attack) / decay) : sustain + (1 - sustain) * Math.exp(-(t - attack) / fall);
        if (t > length) level *= Math.max(0, 1 - (t - length) / release) ** 2;
        let v = 0;
        for (const h of heard) {
            const left = decay ? h.level * Math.exp(-t * (h.times - 1) * bright / decay) : h.level;
            v += left * Math.sin(TURN * phase * h.times);
            if (detune) v += left * Math.sin(TURN * second * h.times);
        }
        if (breath) {
            air += 0.5 * (random() - air);
            v += air * breath;
        }
        if (pick) v += random() * pick * Math.exp(-t / 0.004);
        out[i] = v * level;
    }
    return out;
}

function bell(note) {
    const pitch = frequency(note), out = new Float64Array(Math.round(2.6 * RATE));
    for (let i = 0; i < out.length; i++) {
        const t = i / RATE, end = Math.min(1, (out.length - i) / (RATE * 0.3));
        const strike = 1.5 * Math.exp(-t / 0.16) * Math.sin(TURN * pitch * 3.5 * t);
        out[i] = Math.min(1, t / 0.002) * end * Math.exp(-t / 0.55) * Math.sin(TURN * pitch * t + strike);
    }
    return out;
}

function shaker() {
    const out = new Float64Array(Math.round(0.07 * RATE));
    for (let i = 0; i < out.length; i++) {
        const t = i / RATE;
        out[i] = random() * Math.min(1, t / 0.012) * Math.exp(-t / 0.018) * (1 - i / out.length);
    }
    return biquad(out, 'band', 6200, 0.9, RATE);
}

function drum(low = 72, drop = 58, decay = 0.13) {
    const out = new Float64Array(Math.round(0.6 * RATE));
    let phase = 0;
    for (let i = 0; i < out.length; i++) {
        const t = i / RATE;
        phase += (low + drop * Math.exp(-t / 0.03)) / RATE;
        out[i] = Math.sin(TURN * phase) * Math.min(1, t / 0.003) * Math.exp(-t / decay) * (1 - i / out.length);
    }
    return out;
}

/** What each instrument plays for a note of so many seconds. */
export const INSTRUMENTS = {
    harp: (note, length) => scale(tone(note, length, {
        harmonics: [1, 0.8, 0.7, 0.6, 0.48, 0.4, 0.32, 0.26, 0.2, 0.15, 0.11, 0.08], attack: 0.002, decay: 0.42 + 0.25 * (76 - note) / 40, bright: 0.28, release: 0.35, pick: 0.5,
    }), 0.34),
    chords: (note, length) => scale(tone(note, length, {
        harmonics: [1, 0.55, 0.42, 0.34, 0.27, 0.22, 0.17, 0.14, 0.11, 0.09, 0.07, 0.05], attack: 0.55, release: 0.9, detune: 0.0035,
    }), 0.18),
    bass: (note, length) => scale(tone(note, length * 0.92, { harmonics: [1, 0.6, 0.34, 0.2, 0.12, 0.07], attack: 0.008, fall: 0.5, sustain: 0.55, release: 0.12 }), 0.58),
    flute: (note, length) => scale(tone(note, length * 0.94, {
        harmonics: [1, 0.42, 0.3, 0.16, 0.1, 0.06, 0.04], attack: 0.045, fall: 0.6, sustain: 0.8, release: 0.14, vibrato: 0.005, breath: 0.16,
    }), 0.48),
    clarinet: (note, length) => scale(tone(note, length * 0.94, {
        harmonics: [1, 0.08, 0.5, 0.06, 0.28, 0.05, 0.14, 0.03, 0.07], attack: 0.05, fall: 0.6, sustain: 0.82, release: 0.14, vibrato: 0.004,
    }), 0.42),
    strings: (note, length) => scale(tone(note, length * 0.98, {
        harmonics: [1, 0.58, 0.45, 0.34, 0.26, 0.19, 0.14, 0.1, 0.07], attack: 0.2, release: 0.4, detune: 0.004, vibrato: 0.003,
    }), 0.165),
    horn: (note, length) => scale(tone(note, length * 0.96, {
        harmonics: [1, 0.7, 0.45, 0.24, 0.12, 0.06], attack: 0.09, fall: 0.8, sustain: 0.8, release: 0.22, vibrato: 0.002,
    }), 0.36),
    bell: note => scale(bell(note), 0.34),
    shaker: () => scale(shaker(), 0.42),
    drum: () => scale(drum(), 0.7),
};

/**
 * An echo of two that cross from side to side and get duller each time. The channels are rings: what leaves at the end comes in at the start. Running
 * around twice gives the first bars the echo of the last ones.
 */
export function addEcho(channels, level) {
    const n = channels[0].length, delays = [Math.round(0.165 * RATE), Math.round(0.215 * RATE)];
    const wet = [new Float64Array(n), new Float64Array(n)], dull = [0, 0];
    for (let round = 0; round < 2; round++) {
        for (let i = 0; i < n; i++) {
            for (let c = 0; c < 2; c++) {
                const from = (i - delays[c] + n) % n;
                dull[c] += 0.6 * (channels[c][from] + 0.4 * wet[1 - c][from] - dull[c]);
                wet[c][i] = dull[c];
            }
        }
    }
    for (let c = 0; c < 2; c++) for (let i = 0; i < n; i++) channels[c][i] += wet[c][i] * level;
}
