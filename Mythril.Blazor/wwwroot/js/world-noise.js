// Chance that is the same every time, for a map that always looks the same.

/** The same number between 0 and 1 for the same place every time. */
export function noise(x, y) {
    let n = Math.imul(x, 374761393) + Math.imul(y, 668265263);
    n = Math.imul(n ^ n >>> 13, 1274126177);
    return ((n ^ n >>> 16) >>> 0) / 2 ** 32;
}

const smooth = n => n * n * (3 - 2 * n);

/** Slow waves between 0 and 1, about this long, for every pixel of an area. */
export function waves(area, length) {
    const { left, top, width, height } = area;
    const from = Math.floor(left / length), columns = Math.ceil((left + width) / length) - from + 1;
    const out = new Float32Array(width * height);
    const cells = new Int32Array(width), parts = new Float32Array(width);
    for (let i = 0; i < width; i++) {
        const across = (left + i) / length, cell = Math.floor(across);
        cells[i] = cell - from;
        parts[i] = smooth(across - cell);
    }
    let row = null, above, below;
    for (let j = 0; j < height; j++) {
        const at = (top + j) / length, cell = Math.floor(at), down = smooth(at - cell);
        if (cell !== row) {
            row = cell;
            const read = y => Float32Array.from({ length: columns + 1 }, (_, i) => noise(from + i, y));
            above = read(cell);
            below = read(cell + 1);
        }
        // One line of numbers between the rows above and below, and then between its columns.
        const line = above.map((n, i) => n * (1 - down) + below[i] * down);
        for (let i = 0, k = j * width; i < width; i++, k++) {
            const c = cells[i], n = line[c];
            out[k] = n + (line[c + 1] - n) * parts[i];
        }
    }
    return out;
}

/** The same waves at one point. */
export function waveAt(x, y, length) {
    const [cx, cy] = [Math.floor(x / length), Math.floor(y / length)];
    const u = smooth(x / length - cx), v = smooth(y / length - cy);
    const across = row => noise(cx, row) * (1 - u) + noise(cx + 1, row) * u;
    return across(cy) * (1 - v) + across(cy + 1) * v;
}

const known = new Map();

/** A colour as canvases keep it in their memory. */
export function colour(hex) {
    if (!known.has(hex)) known.set(hex, (0xff000000 | parseInt(hex.slice(5, 7), 16) << 16 | parseInt(hex.slice(3, 5), 16) << 8 | parseInt(hex.slice(1, 3), 16)) >>> 0);
    return known.get(hex);
}
