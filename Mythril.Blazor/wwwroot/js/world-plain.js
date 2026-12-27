// Paints a simple scene for every location that has no art yet: a backdrop and a ground in the colours of the place.
// world-art.js takes over as soon as a location is in its manifest.

const HORIZON = 104; // Art pixels from the top of a scene.

// Colours go from far to near. 'backdrop' is one of the functions below.
const REGIONS = {
    Plains: { backdrop: hills, far: ['#7fa8c4', '#a5c3cc'], shapes: ['#5f8a78', '#4b7a55'], ground: ['#4f7f47', '#447040'] },
    Forest: { backdrop: trees, far: ['#24443f', '#2f5a4c'], shapes: ['#1d3530', '#3a2c2a'], ground: ['#365c3a', '#2d4e34'] },
    Mine: { backdrop: cave, far: ['#2c2a38', '#353244'], shapes: ['#1f1d29', '#7a86a8'], ground: ['#4b4654', '#403c49'] },
    Water: { backdrop: shore, far: ['#6fa0bb', '#9cc3c9'], shapes: ['#2f6486', '#4a86a0'], ground: ['#b59a6c', '#a58a5f'] },
    Library: { backdrop: hall, far: ['#4a4052', '#433a4b'], shapes: ['#6d6072', '#857688'], ground: ['#5c5160', '#514757'] },
};
const PLACES = {
    'Sun-drenched Plains': { backdrop: hills, far: ['#d9a566', '#ecc98a'], shapes: ['#b98350', '#a06f45'], ground: ['#c29a5b', '#b38b50'] },
    'Crystal Peaks': { backdrop: cave, far: ['#33405e', '#3d4d6e'], shapes: ['#26304a', '#8fd0dd'], ground: ['#5b6a86', '#4f5d78'] },
    'Tidal Caverns': { backdrop: shore, far: ['#1f3142', '#284053'], shapes: ['#1d5570', '#3a86a0'], ground: ['#5a6470', '#4e5763'] },
    'Old Foundry': { backdrop: hall, far: ['#2b2423', '#332a28'], shapes: ['#4a3a34', '#d9772e'], ground: ['#4b4340', '#403936'] },
    'Drowned Belfry': { backdrop: shore, far: ['#1c3038', '#24404a'], shapes: ['#1f5f63', '#4f8f7c'], ground: ['#56676a', '#4a595c'] },
    'Stormspire': { backdrop: hills, far: ['#3a3358', '#4b4270'], shapes: ['#5d5287', '#48406c'], ground: ['#6b6a80', '#5d5c72'] },
    'Mythril Sanctum': { backdrop: hall, far: ['#34505c', '#2f4853'], shapes: ['#6f96a0', '#9cc4c8'], ground: ['#4c6872', '#435d67'] },
    'Quiet Fields': { backdrop: hills, far: ['#8d8d92', '#a3a3a7'], shapes: ['#77777c', '#66666b'], ground: ['#85858a', '#7a7a7f'] },
    'The Far Shore': { backdrop: shore, far: ['#2b1f45', '#3b2a5c'], shapes: ['#1a1a2c', '#5f7fc4'], ground: ['#26242e', '#1f1d27'] },
    'Void Rift': { backdrop: cave, far: ['#2a1b3d', '#36224d'], shapes: ['#1a1029', '#b06be0'], ground: ['#3f2f55', '#362849'] },
};

export function paintPlainScene(g, name, region, view) {
    const look = PLACES[name] ?? REGIONS[region] ?? REGIONS.Plains;
    const colours = Object.fromEntries(Object.entries(look).filter(([, v]) => Array.isArray(v)).map(([k, v]) => [k, v.map(pack)]));
    const { scale } = view;
    const left = -Math.ceil(view.x / scale), top = -Math.ceil(view.y / scale);
    const width = Math.ceil(g.canvas.width / scale) + 1, height = Math.ceil(g.canvas.height / scale) + 1;
    const data = new ImageData(width, height);
    const out = new Uint32Array(data.data.buffer);
    for (let j = 0; j < height; j++) {
        for (let i = 0; i < width; i++) {
            const x = left + i, y = top + j;
            out[j * width + i] = y < HORIZON ? look.backdrop(x, y, colours) : ground(x, y, colours.ground);
        }
    }

    const picture = document.createElement('canvas');
    picture.width = width;
    picture.height = height;
    picture.getContext('2d').putImageData(data, 0, 0);
    g.setTransform(1, 0, 0, 1, 0, 0);
    g.imageSmoothingEnabled = false;
    g.drawImage(picture, view.x + left * scale, view.y + top * scale, width * scale, height * scale);
}

const pack = hex => 0xff000000 | parseInt(hex.slice(5, 7), 16) << 16 | parseInt(hex.slice(3, 5), 16) << 8 | parseInt(hex.slice(1, 3), 16);

/** The same number between 0 and 1 for the same place every time. */
function noise(x, y) {
    let n = Math.imul(x, 374761393) + Math.imul(y, 668265263);
    n = Math.imul(n ^ n >>> 13, 1274126177);
    return ((n ^ n >>> 16) >>> 0) / 2 ** 32;
}

/** Goes from the first colour to the second between two heights, in a checkered pattern. */
const blend = (x, y, from, to, [a, b]) => (y - from) / (to - from) > [0.25, 0.75][x + y & 1] ? b : a;

function ground(x, y, colours) {
    if (y < HORIZON + 2) return colours[1];
    // Patches get larger towards the viewer.
    const size = 5 + Math.floor((y - HORIZON) / 16) * 3;
    return noise(Math.floor(x / size / 2), Math.floor(y / size) + size * 31) > 0.62 ? colours[1] : colours[0];
}

function hills(x, y, { far, shapes }) {
    if (y > HORIZON - 14 - 9 * Math.sin(x / 41 + 2) - 4 * Math.sin(x / 17)) return shapes[1];
    if (y > HORIZON - 34 - 12 * Math.sin(x / 57) - 5 * Math.sin(x / 23 + 1)) return shapes[0];
    return blend(x, y, 10, 70, far);
}

function trees(x, y, { far, shapes }) {
    const crown = 44 + Math.round(8 * Math.sin(x / 19) + 5 * Math.sin(x / 7));
    if (y < crown) return noise(x >> 3, y >> 2) > 0.7 ? far[1] : shapes[0];
    const trunk = Math.floor(x / 34), middle = trunk * 34 + 8 + Math.floor(noise(trunk, 5) * 18);
    if (Math.abs(x - middle) < 4 + (y > HORIZON - 5 ? 2 : 0)) return shapes[1];
    return blend(x, y, 40, HORIZON, far);
}

function cave(x, y, { far, shapes }) {
    const column = Math.floor(x / 11), across = Math.abs((x % 11 + 11) % 11 - 5);
    if (y < 14 + noise(column, 3) * 34 - across * 4) return shapes[0];
    // Crystals stand along the foot of the wall.
    const crystal = Math.floor(x / 26), middle = crystal * 26 + 13, size = noise(crystal, 9) * 34;
    const rise = HORIZON - y, half = Math.min(rise + 2, (size - rise) / 2, 5);
    if (size > 12 && Math.abs(x - middle) <= half) return x < middle ? shapes[1] : far[1];
    return noise(x >> 4, (y >> 3) + (x >> 4) % 2) > 0.6 ? far[1] : far[0];
}

function shore(x, y, { far, shapes }) {
    const sea = HORIZON - 30;
    if (y < sea) return blend(x, y, 0, sea, far);
    return (y - sea) % 6 === 0 && noise(x >> 3, y) > 0.55 ? shapes[1] : shapes[0];
}

function hall(x, y, { far, shapes }) {
    const across = ((x - 32) % 64 + 64) % 64;
    const isCapital = y < 22 || y > HORIZON - 8;
    if (across < 16 || (isCapital && (across < 19 || across > 60))) return across % 5 === 1 || (isCapital && y % 8 === 0) ? shapes[1] : shapes[0];
    const row = Math.floor(y / 10);
    return (y % 10 + 10) % 10 === 0 || (x + row % 2 * 10) % 20 === 0 ? far[1] : far[0];
}
