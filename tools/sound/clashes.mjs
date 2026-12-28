// Lists the half-tone clashes that last a beat and a half or longer, and notes outside D major. node clashes.mjs [track ...]
import fs from 'node:fs';
import path from 'node:path';

const NAMES = ['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B'], KEY = [1, 2, 4, 6, 7, 9, 11];
const nameOf = note => NAMES[note % 12] + (Math.floor(note / 12) - 1);
const all = fs.readdirSync(new URL('tracks/', import.meta.url)).map(f => path.basename(f, '.mjs'));
for (const name of process.argv.length > 2 ? process.argv.slice(2) : all) {
    const { default: track } = await import(`./tracks/${name}.mjs`);
    const voices = track.parts.flat().filter(v => !['shaker', 'drum'].includes(v.instrument));
    const last = track.bars * track.beats;
    for (const voice of voices) {
        for (const n of voice.notes) {
            if (!KEY.includes(n.note % 12)) console.log(`${name}: ${voice.instrument} plays ${nameOf(n.note)} in bar ${1 + Math.floor(n.at / track.beats)}, outside the key`);
            if (n.at + n.length > last + 1e-9) console.log(`${name}: ${voice.instrument} plays on after the last bar`);
        }
    }
    voices.forEach((one, i) => voices.slice(i + 1).forEach(other => {
        for (const a of one.notes) {
            for (const b of other.notes) {
                const shared = Math.min(a.at + a.length, b.at + b.length) - Math.max(a.at, b.at), apart = Math.abs(a.note - b.note);
                if (shared >= 1.5 && (apart === 1 || apart === 13)) {
                    console.log(`${name}: ${one.instrument} ${nameOf(a.note)} and ${other.instrument} ${nameOf(b.note)} for ${shared} beats in bar ${1 + Math.floor(Math.max(a.at, b.at) / track.beats)}`);
                }
            }
        }
    }));
}
