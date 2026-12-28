// Which part of the world the map shows. It follows a hero until the player drags it or something else is to be seen,
// and it stops at the edge of the known land. All sizes are art pixels.

import { doorOf, placeOf, roadsTo } from './world-map.js';

const FAST = 7; // How quickly it moves to where it looks: the larger, the quicker.
const NEAR = 2; // From here it takes the last step at once.
const ABOVE_HERO = 14; // It looks at the place behind the hero as well.
const AROUND_PLACE = 100, AROUND_ROAD = 60;

let land = { left: 0, top: 0, right: 0, bottom: 0 };
let size = { width: 0, height: 0 };
let at = null;
let goal = null; // A point to look at instead of the hero.
let isFree = false; // Whether the player has dragged it away.

/** The known land: these places and the roads to them. */
export function setLand(names) {
    const boxes = [
        ...names.map(placeOf).map(p => [p.at[0] - AROUND_PLACE, p.label[1] - 40, p.at[0] + AROUND_PLACE, doorOf(p)[1] + 50]),
        ...roadsTo(names).map(([[x1, y1], [x2, y2]]) => [Math.min(x1, x2) - AROUND_ROAD, Math.min(y1, y2) - AROUND_ROAD, Math.max(x1, x2) + AROUND_ROAD, Math.max(y1, y2) + AROUND_ROAD]),
    ];
    const [left, top] = [0, 1].map(i => Math.min(...boxes.map(box => box[i])));
    const [right, bottom] = [2, 3].map(i => Math.max(...boxes.map(box => box[i])));
    return land = { left, top, right, bottom };
}

/** How much of the world fits on the screen. */
export function setSize(width, height) {
    size = { width, height };
}

/** Looks at the hero again. */
export function follow() {
    goal = null;
    isFree = false;
}

export function lookAt(x, y) {
    goal = { x, y };
    isFree = false;
}

/** Shows what a finger or a mouse pulls into view. */
export function drag(from, right, down) {
    isFree = true;
    at = clamp({ x: from.x - right, y: from.y - down });
}

/** The point in the middle of the screen. */
export const middle = () => at;

/** Goes straight to where it would move. */
export function jump() {
    at = null;
}

/** Moves for so many seconds, and returns whether it has further to go. */
export function move(hero, seconds) {
    if (isFree && at) {
        at = clamp(at);
        return false;
    }
    const target = clamp(goal ?? { x: hero.x, y: hero.y - ABOVE_HERO });
    if (!at || Math.hypot(target.x - at.x, target.y - at.y) <= NEAR) {
        at = target;
        return false;
    }
    const part = 1 - Math.exp(-seconds * FAST);
    at = { x: at.x + (target.x - at.x) * part, y: at.y + (target.y - at.y) * part };
    return part < 1;
}

function clamp({ x, y }) {
    const within = (n, from, to, length) => to - from <= length ? (from + to) / 2 : Math.max(from + length / 2, Math.min(to - length / 2, n));
    return { x: within(x, land.left, land.right, size.width), y: within(y, land.top, land.bottom, size.height) };
}
