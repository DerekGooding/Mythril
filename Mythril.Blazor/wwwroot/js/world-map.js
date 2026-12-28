// Where everything is on the map of the world, and the ways between the places. The positions come from
// content_graph.json. They are art pixels, and those of heroes are where their feet are.

const ROAD = 24; // The width of a road, which has room for the feet of both lanes.
// Heroes keep to the right, so those who meet pass on two sides of the road: this many art pixels apart.
const LANE = 14;
const STEP = 14; // The width of the path from a road to a landmark.

let places = {};
let neighbours = new Map(); // The points where roads bend, meet or end, each with those that it is joined to.

const key = ([x, y]) => `${x},${y}`;
const isBetween = (n, a, b) => n >= Math.min(a, b) && n <= Math.max(a, b);
/** Roads and ways only go straight up, down or sideways. */
const isOn = ([x, y], [a, b]) => isBetween(x, a[0], b[0]) && isBetween(y, a[1], b[1]);
const piecesOf = points => points.slice(1).map((point, i) => [points[i], point]);

export function load(from) {
    places = from;
    neighbours = new Map();
    const roads = Object.values(places).map(place => place.road);
    const points = new Map(roads.flat().map(point => [key(point), point]));
    for (const id of points.keys()) neighbours.set(id, []);
    for (const piece of roads.flatMap(piecesOf)) {
        const stops = [...points.values()].filter(point => isOn(point, piece)).sort((a, b) => a[0] - b[0] || a[1] - b[1]);
        for (const [a, b] of piecesOf(stops)) {
            if (neighbours.get(key(a)).some(n => key(n) === key(b))) continue;
            neighbours.get(key(a)).push(b);
            neighbours.get(key(b)).push(a);
        }
    }
}

const first = () => Object.values(places)[0];

/** A save can have a hero in a place that the game no longer has. */
export const placeOf = name => places[name] ?? first();

/** Where the road ends, in front of the place. */
export const doorOf = place => place.road.at(-1);

/** The points on the way along the roads, which have no circles. */
function wayBetween(from, to, before = null) {
    if (key(from) === key(to)) return [from];
    for (const next of neighbours.get(key(from))) {
        if (before && key(next) === key(before)) continue;
        const rest = wayBetween(next, to, from);
        if (rest) return [from, ...rest];
    }
    return null;
}

/** Leaves out every point that isn't a corner, and every stretch that would be walked there and back. */
function straighten(points) {
    const way = [];
    for (const point of points) {
        way.push(point);
        while (way.length > 1) {
            const [a, b, c] = way.length > 2 ? way.slice(-3) : [null, ...way.slice(-2)];
            if (key(b) === key(c)) way.pop();
            else if (a && (a[0] === b[0] && b[0] === c[0] || a[1] === b[1] && b[1] === c[1])) way.splice(-2, 1);
            else break;
        }
    }
    return way;
}

/** The corners on the way of a hero from their spot in one place to their spot in another, on the right side of the road. */
export function route(from, to, index) {
    const [start, end] = [placeOf(from), placeOf(to)];
    if (start === end) return [start.spots[index], end.spots[index]];
    const way = straighten([[start.spots[index][0], doorOf(start)[1]], ...wayBetween(doorOf(start), doorOf(end)), [end.spots[index][0], doorOf(end)[1]]]);
    const rights = piecesOf(way).map(([a, b]) => [-Math.sign(b[1] - a[1]), Math.sign(b[0] - a[0])]);
    const lane = way.map(([x, y], i) => {
        const sides = [rights[i - 1], rights[i]].filter(Boolean);
        return [x + sides.reduce((sum, s) => sum + s[0], 0) * LANE / 2, y + sides.reduce((sum, s) => sum + s[1], 0) * LANE / 2];
    });
    return [start.spots[index], ...lane, end.spots[index]];
}

const distance = (a, b) => Math.hypot(b[0] - a[0], b[1] - a[1]);

export const lengthOf = points => piecesOf(points).reduce((sum, [a, b]) => sum + distance(a, b), 0);

/** Where somebody is who has walked this far. */
export function along(points, walked) {
    for (const [a, b] of piecesOf(points)) {
        const length = distance(a, b);
        if (walked <= length && length > 0) return [a[0] + (b[0] - a[0]) * walked / length, a[1] + (b[1] - a[1]) * walked / length];
        walked -= length;
    }
    return points.at(-1);
}

/** How far it is, on each of two ways, to the last point that both go through on the same side of the road, or null. */
export function lastShared(points, others) {
    const reach = (way, point) => {
        let walked = 0;
        for (const [a, b] of piecesOf(way)) {
            if ((a[0] === b[0] || a[1] === b[1]) && isOn(point, [a, b])) return walked + distance(a, point);
            walked += distance(a, b);
        }
        return null;
    };
    return [...points, ...others]
        .map(point => [reach(points, point), reach(others, point)])
        .filter(([a, b]) => a !== null && b !== null)
        .sort((a, b) => b[0] - a[0])[0] ?? null;
}

/** The roads from the first place to all of these, as stretches between two points. */
export function roadsTo(names) {
    const found = new Map();
    for (const name of names) {
        for (const piece of piecesOf(wayBetween(doorOf(first()), doorOf(placeOf(name))))) found.set(piece.map(key).join(), piece);
    }
    return [...found.values()];
}

/** The ground of these roads, and of the paths from there to these places, as rectangles of [x, y, width, height]. */
export function pathsTo(names) {
    const paths = roadsTo(names).map(([[x1, y1], [x2, y2]]) =>
        [Math.min(x1, x2) - ROAD / 2, Math.min(y1, y2) - ROAD / 2 + 1, Math.abs(x1 - x2) + ROAD, Math.abs(y1 - y2) + ROAD]);
    for (const place of names.map(placeOf)) {
        const [x, y] = doorOf(place), xs = place.spots.map(spot => spot[0]);
        const top = place.at[1] + (place.props.some(prop => prop.name === 'pool') ? 14 : 3);
        if (place.at[0] === x) paths.push([x - STEP / 2, top, STEP, y - top]);
        // The road goes on as far as heroes have to walk on it.
        const left = Math.min(...xs) - ROAD / 2;
        paths.push([left, y - ROAD / 2 + 1, Math.max(...xs) + ROAD / 2 - left, ROAD]);
    }
    return paths;
}
