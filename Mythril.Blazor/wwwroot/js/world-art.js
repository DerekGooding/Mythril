// Loads the pixel art of the map and the location scenes, and draws it. wwwroot/assets/world/manifest.json lists every
// sheet, clip, prop and background. Anything that isn't in there, or that fails to load, is reported as missing, and
// world.js draws its placeholder shape instead.

const FOLDER = new URL('../assets/world/', import.meta.url);
// How far the edge of a road or a river wanders from its straight line, in art pixels, over 16 of them.
const WOBBLE = [0, 0, 1, 1, 0, -1, -1, 0, 0, 1, 1, 0, -1, 0, 0, 0];
const GRASS = 0, PATH = 1, WATER = 2, BRIDGE = 3;

let manifest = null;
const images = new Map();
let loading = null;
let tilePixels = null;
const groundCanvas = document.createElement('canvas');

/** Loads everything once. The promise never fails. */
export function load() {
    return loading ??= loadAll().catch(error => console.warn('The world is drawn without its art.', error));
}

async function loadAll() {
    const response = await fetch(new URL('manifest.json', FOLDER));
    if (!response.ok) throw new Error(`manifest.json: ${response.status}`);
    const found = await response.json();
    const names = [found.props, found.tiles.image, ...Object.values(found.sheets).map(s => s.image), ...Object.values(found.scenes).map(s => s.image)];
    await Promise.all(names.map(async name => {
        const image = new Image();
        image.src = new URL(name, FOLDER);
        try {
            await image.decode();
            images.set(name, image);
        } catch {
            console.warn(`The world art ${name} is missing.`);
        }
    }));
    manifest = found;
}

// --- Sprites ---

/** The clip of a hero in the outfit of their latest cadence that has one, or null when there is no art for it. */
export function heroClip(hero, view, action) {
    const outfit = manifest?.outfits.findLast(o => hero.cadences.includes(o))?.toLowerCase();
    const sheet = manifest?.heroes[hero.name]?.[view];
    return clip(sheet, `${outfit}/${action}`) ?? clip(sheet, `base/${action}`) ?? clip(sheet, `${outfit}/idle`) ?? clip(sheet, 'base/idle');
}

/** The name of the sheet with a hero, for the view 'map' or 'scene'. */
export const sheetOf = (hero, view) => manifest?.heroes[hero]?.[view];

export function clip(sheet, name) {
    const from = manifest?.sheets[sheet];
    const found = from?.clips[name];
    const image = images.get(from?.image);
    return found && image ? { sheet: from, image, name, height: from.heights[name.split('/')[0]] ?? from.anchor[1], ...found } : null;
}

/** The picture that a clip shows in one of its steps. */
export const frameOf = (clip, step) => clip.order?.[step] ?? step;

export const stepsOf = clip => clip.order?.length ?? clip.frames;

/** The step of a clip after so many seconds. It repeats, unless 'once' makes it stay on its last step. */
export function stepAt(clip, seconds, once = false) {
    const step = Math.max(0, Math.floor(seconds * clip.fps));
    return once ? Math.min(step, stepsOf(clip) - 1) : step % stepsOf(clip);
}

/** Draws one step of a clip with its anchor, the point on the ground, at x and y. */
export function drawStep(g, clip, step, x, y) {
    const { frame: [width, height], anchor, columns } = clip.sheet;
    const index = clip.start + frameOf(clip, step);
    g.drawImage(clip.image, index % columns * width, Math.floor(index / columns) * height, width, height, x - anchor[0], y - anchor[1], width, height);
}

/** What a hero does and what stands next to them during a quest. */
export const taskOf = name => manifest?.tasks[name] ?? null;

export const hasProp = name => !!manifest?.sprites[name] && images.has(manifest.props);

/** Draws a prop with the middle of its lower edge at x and y. */
export function drawProp(g, name, x, y) {
    const [left, top, width, height] = manifest.sprites[name];
    g.drawImage(images.get(manifest.props), left, top, width, height, Math.round(x - width / 2), Math.round(y - height), width, height);
}

// --- Backgrounds ---

/** How much colour a place lacks until its story is done, if it isn't the usual amount. */
export const mutedOf = name => manifest?.scenes[name]?.muted;

/** Paints a location scene whose heroes stand on the ground at x and y. Returns false when there is no art for it. */
export function paintScene(g, name, view, x, y) {
    const scene = manifest?.scenes[name];
    const image = images.get(scene?.image);
    if (!image) return false;
    const left = view.x + (x - scene.anchor[0]) * view.scale;
    const top = view.y + (y - scene.anchor[1]) * view.scale;
    g.setTransform(1, 0, 0, 1, 0, 0);
    g.imageSmoothingEnabled = false;
    // The picture is larger than any usual screen needs. What is still left over continues its sky and its ground.
    g.fillStyle = scene.top;
    g.fillRect(0, 0, g.canvas.width, g.canvas.height);
    g.fillStyle = scene.bottom;
    g.fillRect(0, top + image.height * view.scale - 1, g.canvas.width, g.canvas.height);
    g.drawImage(image, left, top, image.width * view.scale, image.height * view.scale);
    return true;
}

/**
 * Paints the ground of the map, with its roads and river, and everything that stands on it.
 * @param roads Rectangles of [x, y, width, height].
 * @param landmarks Props as [name, x, y], where x and y are the middle of the lower edge.
 * @param keepClear Rectangles that no tree may cover.
 * @returns false when there is no art for it.
 */
export function paintMap(g, view, { roads, river, landmarks, keepClear }) {
    const tiles = readTiles();
    if (!tiles || !images.has(manifest.props)) return false;
    const { scale } = view;
    const left = -Math.ceil(view.x / scale), top = -Math.ceil(view.y / scale);
    const width = Math.ceil(g.canvas.width / scale) + 1, height = Math.ceil(g.canvas.height / scale) + 1;

    const ground = groundCanvas; // Setting its size also empties it.
    ground.width = width;
    ground.height = height;
    const pen = ground.getContext('2d');
    pen.putImageData(groundPixels(tiles, roads, river, left, top, width, height), 0, 0);

    pen.setTransform(1, 0, 0, 1, -left, -top);
    const free = [...roads.map(([x, y, w, h]) => [x - 2, y - 2, w + 4, h + 4]), ...keepClear];
    const props = [...landmarks, ...scatter(free, river, left, top, width, height)]
        .filter(([name]) => hasProp(name))
        .sort((a, b) => a[2] - b[2]);
    for (const [name, x, y] of props) {
        const shadow = manifest.sprites[name][2] * 0.9;
        pen.fillStyle = manifest.tiles.edges.path[0];
        for (let dy = -2; dy <= 2; dy++) { // By hand, because a canvas would smooth the edge of an ellipse.
            const half = Math.round(shadow / 2 * Math.sqrt(1 - dy * dy / 7));
            pen.fillRect(Math.round(x) - half, Math.round(y) - 1 + dy, half * 2, 1);
        }
        drawProp(pen, name, x, y);
    }

    g.setTransform(1, 0, 0, 1, 0, 0);
    g.imageSmoothingEnabled = false;
    g.drawImage(ground, view.x + left * scale, view.y + top * scale, width * scale, height * scale);
    return true;
}

function readTiles() {
    if (tilePixels) return tilePixels;
    const image = images.get(manifest?.tiles.image);
    if (!image) return null;
    const canvas = document.createElement('canvas');
    canvas.width = image.width;
    canvas.height = image.height;
    const g = canvas.getContext('2d', { willReadFrequently: true });
    g.drawImage(image, 0, 0);
    return tilePixels = new Uint32Array(g.getImageData(0, 0, image.width, image.height).data.buffer);
}

const wrap = n => (n % 16 + 16) % 16;

/** The same number between 0 and 1 for the same place every time. */
function noise(x, y) {
    let n = Math.imul(x, 374761393) + Math.imul(y, 668265263);
    n = Math.imul(n ^ n >>> 13, 1274126177);
    return ((n ^ n >>> 16) >>> 0) / 2 ** 32;
}

const riverAt = (river, y) => river.x + Math.round(5 * Math.sin(y / 19) + 3 * Math.sin(y / 7));

function groundPixels(tiles, roads, river, left, top, width, height) {
    const kinds = new Uint8Array(width * height);
    const rails = new Uint8Array(width * height);
    for (let j = 0; j < height; j++) {
        const y = top + j, bend = WOBBLE[wrap(y)], stream = river && riverAt(river, y);
        for (let i = 0; i < width; i++) {
            const x = left + i, wave = WOBBLE[wrap(x)];
            const inRiver = river && Math.abs(x - stream) <= river.width / 2;
            const road = roads.find(([rx, ry, rw, rh]) => river && Math.abs(x - river.x) <= river.width / 2 + 11
                ? x >= rx && x < rx + rw && y >= ry && y < ry + rh
                : x >= rx + bend && x < rx + rw + bend && y >= ry + wave && y < ry + rh + wave);
            // The bridge is a little longer than the river is wide at any point.
            const bridge = road && river && Math.abs(x - river.x) <= river.width / 2 + 9;
            const at = j * width + i;
            kinds[at] = bridge ? BRIDGE : inRiver ? WATER : road ? PATH : GRASS;
            if (bridge) rails[at] = y - road[1] < 2 || road[1] + road[3] - y <= 2 ? 1 : 0;
        }
    }

    const { names, size, edges } = manifest.tiles;
    const stride = names.length * size;
    const pixel = (name, x, y) => tiles[wrap(y) * stride + names.indexOf(name) * size + wrap(x)];
    const colour = hex => 0xff000000 | parseInt(hex.slice(5, 7), 16) << 16 | parseInt(hex.slice(3, 5), 16) << 8 | parseInt(hex.slice(1, 3), 16);
    const [pathOutside, pathInside] = edges.path.map(colour), [waterOutside, waterInside] = edges.water.map(colour);
    const data = new ImageData(width, height);
    const out = new Uint32Array(data.data.buffer);
    for (let j = 0; j < height; j++) {
        for (let i = 0; i < width; i++) {
            const at = j * width + i, x = left + i, y = top + j, kind = kinds[at];
            const around = [i > 0 && kinds[at - 1], i < width - 1 && kinds[at + 1], j > 0 && kinds[at - width], j < height - 1 && kinds[at + width]];
            const borders = other => around.some(k => k === other);
            if (kind === BRIDGE) {
                out[at] = pixel('bridge', x, rails[at] ? 0 : 4 + wrap(y) % 8);
            } else if (kind === PATH) {
                out[at] = borders(GRASS) ? pathInside : pixel('path', x, y);
            } else if (kind === WATER) {
                out[at] = borders(GRASS) || borders(BRIDGE) ? waterInside : pixel('water', x, y);
            } else if (borders(PATH)) {
                out[at] = pathOutside;
            } else if (borders(WATER)) {
                out[at] = waterOutside;
            } else {
                const chance = noise(Math.floor(x / 16), Math.floor(y / 16));
                out[at] = pixel(chance > 0.96 ? 'flowers' : chance > 0.9 ? 'tuft' : chance > 0.5 ? 'grass_b' : 'grass_a', x, y);
            }
        }
    }
    return data;
}

/** Trees and rocks for the empty parts of the map, always in the same places. */
function scatter(free, river, left, top, width, height) {
    const cell = 46, props = [];
    for (let row = Math.floor(top / cell); row <= (top + height) / cell + 1; row++) {
        for (let column = Math.floor(left / cell) - 1; column <= (left + width) / cell + 1; column++) {
            const chance = noise(column + 71, row + 13);
            if (chance > 0.72) continue;
            const name = chance > 0.66 ? 'rock' : chance > 0.42 ? 'tree_b' : chance > 0.14 ? 'tree_a' : 'grove';
            if (!hasProp(name)) continue;
            const [, , w, h] = manifest.sprites[name];
            const x = Math.round((column + noise(row, column) * 0.8) * cell), y = Math.round((row + noise(column, row + 5) * 0.8) * cell);
            const covers = ([rx, ry, rw, rh]) => x + w / 2 > rx && x - w / 2 < rx + rw && y > ry && y - h < ry + rh;
            const inRiver = river && Math.abs(x - river.x) < (river.width + w) / 2 + 9;
            if (!inRiver && !free.some(covers)) props.push([name, x, y]);
        }
    }
    return props;
}
