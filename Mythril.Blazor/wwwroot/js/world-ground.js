// Paints the ground of the world, one pixel for each art pixel: its kinds of land, water, roads, landmarks and trees.
// What moves, and everything in front of the heroes, is up to world.js.

import * as art from './world-art.js';
import { doorOf, pathsTo, placeOf } from './world-map.js';
import { colour, noise, waveAt, waves } from './world-noise.js';
import { drawStandIn, hasStandIn } from './world-standins.js';

// How far the edge of a road wanders from its straight line, in art pixels, over 16 of them.
const WOBBLE = [0, 0, 1, 1, 0, -1, -1, 0, 0, 1, 1, 0, -1, 0, 0, 0];
const EARTH = 0, PATH = 1, WATER = 2, BRIDGE = 3;

const RIVER = { x: 236, top: 272, bottom: 660 };
const NORTH = 152; // Where the land of the Void starts, whose roads and water have other colours.
const NORTHERN_ROADS = 160;

// Each kind of land: the colours that replace the three of the grass, and which colour lies under what stands there.
const GRASS = ['#467349', '#729e63', '#2c4a33'];
const LANDS = [
    { name: 'grass', shade: '#2c4a33' },
    { name: 'dark', colours: ['#2c4a33', '#467349', '#1f3527'], shade: '#2c4a33' },
    { name: 'sand', colours: ['#d19a6e', '#e8c79b', '#a66a4b'], shade: '#a66a4b' },
    { name: 'rock', colours: ['#6b6b8a', '#8a8aa8', '#47466b'], shade: '#47466b' },
    { name: 'snow', colours: ['#cfcfe0', '#f2f0e6', '#9b9bb5'], shade: '#47466b' },
    { name: 'grey', colours: ['#6f6f78', '#8f8f98', '#4c4c55'], shade: '#1c1a29' },
    { name: 'ash', colours: ['#2e2b42', '#47466b', '#1c1a29'], shade: '#1c1a29' },
];
const [MEADOW, DARK, SAND, ROCK, SNOW, GREY, ASH] = LANDS.keys();

const EARTHY = ['#a66a4b', '#d19a6e', '#754634'];
const ON_SAND = ['#a66a4b', '#754634', '#754634'];
const IN_THE_NORTH = ['#5a586e', '#8a8aa8', '#2e2b42'];

const STRIP = 32; // How many lines of the ground are painted in one step.

const wrap = n => n & 15;

function landAt(x, y, bend) {
    x += bend;
    if (y + bend * 0.8 < NORTH) return x > 235 ? ASH : GREY;
    y += bend;
    if (x < 118 && y > 300 && y < 440) return DARK;
    if (x > 432 && y > (x > 570 ? 462 : 486)) return SAND; // Further north around the Hidden Oasis.
    if (x > 440) return y < 300 ? SNOW : ROCK;
    return y < 268 && x > 220 ? ROCK : MEADOW;
}

const riverAt = y => RIVER.x + Math.round(9 * Math.sin(y / 31) + 4 * Math.sin(y / 11));

function isWet(x, y, bend, river, pools) {
    if (y > RIVER.top && y < RIVER.bottom && Math.abs(x - river) <= 8 + (y - RIVER.top) / 90) return true;
    if (y + bend > 700 || y + bend > 646 && x + bend < 548 || y + bend < 38 && x + bend > 400) return true;
    for (const [left, top] of pools) if ((x - left) ** 2 / 900 + (y - top) ** 2 / 90 < 1) return true;
    return false;
}

// How far the borders between the lands and those of the water wander, from two waves.
const [WIDE, FINE, SHORE, RIPPLE] = [37, 9, 29, 7];
const landBend = (wide, fine) => (wide - 0.5) * 44 + (fine - 0.5) * 10;
const waterBend = (shore, ripple) => (shore - 0.5) * 26 + (ripple - 0.5) * 6;

const poolsOf = names => names.map(placeOf).flatMap(({ at, props }) => props.filter(p => p.name === 'pool').map(p => [at[0] + p.x, at[1] + p.y]));

const landOf = (x, y) => landAt(x, y, landBend(waveAt(x, y, WIDE), waveAt(x, y, FINE)));

const isWater = (x, y, pools) => isWet(x, y, waterBend(waveAt(x, y, SHORE), waveAt(x, y, RIPPLE)), riverAt(y), pools);

/** The roads, and boards where a hero would stand or walk in the water. */
function waysTo(names, pools) {
    const piers = names.map(placeOf).flatMap(place => {
        const wet = place.spots.filter(([x, y]) => isWater(x, y, pools));
        if (!wet.length) return [];
        const [end, road] = doorOf(place), xs = [end, ...wet.map(([x]) => x)];
        const left = Math.min(...xs) - 14;
        return [[left, road - 11, Math.max(...xs) + 14 - left, 24], ...wet.map(([x, y]) => [x - 14, y - 7, 28, road - y])];
    });
    return [...pathsTo(names), ...piers];
}

/** The kind of land, and of ground, of every pixel. */
function survey(area, ways, pools) {
    const { left, top, width, height } = area;
    const [wide, fine, shore, ripple] = [WIDE, FINE, SHORE, RIPPLE].map(length => waves(area, length));
    const lands = new Uint8Array(width * height), kinds = new Uint8Array(width * height);
    for (let j = 0, i = 0; j < height; j++) {
        const river = riverAt(top + j);
        for (let x = left; x < left + width; x++, i++) {
            lands[i] = landAt(x, top + j, landBend(wide[i], fine[i]));
            if (isWet(x, top + j, waterBend(shore[i], ripple[i]), river, pools)) kinds[i] = WATER;
        }
    }
    const before = kinds.slice();
    for (const [x, y, w, h] of ways) {
        for (let j = Math.max(0, y - top - 1); j <= Math.min(height - 1, y - top + h); j++) {
            for (let i = Math.max(0, x - left - 1); i <= Math.min(width - 1, x - left + w); i++) {
                const px = left + i, py = top + j, across = px + WOBBLE[wrap(py)], down = py + WOBBLE[wrap(px)];
                if (across < x || across >= x + w || down < y || down >= y + h) continue;
                // A bridge is a little longer than the river is wide at any point.
                const isBridge = before[j * width + i] === WATER || py > RIVER.top && py < RIVER.bottom && Math.abs(px - RIVER.x) < 24;
                kinds[j * width + i] = isBridge ? BRIDGE : PATH;
            }
        }
    }
    return { lands, kinds };
}

/** The ground tiles in other colours, or in plain ones without art. */
function mixer() {
    const tiles = art.readTiles();
    const tile = (name, from, to) => {
        const out = new Uint32Array(256), change = new Map(from?.map((c, i) => [colour(c), colour(to[i])]));
        for (let i = 0; i < 256; i++) {
            const c = tiles ? tiles.pixels[(i >> 4) * tiles.stride + tiles.names.indexOf(name) * tiles.size + (i & 15)] : colour(PLAIN[name] ?? GRASS[0]);
            out[i] = change.get(c) ?? c;
        }
        return out;
    };
    return tile;
}

const PLAIN = { path: '#a66a4b', water: '#3d6691', bridge: '#754634' };

function paintGround(area, { lands, kinds }) {
    const { left, top, width, height } = area;
    const tile = mixer();
    const grass = LANDS.map(({ colours }) => ['grass_a', 'grass_b', 'tuft', 'flowers'].map(name => tile(name, colours && GRASS, colours)));
    const edge = LANDS.map(({ colours }) => colour((colours ?? GRASS)[2]));
    const path = tile('path'), pathOnSand = tile('path', EARTHY, ON_SAND), pathNorth = tile('path', EARTHY, IN_THE_NORTH);
    const bridge = tile('bridge'), water = tile('water'), waterNorth = tile('water', ['#3d6691', '#6695bd'], ['#1c1a29', '#47466b']);
    const [pathEdge, pathEdgeNorth, bank, bankNorth, rail] = ['#754634', '#2e2b42', '#1a273b', '#0c0b12', '#291815'].map(colour);

    const data = new ImageData(width, height), out = new Uint32Array(data.data.buffer);
    for (let j = 0, i = 0; j < height; j++) {
        const y = top + j, isNorth = y < NORTHERN_ROADS;
        for (let k = 0; k < width; k++, i++) {
            const kind = kinds[i], land = lands[i], x = left + k, at = wrap(y) << 4 | wrap(x);
            const west = k ? kinds[i - 1] : kind, east = k < width - 1 ? kinds[i + 1] : kind;
            const north = j ? kinds[i - width] : kind, south = j < height - 1 ? kinds[i + width] : kind;
            const isEdge = west !== kind || east !== kind || north !== kind || south !== kind;
            const isBy = other => west === other || east === other || north === other || south === other;
            if (kind === BRIDGE) {
                const isRail = north === WATER || north === EARTH || south === WATER || south === EARTH;
                out[i] = isRail ? rail : bridge[(4 + (y & 7)) << 4 | wrap(x)];
            } else if (kind === PATH) {
                out[i] = isEdge && isBy(EARTH) ? (isNorth ? pathEdgeNorth : pathEdge) : (isNorth ? pathNorth : land === SAND ? pathOnSand : path)[at];
            } else if (kind === WATER) {
                out[i] = isEdge ? (isNorth ? bankNorth : bank) : (isNorth ? waterNorth : water)[at];
            } else if (isEdge) {
                out[i] = edge[land];
            } else {
                const chance = noise(x >> 4, y >> 4);
                const look = land === MEADOW && chance > 0.96 ? 3 : land === MEADOW && chance > 0.9 ? 2 : chance > 0.5 ? 1 : 0;
                out[i] = grass[land][look][at];
            }
        }
    }
    return data;
}

/** What grows or lies on each kind of land, by chance. */
function growthOn(land, chance, x, y) {
    switch (land) {
        case MEADOW:
            if (chance > 0.8) return null;
            if (x < 215 && y > 300) return chance > 0.4 ? 'tree_a' : 'grove';
            return chance > 0.62 ? 'rock' : chance > 0.5 ? null : chance > 0.24 ? 'tree_b' : 'tree_a';
        case DARK: return chance > 0.2 ? 'tree_a' : 'grove';
        case SAND: return chance > 0.9 ? 'riverbed' : chance > 0.78 ? 'rock' : chance > 0.7 ? 'palm' : null;
        case GREY: return chance > 0.55 ? 'tree_a_locked' : null;
        case ASH: return chance > 0.85 ? 'voidcrystals' : chance > 0.75 ? 'rock' : null;
        default: return null;
    }
}

/** Trees, rocks and mountains for the empty parts, always in the same places. */
function scatter(area, names, pools) {
    const cell = 32, { left, top, width, height } = area;
    const paths = pathsTo(names);
    const homes = names.map(placeOf);
    const isFree = (x, y, w, h) => {
        const isIn = (l, t, r, b) => x + w / 2 > l && x - w / 2 < r && y > t && y - h < b;
        if (homes.some(p => isIn(p.at[0] - 84, p.label[1] - 14, p.at[0] + 84, doorOf(p)[1]))) return false;
        if (paths.some(([px, py, pw, ph]) => isIn(px - 2, py - 6, px + pw + 2, py + ph + 2))) return false;
        for (let i = -w / 2; i <= w / 2; i += 6) if (isWater(Math.round(x + i), y, pools) || isWater(Math.round(x + i), y - 8, pools)) return false;
        return true;
    };
    const props = [];
    for (let row = Math.floor(top / cell) - 1; row <= (top + height) / cell + 2; row++) {
        for (let column = Math.floor(left / cell) - 1; column <= (left + width) / cell + 1; column++) {
            const chance = noise(column + 71, row + 13);
            const x = Math.round((column + noise(row, column) * 0.8) * cell), y = Math.round((row + noise(column, row + 5) * 0.8) * cell);
            const land = landOf(x, y);
            if (land === ROCK || land === SNOW) {
                const w = 44 + Math.round(noise(column, row) * 44), h = Math.round(w * 0.74);
                if (chance < 0.62 && isFree(x, y, w, h)) props.push({ name: land === SNOW ? 'snowpeak' : 'peak', x, y, width: w, height: h });
                else if (chance < 0.3 && isFree(x, y, 22, 12)) props.push({ name: 'rock', x, y });
                continue;
            }
            const name = growthOn(land, chance, x, y);
            if (name && isFree(x, y, ...(art.hasProp(name) ? art.sizeOf(name) : [30, 34]))) props.push({ name, x, y });
        }
    }
    return props;
}

/** What stands in these places, with the middle of its lower edge at x and y. Some things look different until the story of their place is done. */
export const propsOf = (names, restored) => names.flatMap(name => {
    const { at, props } = placeOf(name);
    return props.map(prop => ({ ...prop, name: !restored.includes(name) && prop.before || prop.name, x: at[0] + prop.x, y: at[1] + prop.y }));
});

/** Mountains come in two widths, and every other one is turned around. */
/** Draws a prop. Every other mountain is the other way round, so that they don't look the same. */
function drawLandmark(g, { name, x, y }) {
    g.save();
    if (name.includes('peak') && x + y & 1) g.transform(-1, 0, 0, 1, 2 * x, 0);
    art.drawProp(g, name, x, y);
    g.restore();
}

/**
 * Paints the part of the world in this area, with the roads to these places and everything that stands still. It does so
 * in steps, because all at once would stop the game for a moment.
 */
export function* paintWorld(canvas, area, names, landmarks) {
    canvas.width = area.width;
    canvas.height = area.height;
    const g = canvas.getContext('2d', { alpha: false }); // Copying it to the screen takes less time without.
    const pools = poolsOf(names), ways = waysTo(names, pools);
    for (let row = 0; row < area.height; row += STRIP) {
        // One more line above and below, because the edges of roads and water depend on what is next to them.
        const strip = { left: area.left, top: area.top + row - 1, width: area.width, height: Math.min(STRIP, area.height - row) + 2 };
        g.putImageData(paintGround(strip, survey(strip, ways, pools)), 0, row - 1, 0, 1, strip.width, strip.height - 2);
        yield;
    }
    g.setTransform(1, 0, 0, 1, -area.left, -area.top);
    const props = [...landmarks, ...scatter(area, names, pools)].filter(p => art.hasProp(p.name) || hasStandIn(p.name) && !art.clip(p.name, 'idle'));
    yield;
    for (const prop of props.sort((a, b) => a.y - b.y)) {
        const { name, x, y } = prop;
        if (!art.hasProp(name)) {
            drawStandIn(g, name, x, y);
            continue;
        }
        g.fillStyle = LANDS[landOf(x, y)].shade;
        for (let dy = -2; dy <= 2; dy++) { // By hand, because a canvas would smooth the edge of an ellipse.
            const half = Math.round(art.sizeOf(name)[0] * 0.45 * Math.sqrt(1 - dy * dy / 7));
            g.fillRect(x - half, y - 1 + dy, half * 2, 1);
        }
        drawLandmark(g, prop);
    }
}
