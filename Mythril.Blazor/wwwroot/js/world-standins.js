// Landmarks of the map that have no art yet. Once the props of the manifest have one of these names, that is drawn instead.

import { noise } from './world-noise.js';

const INK = '#0c0b12';

/** Draws the thing with the middle of its lower edge at x and y, and returns false when there is no shape for it. */
export function drawStandIn(g, name, x, y, width, height) {
    const box = (color, left, top, w, h) => {
        g.fillStyle = color;
        g.fillRect(Math.round(left), Math.round(top), w, h);
    };
    const shape = SHAPES[name];
    shape?.(box, x, y, width, height, g);
    return !!shape;
}

export const hasStandIn = name => name in SHAPES;

const SHAPES = {
    peak: (box, x, y, width = 80, height = 58, g) => mountain(g, x, y, width, height, false),
    snowpeak: (box, x, y, width = 80, height = 58, g) => mountain(g, x, y, width, height, true),
    mine(box, x, y) {
        box(INK, x - 17, y - 34, 34, 35);
        box('#754634', x - 16, y - 33, 32, 33);
        box('#d19a6e', x - 16, y - 33, 32, 2);
        box(INK, x - 11, y - 27, 22, 28);
        box('#1c1a29', x - 10, y - 26, 20, 26);
        box('#4a2b22', x - 11, y - 28, 22, 2);
        box('#d49b38', x - 2, y - 31, 4, 3);
    },
    cave(box, x, y) {
        for (let row = 0; row < 34; row++) {
            const half = Math.round(22 * Math.sqrt(1 - ((33 - row) / 34) ** 2)) + 2;
            box(INK, x - half - 1, y - 33 + row, half * 2 + 2, 1);
            box(row < 30 ? '#1a273b' : '#3d6691', x - half + 2, y - 33 + row, half * 2 - 4, 1);
        }
        box('#6695bd', x - 14, y - 3, 10, 1);
        box('#6695bd', x + 3, y - 2, 8, 1);
    },
    spire(box, x, y) {
        box(INK, x - 10, y - 52, 20, 53);
        box('#47466b', x - 9, y - 51, 18, 51);
        box('#6b6b8a', x - 9, y - 51, 7, 51);
        for (let i = 0; i < 6; i++) box('#2e2b42', x - 9, y - 9 - i * 8, 18, 1);
        for (let i = 0; i < 14; i++) {
            box(INK, x - 13 + i, y - 53 - i, 26 - i * 2, 1);
            box(i < 13 ? '#a8c983' : INK, x - 12 + i, y - 53 - i, Math.max(1, 10 - i), 1);
            box('#5e7f4b', x - 2, y - 53 - i, Math.max(1, 13 - i), 1);
        }
        box('#ffd166', x - 2, y - 44, 4, 7);
        box('#ffd166', x - 2, y - 24, 4, 6);
        box('#f2f0e6', x - 1, y - 72, 2, 6);
    },
    belfry(box, x, y) {
        for (let row = 0; row < 46; row++) {
            const left = x - 7 - Math.round(row / 9), top = y - 46 + row; // It leans.
            box(INK, left - 1, top, 26, 1);
            box('#6b6b8a', left, top, 9, 1);
            box('#47466b', left + 9, top, 15, 1);
            if (row % 9 === 8) box('#2e2b42', left, top, 24, 1);
        }
        box(INK, x - 1, y - 40, 14, 17);
        box('#467349', x + 2, y - 37, 8, 10);
        box('#729e63', x + 3, y - 36, 3, 8);
        box('#2c4a33', x + 1, y - 27, 10, 2);
        for (let i = 0; i < 12; i++) {
            box(INK, x - 10 + i, y - 47 - i, 32 - i * 2, 1);
            if (i === 11) continue;
            box('#729e63', x - 9 + i, y - 47 - i, 12 - i, 1);
            box('#467349', x + 3, y - 47 - i, 18 - i, 1);
        }
        for (let i = 0; i < 3; i++) box('#6695bd', x - 20 + i * 4, y - 1 + i, 40 - i * 6, 1);
    },
    mendmill(box, x, y) {
        for (let row = 0; row < 34; row++) {
            const half = 8 + Math.round(row / 6);
            box(INK, x - half - 1, y - 34 + row, half * 2 + 2, 1);
            box('#f2f0e6', x - half, y - 34 + row, half, 1);
            box('#cfcfe0', x, y - 34 + row, half, 1);
        }
        box('#4a2b22', x - 4, y - 11, 8, 11);
        for (let i = 0; i < 8; i++) box(i ? '#9c3f35' : INK, x - 2 - i, y - 42 + i, 4 + i * 2, 1);
        for (let i = 4; i < 24; i++) {
            for (const [dx, dy] of [[1, 1], [-1, 1], [1, -1], [-1, -1]]) box(i % 5 ? '#e8c79b' : '#754634', x + dx * i - 2, y - 34 + dy * i - 1, 4, 3);
        }
        box(INK, x - 2, y - 36, 4, 4);
    },
    pool() {}, // It is water, which is part of the ground.
    palm(box, x, y) {
        for (let i = 0; i < 26; i++) {
            const bend = Math.round(4 * Math.sin(i / 12));
            box(INK, x - 2 + bend, y - i, 5, 1);
            box(i % 4 ? '#a66a4b' : '#754634', x - 1 + bend, y - i, 3, 1);
        }
        const leaves = [[-1, 1], [1, 1], [-1, 0.4], [1, 0.4], [-1, 1.8], [1, 1.8]];
        const heightAt = (i, fall) => y - 27 - Math.round(4 * Math.sin(i / 5)) + Math.round(i * i * fall / 24);
        for (const [side, fall] of leaves) for (let i = 0; i < 14; i++) box(INK, x + 3 + side * i, heightAt(i, fall) - 1, 3, 4);
        for (const [side, fall] of leaves) for (let i = 0; i < 13; i++) box(i % 3 ? '#467349' : '#729e63', x + 4 + side * i, heightAt(i, fall), 1, 2);
    },
};

const ROCK = ['#8a8aa8', '#6b6b8a', '#47466b'], SNOW = ['#f2f0e6', '#cfcfe0', '#8a8aa8'];
const pixel = document.createElement('canvas');

function mountain(g, x, y, width, height, hasSnow) {
    const canvas = pixel; // Pixel by pixel in the memory of a canvas, because so many rectangles would be slow.
    canvas.width = width + 1;
    canvas.height = height + 1;
    const pen = canvas.getContext('2d');
    const data = pen.createImageData(width + 1, height + 1), out = new Uint32Array(data.data.buffer);
    const seed = x * 7 + y * 3, top = Math.round(width * (0.42 + noise(seed, 1) * 0.16));
    for (let row = 0; row <= height; row++) {
        const down = row / height;
        const left = Math.round(top * down * (0.92 + 0.08 * Math.sin(row / 3 + seed)));
        const right = Math.round((width - top) * down * (0.92 + 0.08 * Math.sin(row / 4 + seed * 2)));
        const fold = Math.round((noise(seed, row >> 2) - 0.5) * 5 + row * 0.12);
        const isCap = hasSnow && row < height * 0.45 + 4 * Math.sin(row);
        const [light, middle, dark] = isCap ? SNOW : ROCK;
        for (let i = -left; i <= right; i++) {
            const color = i === -left || i === right || row === height || row < 2 ? INK
                : i < fold - left * 0.45 ? light : i < fold || noise(x + i, y + row) > 0.93 ? middle : i > fold + right * 0.6 && !isCap ? '#2e2b42' : dark;
            out[row * (width + 1) + top + i] = colour(color);
        }
    }
    pen.putImageData(data, 0, 0);
    g.drawImage(canvas, Math.round(x - width / 2), Math.round(y - height));
}

const known = new Map();

/** A colour as canvases keep it in their memory. */
export function colour(hex) {
    if (!known.has(hex)) known.set(hex, (0xff000000 | parseInt(hex.slice(5, 7), 16) << 16 | parseInt(hex.slice(3, 5), 16) << 8 | parseInt(hex.slice(1, 3), 16)) >>> 0);
    return known.get(hex);
}
