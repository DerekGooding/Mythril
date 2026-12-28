// Landmarks of the map that have no art yet. Once the manifest has one of these names, that is drawn instead.

const INK = '#0c0b12';

/** Draws the thing with the middle of its lower edge at x and y. */
export function drawStandIn(g, name, x, y) {
    const box = (color, left, top, w, h) => {
        g.fillStyle = color;
        g.fillRect(Math.round(left), Math.round(top), w, h);
    };
    SHAPES[name](box, x, y);
}

export const hasStandIn = name => name in SHAPES;

const SHAPES = {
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
};
