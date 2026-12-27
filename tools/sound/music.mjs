// Plays the tracks into MP3 files, and measures them.
// node music.mjs <output folder> [track ...], or --measure as the folder to write nothing.
import fs from 'node:fs';
import path from 'node:path';
import { biquad, decibel, loudness, mp3, share, stretches, truePeak } from './audio.mjs';
import { addEcho, INSTRUMENTS, random, RATE, reseed } from './instruments.mjs';

const BITRATE = 96;
const LOUDNESS = -20; // LUFS of the fullest version.
const STEP = 0.6; // How much quieter each version before it is, at most 3.
const MARGIN = 0.2; // Seconds of the loop that are repeated before its start and after its end, because an encoder blurs the ends of a file.
const ECHO = 0.38;

/** Everything is written into a ring as long as the loop, so that the last bar rings on into the first. */
function playPart(voices, track) {
    const beat = 60 / track.tempo, length = Math.round(track.bars * track.beats * beat * RATE);
    const ring = [new Float64Array(length), new Float64Array(length)];
    for (const { instrument, notes, level, pan = 0, loose = false } of voices) {
        const left = Math.cos((pan + 1) * Math.PI / 4), right = Math.sin((pan + 1) * Math.PI / 4);
        for (const n of notes) {
            const samples = INSTRUMENTS[instrument](n.note, n.length * beat), gain = level * (n.level ?? 1) * (loose ? 1 + 0.07 * random() : 1);
            const start = Math.round(n.at * beat * RATE);
            for (let i = 0; i < samples.length; i++) {
                const at = (start + i) % length;
                ring[0][at] += samples[i] * gain * left;
                ring[1][at] += samples[i] * gain * right;
            }
        }
    }
    addEcho(ring, ECHO);
    return ring.map(c => {
        const lead = 8000, longer = new Float64Array(length + lead);
        longer.set(c.subarray(length - lead));
        longer.set(c, lead);
        return biquad(longer, 'high', 35, 0.7, RATE).slice(lead);
    });
}

const mix = parts => [0, 1].map(c => parts.reduce((sum, part) => sum.map((v, i) => v + part[c][i]), new Float64Array(parts[0][c].length)));
const times = (channels, gain) => channels.map(c => c.map(v => v * gain));

function withMargins(channels) {
    const margin = Math.round(MARGIN * RATE);
    return channels.map(c => {
        const longer = new Float64Array(c.length + 2 * margin);
        longer.set(c.subarray(c.length - margin));
        longer.set(c, margin);
        longer.set(c.subarray(0, margin), margin + c.length);
        return longer;
    });
}

async function render(track, folder) {
    reseed(11);
    const parts = track.parts.map(voices => playPart(voices, track)), rows = [];
    for (let i = 0; i < parts.length; i++) {
        const raw = mix(parts.slice(0, i + 1)), target = track.loudness?.[i] ?? LOUDNESS - Math.min(3, STEP * (parts.length - 1 - i));
        const channels = times(raw, 10 ** ((target - loudness(raw, RATE)) / 20));
        const moments = stretches(channels, RATE, 3, 1), length = channels[0].length;
        const row = {
            file: `${track.name}-${i}.mp3`, start: MARGIN, end: MARGIN + length / RATE, kB: 0,
            LUFS: loudness(channels, RATE).toFixed(1), peak: decibel(truePeak(channels)).toFixed(1),
            quietest: Math.min(...moments).toFixed(1), loudest: Math.max(...moments).toFixed(1),
            below150: share(channels, RATE, 20, 150).toFixed(1), above2k: share(channels, RATE, 2000, 16000).toFixed(1),
        };
        if (folder) {
            const file = await mp3(withMargins(channels), RATE, BITRATE);
            fs.writeFileSync(path.join(folder, row.file), file);
            row.kB = Math.round(file.length / 1024);
        }
        rows.push(row);
    }
    return rows;
}

const [target, ...names] = process.argv.slice(2);
const folder = target === '--measure' ? null : target;
if (!target) throw new Error('Which folder?');
if (folder) fs.mkdirSync(folder, { recursive: true });
const all = fs.readdirSync(new URL('tracks/', import.meta.url)).map(f => path.basename(f, '.mjs'));
for (const name of names.length ? names : all) {
    const { default: track } = await import(`./tracks/${name}.mjs`);
    console.table(await render(track, folder));
}
