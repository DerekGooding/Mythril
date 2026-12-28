// Loads the pixel art of the map and the location scenes, and draws it. wwwroot/assets/world/manifest.json lists every
// sheet, clip, prop and background. Anything that isn't in there, or that fails to load, is reported as missing, and
// world.js draws its placeholder shape instead.

const FOLDER = new URL('../assets/world/', import.meta.url);

let manifest = null;
const images = new Map();
let loading = null;
let tiles = null;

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

/** The width and height of a prop. */
export const sizeOf = name => manifest.sprites[name].slice(2);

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

/** The pixels of the ground tiles, which stand side by side, with their names and their size, or null when they are missing. */
export function readTiles() {
    if (tiles) return tiles;
    const image = images.get(manifest?.tiles.image);
    if (!image) return null;
    const canvas = document.createElement('canvas');
    canvas.width = image.width;
    canvas.height = image.height;
    const g = canvas.getContext('2d', { willReadFrequently: true });
    g.drawImage(image, 0, 0);
    const { names, size, edges } = manifest.tiles;
    return tiles = { names, size, edges, pixels: new Uint32Array(g.getImageData(0, 0, image.width, image.height).data.buffer), stride: image.width };
}
