// The markers at the edge of the map for heroes who are out of view: their face, name and place, and an arrow that points
// at them. A marker is the hero's own button in another place, so there is only one thing to tap for each hero.

import * as art from './world-art.js';

const HEIGHT = 48, EDGE = 8, GAP = 6; // CSS pixels.
const STEP = 4;
const STAY = 40; // A marker moves on only when a better place is this much nearer, so that it doesn't jump around.
const FACE = { width: 24, height: 22 };
const ARROW = 11;
const GOLD = '#ffd166';
const WAYS = ['right', 'down-right', 'down', 'down-left', 'left', 'up-left', 'up', 'up-right'];

const widths = new Map(); // By what the marker says.
const chosen = new WeakMap(); // Where each marker is.

/** Forgets the sizes, because the font or the screen may have changed them. */
export const forget = () => widths.clear();

/** Turns a marker back into the button over the hero. */
export function remove(button) {
    if (!button.dataset.away) return;
    delete button.dataset.away;
    chosen.delete(button);
}

/**
 * Puts the button at the edge of the area, in the direction of the hero.
 * @param target Where the hero is, in CSS pixels.
 * @param area The free part of the map, which starts at 0, 0.
 * @param taken Rectangles that the marker must not cover.
 * @returns the rectangle of the marker.
 */
export function place(button, hero, target, area, taken) {
    const [right, down] = [target.x - area.width / 2, target.y - area.height / 2];
    const way = Math.round(Math.atan2(down, right) / (Math.PI / 4)) & 7;
    if (button.dataset.away !== WAYS[way]) {
        button.dataset.away = WAYS[way];
        paintArrow(button.querySelector('[data-world-arrow]'), way);
    }
    button.style.width = 'max-content';
    button.style.height = `${HEIGHT}px`;
    paintFace(button, hero);

    const text = button.textContent;
    if (!widths.has(text)) widths.set(text, button.offsetWidth);
    const width = widths.get(text), height = HEIGHT;
    const maxLeft = Math.max(EDGE, area.width - width - EDGE), maxTop = Math.max(EDGE, area.height - height - EDGE);
    const part = Math.min(Math.abs(area.width / 2 / (right || 1)), Math.abs(area.height / 2 / (down || 1)));
    const ideal = {
        left: Math.max(EDGE, Math.min(maxLeft, area.width / 2 + right * part - width / 2)),
        top: Math.max(EDGE, Math.min(maxTop, area.height / 2 + down * part - height / 2)),
    };
    const far = ({ left, top }) => Math.abs(left - ideal.left) + Math.abs(top - ideal.top);
    const covered = ({ left, top }) => taken.reduce((sum, t) => sum
        + Math.max(0, Math.min(left + width + GAP, t.left + t.width) - Math.max(left - GAP, t.left))
        * Math.max(0, Math.min(top + height + GAP, t.top + t.height) - Math.max(top - GAP, t.top)), 0);

    // It slides along the edges until it covers nothing.
    const spots = [ideal];
    for (let left = EDGE; left <= maxLeft; left += STEP) spots.push({ left, top: EDGE }, { left, top: maxTop });
    for (let top = EDGE; top <= maxTop; top += STEP) spots.push({ left: EDGE, top }, { left: maxLeft, top });
    let best = null, least = Infinity;
    for (const spot of spots) {
        const cost = far(spot) + (far(spot) < least ? covered(spot) * 1000 : Infinity);
        if (cost < least) [best, least] = [spot, cost];
    }
    const before = chosen.get(button);
    if (before && before.left <= maxLeft && before.top <= maxTop && far(before) < far(best) + STAY && !covered(before)) best = before;
    chosen.set(button, best);

    button.style.visibility = 'visible';
    button.style.transform = `translate(${Math.round(best.left)}px, ${Math.round(best.top)}px)`;
    return { ...best, width, height };
}

function paintArrow(canvas, way) {
    canvas.width = canvas.height = ARROW; // Which also empties it.
    const g = canvas.getContext('2d'), middle = (ARROW - 1) / 2;
    const [cos, sin] = [Math.cos(way * Math.PI / 4), Math.sin(way * Math.PI / 4)];
    g.fillStyle = GOLD;
    for (let y = 0; y < ARROW; y++) {
        for (let x = 0; x < ARROW; x++) {
            const ahead = (x - middle) * cos + (y - middle) * sin, aside = (y - middle) * cos - (x - middle) * sin;
            if (ahead > -3 && Math.abs(aside) <= 4.7 - ahead * 0.95) g.fillRect(x, y, 1, 1);
        }
    }
}

/** The head of a hero in the clothes of their cadence. */
export function paintFace(button, hero) {
    const canvas = button.querySelector('[data-world-face]');
    const clip = art.heroClip(hero, 'map', 'idle');
    if (!clip || canvas.dataset.painted === clip.name) return;
    canvas.dataset.painted = clip.name;
    canvas.width = FACE.width;
    canvas.height = FACE.height;
    art.drawStep(canvas.getContext('2d'), clip, 0, FACE.width / 2, clip.height + 1);
}
