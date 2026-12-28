// Gives the notices of WorldNotices.razor their places over the canvas, and paints their pictures. CSS moves them.
// They keep clear of names, faces, buttons and each other as far as there is room.

import * as art from './world-art.js';

const BELOW = 4; // The place below the feet in besideHero, before which all are above the name.
const GAP = 3; // Art pixels between a notice and what it keeps clear of.
const SPRITES = new URL('../assets/sprites/', import.meta.url);
const KEEP_CLEAR = '.world-name, .world-place > span, .world-overview, .story-card, .world-tip, .names-offer, .pins';

let stage, layer, observer;
const icons = new Map(); // Promises of small pictures of the items, by the name of their file.
let sized = new WeakSet(); // The notices whose box fits their text.
const chosen = new WeakMap(); // Where each notice is, so that it doesn't jump around while a hero walks.

export function start(element, onChange) {
    stage = element;
    layer = stage.querySelector('.notices');
    observer = new MutationObserver(changes => {
        // Styles are what this module itself changes.
        if (!changes.some(change => change.type === 'childList')) return;
        for (const canvas of layer.querySelectorAll('canvas:not([data-painted])')) paint(canvas);
        onChange();
    });
    observer.observe(layer, { childList: true, subtree: true });
    // A notice that was measured before the font arrived has the wrong size.
    document.fonts.load('16px "Jersey 10"').then(() => {
        sized = new WeakSet();
        onChange();
    });
}

export function stop() {
    observer?.disconnect();
    stage = layer = observer = null;
}

/**
 * @param ratio The size of an art pixel in CSS pixels.
 * @param heroes Rectangles of what is drawn of the heroes, with their middle as x.
 * @param faces Rectangles of the faces of bosses.
 */
export function place(ratio, heroes, faces) {
    if (!layer.childElementCount) return;
    const from = stage.getBoundingClientRect();
    const labels = [...stage.querySelectorAll(KEEP_CLEAR)].map(label => {
        const box = label.getBoundingClientRect();
        return { left: box.left - from.left, top: box.top - from.top, width: box.width, height: box.height, hero: label.closest('[data-world-hero]')?.dataset.worldHero };
    });
    const taken = [...labels.filter(label => label.width), ...faces, ...heroes];
    const gap = GAP * ratio;
    const width = stage.clientWidth, height = stage.clientHeight;
    const snap = value => Math.round(value / ratio) * ratio;

    // A speech bubble has the least choice, and rewards the most.
    const order = ['notice-bubble', 'notice-banner', 'notice-chips', 'notice-floats'];
    const shown = [...layer.children].sort((a, b) => order.indexOf(a.className.split(' ')[0]) - order.indexOf(b.className.split(' ')[0]));
    for (const notice of shown) {
        const hero = heroes.find(h => h.hero === notice.dataset.noticeAt);
        fit(notice, ratio);
        const w = notice.offsetWidth, h = notice.offsetHeight;
        const places = hero ? besideHero(hero, labels.find(l => l.width && l.hero === hero.hero), w, h, gap) : atEdge(notice, heroes, w, h, gap, width, height);
        if (notice.dataset.noticeAt && !hero) {
            notice.style.visibility = 'hidden';
            continue;
        }
        const boxes = places.map(([left, top]) => ({
            left: Math.max(gap, Math.min(width - w - gap, left)),
            top: Math.max(gap, Math.min(height - h - gap, top)), width: w, height: h,
        }));
        const covered = boxes.map(box => taken.reduce((sum, other) => sum + overlap(box, other), 0));
        const least = Math.min(...covered);
        const before = chosen.get(notice);
        const best = before !== undefined && covered[before] <= least + 1 ? before : covered.indexOf(least);
        chosen.set(notice, best);
        const box = boxes[best];
        taken.push(box);
        notice.style.transform = `translate(${snap(box.left)}px, ${snap(box.top)}px)`;
        notice.style.visibility = 'visible';
        if (hero) {
            notice.toggleAttribute('data-below', best === BELOW);
            notice.toggleAttribute('data-beside', best > BELOW);
            notice.style.setProperty('--tail', `${snap(Math.max(gap, Math.min(w - gap * 2, hero.x - box.left - ratio)))}px`);
        }
    }
}

/** Takes away the room that is left beside text of several lines. */
function fit(notice, ratio) {
    if (sized.has(notice) || notice.className.includes('notice-floats') || notice.className.includes('notice-chips')) return;
    sized.add(notice);
    notice.style.width = '';
    const text = document.createRange();
    text.selectNodeContents(notice.lastElementChild ?? notice);
    const lines = [...text.getClientRects()];
    const used = Math.max(...lines.map(l => l.right)) - Math.min(...lines.map(l => l.left));
    const spare = (notice.lastElementChild ?? notice).getBoundingClientRect().width - used - (notice.lastElementChild ? 0 : parseFloat(getComputedStyle(notice).paddingLeft) * 2);
    if (spare > ratio) notice.style.width = `${notice.offsetWidth - Math.floor(spare / ratio) * ratio}px`;
}

/** Above the name of the hero, below their feet, or at their side. */
function besideHero(hero, name, w, h, gap) {
    const top = Math.min(hero.top, name?.top ?? hero.top) - h - gap * 1.7;
    const middle = hero.top + hero.height / 2 - h / 2;
    return [
        [hero.x - w / 2, top],
        [hero.x - w * 0.15, top],
        [hero.x - w * 0.85, top],
        [hero.x - w / 2, top - h - gap],
        [hero.x - w / 2, hero.top + hero.height + gap * 1.7],
        [hero.left + hero.width + gap, middle],
        [hero.left - w - gap, middle],
    ];
}

/** At the top, at the bottom, or just under the heroes. Small ones start in the corner. */
function atEdge(notice, heroes, w, h, gap, width, height) {
    const [left, centre, right] = [gap, (width - w) / 2, width - w - gap];
    const xs = notice.classList.contains('notice-chips') ? [left, right] : [centre, left, right];
    const feet = Math.max(0, ...heroes.map(hero => hero.top + hero.height)) + gap;
    return [gap, height - h - gap, feet, height * 0.25].flatMap(top => xs.map(x => [x, top]));
}

function overlap(a, b) {
    const x = Math.min(a.left + a.width, b.left + b.width) - Math.max(a.left, b.left);
    const y = Math.min(a.top + a.height, b.top + b.height) - Math.max(a.top, b.top);
    return x > 0 && y > 0 ? x * y : 0;
}

// --- Pictures ---

async function paint(canvas) {
    canvas.dataset.painted = '';
    const g = canvas.getContext('2d');
    const hero = canvas.dataset.noticePortrait;
    if (hero) {
        const clip = art.clip(art.sheetOf(hero, 'map'), 'base/idle');
        // Their head, which is the upper half of them.
        if (clip) art.drawStep(g, clip, 0, canvas.width / 2, clip.height);
        return;
    }
    const name = canvas.dataset.noticeItem;
    prepare([name]);
    const icon = await icons.get(name);
    if (icon) g.putImageData(icon, 0, 0);
    else canvas.hidden = true;
}

/** Loads the pictures of items before a notice needs them, so that a reward never rises without its own. */
export function prepare(items) {
    for (const item of items) {
        const name = item.toLowerCase().replaceAll(' ', '_');
        if (!icons.has(name)) icons.set(name, shrink(name));
    }
}

/** The picture of an item at half its size. Each pixel takes the most common colour of the four that it stands for, and the darkest of equals. */
async function shrink(name) {
    const image = new Image();
    image.src = new URL(`${name}.png`, SPRITES);
    try {
        await image.decode();
    } catch {
        return null;
    }
    const size = 32;
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = size;
    const g = canvas.getContext('2d', { willReadFrequently: true });
    g.drawImage(image, 0, 0, size, size);
    const pixels = new Uint32Array(g.getImageData(0, 0, size, size).data.buffer);
    const small = new ImageData(size / 2, size / 2);
    const out = new Uint32Array(small.data.buffer);
    const light = c => (c & 255) * 3 + (c >> 8 & 255) * 6 + (c >> 16 & 255);
    for (let y = 0; y < size; y += 2) {
        for (let x = 0; x < size; x += 2) {
            const at = y * size + x;
            const four = [pixels[at], pixels[at + 1], pixels[at + size], pixels[at + size + 1]].filter(c => c >>> 24 > 127);
            if (four.length < 2) continue;
            const count = c => four.filter(other => other === c).length;
            out[y / 2 * (size / 2) + x / 2] = four.sort((a, b) => count(b) - count(a) || light(a) - light(b))[0];
        }
    }
    return small;
}
