// The mist over everything that isn't found yet. It hides the land completely, so nothing shows that a place is there.

import { doorOf, placeOf, roadsTo } from './world-map.js';
import { noise, waveAt } from './world-noise.js';
import { colour } from './world-standins.js';

const ACROSS = 15, DOWN = 13; // How far apart the puffs are.
const AROUND_PLACE = 84, AROUND_ROAD = 46; // How far the land can be seen.
const SOLID = 95; // From here all mist has the same colour.
const LARGEST = 24; // More than the radius of any puff.
const STRIP = 64; // How many lines are painted in one step.
const DEEP = 90; // Mist this far from the known land hangs together with the mist all around.

/** The colours of a puff by how deep in the mist it is: its edge, and its body from top to bottom. */
const LOOKS = [
    [34, '#2e2b42', '#6b6b8a', '#565579', '#47466b'],
    [60, '#26233a', '#3a3857', '#353250', '#2e2b42'],
    [74, '#2e2b42', '#3a3857', '#353250', '#2e2b42'],
    [Infinity, '#2e2b42', '#2e2b42', '#2e2b42', '#2e2b42'],
].map(([depth, ...colours]) => [depth, ...colours.map(colour)]);

/** The known land, as circles. */
function seenLand(names) {
    const circles = names.map(placeOf).map(place => [...place.at, AROUND_PLACE]);
    const ways = [...roadsTo(names), ...names.map(placeOf).map(place => [place.at, doorOf(place)])];
    for (const [[x1, y1], [x2, y2]] of ways) {
        const steps = Math.max(1, Math.ceil(Math.hypot(x2 - x1, y2 - y1) / 24));
        for (let i = 0; i <= steps; i++) circles.push([x1 + (x2 - x1) * i / steps, y1 + (y2 - y1) * i / steps, AROUND_ROAD]);
    }
    return circles;
}

function puffsIn(area, circles) {
    const puffs = new Map();
    const top = Math.floor(area.top / DOWN) - 2, bottom = Math.ceil((area.top + area.height) / DOWN) + 2;
    const left = Math.floor(area.left / ACROSS) - 2, right = Math.ceil((area.left + area.width) / ACROSS) + 2;
    for (let row = top; row <= bottom; row++) {
        for (let column = left; column <= right; column++) {
            const x = column * ACROSS + (row & 1 ? 7 : 0) + Math.round((noise(column, row + 90) - 0.5) * 9);
            const y = row * DOWN + Math.round((noise(row, column + 40) - 0.5) * 7);
            let depth = Infinity;
            for (let i = 0; i < circles.length; i++) { // Math.hypot and unpacking are many times slower.
                const circle = circles[i], right = (x - circle[0]) * 0.86, down = y - circle[1] + 8;
                depth = Math.min(depth, Math.sqrt(right * right + down * down) - circle[2]);
            }
            depth += (waveAt(x, y, 40) - 0.5) * 26;
            if (depth > 0) puffs.set(`${column},${row}`, { column, row, x, y, depth, radius: Math.min(17, 9 + depth / 5) + noise(column, row) * 4 });
        }
    }
    // Mist that known land surrounds would only look like a blot.
    const kept = new Set([...puffs.values()].filter(puff => puff.depth > DEEP));
    for (const { column, row } of kept) {
        for (let r = row - 1; r <= row + 1; r++) {
            for (let c = column - 1; c <= column + 1; c++) {
                const near = puffs.get(`${c},${r}`);
                if (near) kept.add(near); // The loop comes to it as well.
            }
        }
    }
    return [...puffs.values()].filter(puff => kept.has(puff));
}

/** Paints the mist over this area of the world, where only these places are known, in steps like the ground. */
export function* paintMist(g, area, names) {
    const puffs = puffsIn(area, seenLand(names)).map(puff => ({ ...puff, look: LOOKS.find(([depth]) => puff.depth <= depth) }));
    yield;
    const strip = document.createElement('canvas');
    strip.width = area.width;
    g.setTransform(1, 0, 0, 1, 0, 0);
    for (let row = 0; row < area.height; row += STRIP) {
        strip.height = Math.min(STRIP, area.height - row); // Which also empties it.
        const top = area.top + row;
        const near = puffs.filter(({ y }) => y > top - LARGEST && y < top + strip.height + LARGEST);
        strip.getContext('2d').putImageData(paintPuffs({ left: area.left, top, width: strip.width, height: strip.height }, near), 0, 0);
        g.drawImage(strip, 0, row);
        yield;
    }
    strip.width = strip.height = 0; // Frees its memory.
}

function paintPuffs({ left, top, width, height }, puffs) {
    const data = new ImageData(width, height), out = new Uint32Array(data.data.buffer);
    const line = (color, x1, x2, y) => {
        if (y < top || y >= top + height) return;
        const row = (y - top) * width - left, end = row + Math.min(left + width, x2);
        for (let i = row + Math.max(left, x1); i < end; i++) out[i] = color;
    };
    for (const isBody of [false, true]) {
        for (const { column, row, x, y, depth, radius, look: [, edge, light, middle, dark] } of puffs) {
            if (depth > SOLID) { // It has one colour, so its space is filled at once.
                if (!isBody) for (let j = -7; j < 7; j++) line(edge, column * ACROSS - 8, column * ACROSS + 16, row * DOWN + j);
                continue;
            }
            if (isBody && edge === middle) continue; // All of it has one colour already.
            const size = isBody ? radius - 1 : radius + 1;
            for (let j = Math.max(-Math.floor(size), top - y); j <= size && y + j < top + height; j++) {
                const half = Math.floor(Math.sqrt(size * size - j * j));
                line(!isBody ? edge : j < -radius * 0.45 ? light : j < radius * 0.35 ? middle : dark, x - half, x + half, y + j);
            }
        }
    }
    return data;
}
