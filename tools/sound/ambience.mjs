// Makes the quiet background of each kind of place from noise and short tones, and measures it. node ambience.mjs <output folder>
import fs from 'node:fs';
import path from 'node:path';
import { biquad, decibel, loudness, mp3, share, truePeak } from './audio.mjs';

const RATE = 32000, SECONDS = 24, MARGIN = 0.2, BITRATE = 64, TURN = 2 * Math.PI;
const LENGTH = SECONDS * RATE;

let seed = 1;
const random = () => {
    seed = (seed * 1664525 + 1013904223) >>> 0;
    return seed / 2147483648 - 1;
};
const chance = (from, to) => from + (random() + 1) / 2 * (to - from);

/** Swells that fit a whole number of times into the loop, from 0 to 1. */
const swell = (turns, phase = 0) => i => 0.5 - 0.5 * Math.cos(TURN * (turns * i / LENGTH + phase));

/** Adds noise around a frequency. It runs through the filter twice around the loop, so that the end fits the start. */
function noise(out, type, frequency, q, level) {
    const source = new Float64Array(LENGTH).map(random), twice = new Float64Array(2 * LENGTH);
    twice.set(source);
    twice.set(source, LENGTH);
    const filtered = biquad(twice, type, frequency, q, RATE).subarray(LENGTH);
    for (let i = 0; i < LENGTH; i++) out[i] += filtered[i] * level(i);
}

/** Adds a short tone somewhere in the loop. */
function call(out, at, seconds, frequency, level, shape = t => Math.sin(Math.PI * t / seconds) ** 2) {
    let phase = 0;
    for (let i = 0; i < seconds * RATE; i++) {
        const t = i / RATE;
        phase += (typeof frequency === 'function' ? frequency(t) : frequency) / RATE;
        out[(Math.round(at * RATE) + i) % LENGTH] += Math.sin(TURN * phase) * shape(t) * level;
    }
}

function hum(out, turns, level, swelling) {
    for (let i = 0; i < LENGTH; i++) out[i] += Math.sin(TURN * turns * i / LENGTH) * level * swelling(i);
}

const drop = (out, at, pitch, level) => [0, 0.21, 0.42].forEach((late, n) =>
    call(out, at + late, 0.12, t => pitch * (1 + 1.2 * t), level * 0.4 ** n, t => Math.min(1, t / 0.002) * Math.exp(-t / 0.025)));

const PLACES = {
    forest(out) {
        const gust = swell(2), leaves = swell(5, 0.3);
        noise(out, 'band', 2600, 0.6, i => 0.10 + 0.22 * gust(i) * (0.5 + 0.5 * leaves(i)));
        noise(out, 'low', 300, 0.7, i => 0.25 + 0.3 * gust(i));
        for (const [at, pitch] of [[2.1, 2900], [2.5, 3200], [9.4, 2500], [9.7, 2500], [10, 2700], [17.2, 3100], [21.3, 2800], [21.6, 2600]]) {
            call(out, at, 0.16, t => pitch + 350 * Math.sin(TURN * 9 * t), 0.045);
        }
    },
    plains(out) {
        const slow = swell(1), gust = swell(3, 0.4);
        noise(out, 'band', 500, 0.5, i => 0.25 + 0.6 * slow(i) * (0.4 + 0.6 * gust(i)));
        noise(out, 'band', 1800, 0.8, i => 0.05 + 0.12 * gust(i));
    },
    mine(out) {
        noise(out, 'low', 160, 0.7, i => 0.12 + 0.06 * swell(2)(i));
        noise(out, 'band', 420, 0.8, i => 0.10 + 0.10 * swell(2)(i));
        hum(out, 73 * SECONDS, 0.012, swell(3));
        for (let at = 0.8; at < SECONDS - 1; at += chance(1.4, 3.6)) drop(out, at, chance(900, 1700), chance(0.08, 0.16));
    },
    water(out) {
        const waves = swell(4), foam = swell(4, 0.88);
        noise(out, 'low', 500, 0.6, i => 0.15 + 0.55 * waves(i) ** 2);
        noise(out, 'band', 2400, 0.5, i => 0.03 + 0.22 * foam(i) ** 3);
    },
    library(out) {
        noise(out, 'low', 220, 0.7, () => 0.2);
        noise(out, 'band', 900, 0.7, i => 0.07 + 0.05 * swell(2)(i));
        for (let at = 0.3; at < SECONDS - 1; at += chance(0.25, 1.3)) call(out, at, 0.02, chance(1200, 3200), chance(0.02, 0.08), t => Math.exp(-t / 0.003));
    },
    silence(out) {
        hum(out, 147 * SECONDS, 0.03, i => 0.6 + 0.4 * swell(2)(i));
        hum(out, 220 * SECONDS + 5, 0.03, i => 0.4 + 0.6 * swell(1, 0.5)(i));
        hum(out, 440 * SECONDS + 3, 0.02, swell(3, 0.2));
        hum(out, 587 * SECONDS + 9, 0.012, swell(2, 0.6));
        noise(out, 'band', 500, 0.8, i => 0.04 + 0.08 * swell(1)(i));
    },
};

// In LUFS, of what is above 300 Hz, because the speaker of a phone plays little else.
const LOUDNESS = { forest: -31, plains: -31, mine: -32, water: -30, library: -34, silence: -36 };
const audible = samples => biquad(samples, 'high', 300, 0.7, RATE);

const folder = process.argv[2];
if (!folder) throw new Error('Which folder?');
fs.mkdirSync(folder, { recursive: true });
const rows = [];
for (const [name, make] of Object.entries(PLACES)) {
    seed = 5;
    const out = new Float64Array(LENGTH), margin = MARGIN * RATE;
    make(out);
    const smooth = biquad(Float64Array.from({ length: 2 * LENGTH }, (_, i) => out[i % LENGTH]), 'high', 50, 0.7, RATE).slice(LENGTH);
    const gain = 10 ** ((LOUDNESS[name] - loudness([audible(smooth)], RATE)) / 20);
    const longer = Float64Array.from({ length: LENGTH + 2 * margin }, (_, i) => smooth[(i - margin + LENGTH) % LENGTH] * gain);
    const file = await mp3([longer], RATE, BITRATE);
    fs.writeFileSync(path.join(folder, `${name}.mp3`), file);
    rows.push({
        file: `${name}.mp3`, start: MARGIN, end: MARGIN + SECONDS, kB: Math.round(file.length / 1024), audible: LOUDNESS[name], LUFS: loudness([longer], RATE).toFixed(1),
        peak: decibel(truePeak([longer])).toFixed(1), below150: share([longer], RATE, 20, 150).toFixed(0), above2k: share([longer], RATE, 2000, 16000).toFixed(0),
    });
}
console.table(rows);
