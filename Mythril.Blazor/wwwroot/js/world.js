// Draws the map and location scenes of the world prototype. WorldScreen.razor.cs sends a snapshot when a task changes
// and about once a second, and this module animates in between. world-art.js draws the art, and anything that has none is
// a placeholder shape here.

import * as art from './world-art.js';
import * as sound from './sound.js';
import * as notices from './notices.js';
import { paintPlainScene } from './world-plain.js';

const TILE = 16;
const FRAME_MS = 1000 / 30;
const IDLE_FRAME_MS = 100; // Heroes who only breathe need fewer frames.

const SCENE = { width: 320, height: 180 };
const PANEL_MIN_WIDTH = 300; // CSS pixels, when the panel is beside the scene.

// The places come from content_graph.json when the screen starts.
// Each layout's size is the part of the map that must always be visible. The ground continues past it to fill the
// screen. 'elsewhere' stands in for every location that the prototype doesn't draw. Every location has a stretch of
// road at height 'road', which meets the others at x = 'trunk', and heroes stand beside it at 'spots'. Heroes who leave
// one location for another together have equally long ways, so the spots are in the order in which they line up. A spot
// is at least CLEAR_Y away from every lane, so that nobody walks over a hero who stands there.
const LANDSCAPE = {
    width: 320,
    height: 200,
    trunk: 152,
    river: { x: 116, width: 18 },
    homes: [[27, 108], [80, 110]],
    well: [-8, 152],
    places: {},
    elsewhere: { x: 188, y: 136, road: 166, spots: [[216, 136], [248, 136], [280, 136]] },
};
const PORTRAIT = {
    width: 192,
    height: 351,
    trunk: 160,
    homes: [[31, 190], [87, 191]], // Between the road to the forest and the heroes, and in the way of neither.
    well: [126, 192],
    places: {},
    elsewhere: { x: 122, y: 287, road: 317, spots: [[92, 287], [60, 287], [28, 287]] },
};

const HERO_ON_MAP = 32;
const HERO_IN_SCENE = 48;
const FEET_ON_MAP = 19; // Below the middle of a hero. Sprites with larger heads stand a little lower than the shapes.
const FEET_IN_SCENE = 24;
const SCENE_HERO_Y = 126;
// A boss stands in the middle of its scene. These places leave its face free, also of names.
const AT_BOSS = { fighter: 107, left: 61, right: 252 };
// Two heroes this far apart, in either direction, don't hide each other's face, name or progress bar.
const CLEAR_X = 32;
const CLEAR_Y = 30;
// Heroes keep to the right, so those who meet pass on two sides of the road: this many art pixels apart.
const LANE = 14;
const ROAD = 30; // The width of every road, which leaves room for the feet of both lanes.
const ROAD_TOP = 4; // From the middle of the heroes in the far lane to the far edge of the road.
const DEFEAT_SECONDS = 2; // How long before the end of a hunt the monster falls.
const ART_TIMEOUT_MS = 3000; // How long the screen stays empty before the shapes stand in for art that is still loading.
const PLACE_TOP = 38; // From the middle of a place on the map to the top of what is drawn there, and to the bottom of it.
const PLACE_BOTTOM = 18;
const MUTED = 0.4; // How much colour a place lacks until its story is done, from 0 to 1, unless the manifest says otherwise.
const FADE_MS = 2500; // How long its colour takes to come back.
const CATCH_UP = 2.5; // How much faster a hero walks after waiting for the others.

const GRASS = '#45713f'; // The colour of the map until its art is there.

let root, stage, canvas, ctx, dotnet, resizer, listeners;
let snapshot = null;
let receivedAt = 0;
let view = null;
const backgroundCanvas = document.createElement('canvas'); // Reused, because phones limit the memory of all canvases together.
let background = null; // That canvas, or null when it has to be painted again.
const mutedCanvas = document.createElement('canvas'); // A copy of the muted background while its colour comes back, and empty otherwise.
let fadingSince = 0;
let pinsHeight = 0; // Of the list of pins, where it lies over the map.
let standing = []; // The landmarks of the map, which a hero can walk behind.
let isReady = false;
let map = LANDSCAPE;
let trips = new Map(); // How far along their way the walking heroes are shown, by name.
let nameWidths = new Map();
let steppedAt = 0;
let lastDrawn = null;
let timer = 0;
let frame = 0;
let drag = null;

const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');

export function start(element, callback, places) {
    sound.start();
    for (const [name, place] of Object.entries(places)) {
        LANDSCAPE.places[name] = place.landscape;
        PORTRAIT.places[name] = place.portrait;
    }
    root = element;
    stage = root.querySelector('.world-stage');
    canvas = stage.querySelector('canvas');
    ctx = canvas.getContext('2d', { alpha: false });
    dotnet = callback;

    listeners = new AbortController();
    const options = { signal: listeners.signal };
    document.addEventListener('visibilitychange', wake, options);
    reducedMotion.addEventListener('change', wake, options);
    root.addEventListener('pointerdown', beginDrag, options);
    document.addEventListener('pointermove', moveDrag, options);
    document.addEventListener('pointerup', endDrag, options);
    document.addEventListener('pointercancel', cancelDrag, options);
    document.addEventListener('keydown', pressKey, options);

    notices.start(stage, () => {
        nameWidths.clear(); // The font may have changed them.
        lastDrawn = null; // What is new has no place yet.
        wake();
    });

    resizer = new ResizeObserver(resize);
    resizer.observe(root);
    resizer.observe(stage);

    const show = () => {
        isReady = true;
        background = null;
        lastDrawn = null;
        wake();
    };
    art.load().then(show);
    setTimeout(() => isReady || show(), ART_TIMEOUT_MS);
}

export function update(next) {
    const isSamePlace = snapshot?.scene === next.scene;
    const isOutdated = !isSamePlace || snapshot.unlocked.length !== next.unlocked.length || snapshot.isRestored !== next.isRestored;
    const colourReturns = isSamePlace && !snapshot.isRestored && next.isRestored;
    snapshot = next;
    receivedAt = performance.now();
    sound.setPlace({ ...next, isBoss: !!next.scene && workersAt(next).some(fights) });
    notices.prepare(next.heroes.flatMap(hero => hero.task?.rewards ?? []));
    if (!isSamePlace) endFade();
    if (colourReturns && background && !reducedMotion.matches) startFade();
    const height = stage.querySelector('.pins')?.offsetHeight ?? 0;
    if (isOutdated || height !== pinsHeight) background = null;
    pinsHeight = height;
    lastDrawn = null; // Blazor may have added buttons that have no position yet.
    wake();
}

export function stop() {
    sound.stop();
    notices.stop();
    listeners?.abort();
    resizer?.disconnect();
    stopDrawing();
    finishDrag();
    endFade();
    snapshot = background = null;
}

// --- Frames ---

function resize() {
    // The style sheet gives the scene or map exactly this much room, and the panel gets the rest.
    const scaleBelow = Math.max(1, Math.floor(root.clientWidth * devicePixelRatio / SCENE.width));
    const scaleBeside = Math.max(1, Math.floor(Math.min(
        (root.clientWidth - PANEL_MIN_WIDTH) * devicePixelRatio / SCENE.width,
        stage.clientHeight * devicePixelRatio / SCENE.height)));
    root.style.setProperty('--scene-height', `${SCENE.height * scaleBelow / devicePixelRatio}px`);
    root.style.setProperty('--map-height', `${LANDSCAPE.height * scaleBelow / devicePixelRatio}px`);
    root.style.setProperty('--scene-width', `${SCENE.width * scaleBeside / devicePixelRatio}px`);

    // Work in whole device pixels, so that every art pixel covers the same number of them.
    canvas.width = Math.max(1, Math.round(stage.clientWidth * devicePixelRatio));
    canvas.height = Math.max(1, Math.round(stage.clientHeight * devicePixelRatio));
    if (!isReady) {
        ctx.fillStyle = GRASS;
        ctx.fillRect(0, 0, canvas.width, canvas.height);
    }
    map = stage.clientHeight > stage.clientWidth ? PORTRAIT : LANDSCAPE;
    trips.clear();
    nameWidths.clear();
    endFade();
    background = null;
    // The new size emptied the canvas, and the browser is about to show it.
    stopDrawing();
    if (canDraw()) tick();
}

/** The map waits for its art, but a location that the player has opened already doesn't. */
const canDraw = () => snapshot && (isReady || snapshot.scene) && !document.hidden;

function stopDrawing() {
    clearTimeout(timer);
    cancelAnimationFrame(frame);
    timer = frame = 0;
}

function wake() {
    clearTimeout(timer);
    timer = 0;
    if (canDraw()) frame ||= requestAnimationFrame(tick);
    else stopDrawing();
}

function tick() {
    frame = 0;
    const wait = draw();
    if (wait && !reducedMotion.matches) {
        timer = setTimeout(wake, wait - 8); // The rest of the wait is for the next animation frame.
    }
}

/** Draws if anything looks different, and returns after how many milliseconds it may look different again, or 0. */
function draw() {
    if (!background) buildBackground();

    const seconds = reducedMotion.matches ? 0 : (performance.now() - receivedAt) / 1000;
    const heroes = snapshot.scene ? sceneHeroes(seconds) : mapHeroes(seconds);
    for (const hero of heroes) {
        dress(hero, seconds);
        if (snapshot.scene && hero.prop && hero.clip) sound.work(hero.name, hero.clip.name, art.frameOf(hero.clip, hero.step), hero.prop.monster && hero.other?.clip.name);
    }
    const colour = fadingSince ? (performance.now() - fadingSince) / FADE_MS : 1;
    if (colour >= 1 || reducedMotion.matches) endFade();
    const key = heroes.map(h => `${h.x},${h.y},${h.turned},${h.bar},${h.clip?.name},${h.step},${h.other?.clip.name},${h.other?.step}`).join('|') + (fadingSince ? colour : '');
    if (key !== lastDrawn) {
        lastDrawn = key;
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        ctx.drawImage(background, 0, 0);
        if (fadingSince) {
            ctx.globalAlpha = 1 - colour;
            ctx.drawImage(mutedCanvas, 0, 0);
            ctx.globalAlpha = 1;
        }
        applyView(ctx);
        ctx.imageSmoothingEnabled = false;
        // What stands nearest to the viewer goes on top.
        const things = [
            ...heroes.map(hero => ({ ground: hero.y + feet(), paint: () => drawHero(hero) })),
            ...heroes.filter(hero => hero.isFighter).map(hero => ({ ground: hero.y + feet() - 1, paint: () => drawOther(hero) })),
            ...standing.map(([name, x, y]) => ({ ground: y, paint: () => art.drawProp(ctx, name, x, y) })),
        ];
        for (const thing of things.sort((a, b) => a.ground - b.ground)) thing.paint();
        for (const hero of heroes) drawBar(hero);
        placeButtons(heroes);
    }
    return fadingSince || heroes.some(h => h.moving) ? FRAME_MS : heroes.some(h => h.clip) ? IDLE_FRAME_MS : 0;
}

function elapsed(task, seconds) {
    return Math.min(task.elapsed + seconds, task.duration);
}

/** Chooses the clip and step of a hero, and those of the monster, person or thing beside them. */
function dress(hero, seconds) {
    const working = hero.task && !hero.task.to; // Also when the time is up, until the snapshot without the task arrives.
    const job = working ? art.taskOf(hero.task.name) : null;
    const done = working ? elapsed(hero.task, seconds) : 0;
    const lastStand = working ? hero.task.duration - done : 0;
    const beaten = !!job?.monster && lastStand < DEFEAT_SECONDS;

    hero.clip = art.heroClip(hero, snapshot.scene ? 'scene' : 'map', hero.facing ? `walk_${hero.facing}` : beaten ? 'idle' : job?.clip ?? 'idle');
    hero.lift = hero.clip ? hero.clip.height - feet() + 1 : heroSize() / 2; // From the middle of the hero to just above their head.
    if (!hero.clip) return;
    // Everyone breathes in their own time. Work follows the task, so that a blow and its effect belong together.
    const index = snapshot.heroes.findIndex(h => h.name === hero.name);
    const time = reducedMotion.matches ? 0 : working && isRunning(hero.task, seconds) ? done : performance.now() / 1000 + index * 0.37;
    hero.step = art.stepAt(hero.clip, time);

    if (!snapshot.scene || !job) return;
    hero.prop = job;
    if (job.beside) {
        const clip = art.clip(job.beside, 'idle');
        if (clip) hero.other = { clip, step: art.stepAt(clip, time) };
    }
    const monster = job.monster;
    if (!monster) return;
    const isHit = hero.clip.order && hero.step >= hero.clip.order.length - 4;
    const clip = art.clip(monster, beaten ? 'defeated' : isHit ? 'hit' : 'idle');
    if (!clip) return;
    const since = beaten ? DEFEAT_SECONDS - lastStand : isHit ? (hero.step - hero.clip.order.length + 4) / hero.clip.fps : time;
    hero.other = { clip, step: reducedMotion.matches ? 0 : art.stepAt(clip, since, beaten || isHit) };
}

const heroSize = () => snapshot.scene ? HERO_IN_SCENE : HERO_ON_MAP;
const feet = () => snapshot.scene ? FEET_IN_SCENE : FEET_ON_MAP;

const isRunning = (task, seconds) => task.elapsed + seconds < task.duration;

function barOf(task, seconds) {
    return task ? Math.round(24 * Math.max(0, elapsed(task, seconds)) / Math.max(1, task.duration)) : -1;
}

function mapHeroes(seconds) {
    walk(seconds);
    return snapshot.heroes.map((hero, index) => {
        const { task } = hero;
        const trip = trips.get(hero.name);
        const [x, y] = trip ? trip.at : placeOf(hero.location).spots[index];
        // The progress bar of a hero who stands still can wait for the next snapshot.
        // The task can be over before a hero has caught up with it.
        const moving = !!trip && (trip.walked < trip.goal || (!!task && isRunning(task, seconds)));
        return { ...hero, x: Math.round(x), y: Math.round(y), bar: barOf(task, seconds), moving, facing: moving ? facingOf(trip) : null };
    });
}

/** The way a walking hero looks, or null while they wait for somebody else. */
function facingOf(trip) {
    if (trip.isWaiting) return null;
    const [fromX, fromY] = along(trip.points, Math.max(0, trip.walked - 0.5));
    const [toX, toY] = along(trip.points, Math.min(trip.length, trip.walked + 0.5));
    if (Math.abs(toX - fromX) > Math.abs(toY - fromY)) return toX > fromX ? 'right' : 'left';
    return toY > fromY ? 'down' : 'up';
}

/**
 * Moves the walking heroes. They share one road in single file: a hero who would hide another waits, and then catches
 * up. So they may be shown a little behind the game, and finish their last steps just after they arrived.
 */
function walk(seconds) {
    const now = performance.now();
    const passed = (now - steppedAt) / 1000;
    steppedAt = now;

    const known = trips;
    trips = new Map();
    const started = [];
    snapshot.heroes.forEach((hero, index) => {
        const { task } = hero;
        let trip = known.get(hero.name);
        if (task?.to) {
            const id = task.id.replace(/-(True|False)$/, ''); // The rest of the id says whether it is finished.
            if (trip?.id !== id) {
                const points = route(task.from, task.to, index);
                trip = { id, from: placeOf(task.from), to: placeOf(task.to), place: task.to, points, length: lengthOf(points), walked: 0 };
                started.push(trip);
            }
            trip.goal = trip.length * Math.max(0, elapsed(task, seconds)) / Math.max(1, task.duration);
            trip.speed = CATCH_UP * trip.length / Math.max(1, task.duration);
        } else if (trip?.place === hero.location && trip.walked < trip.length) {
            trip.goal = trip.length;
        } else {
            return;
        }
        trip.at = along(trip.points, trip.walked);
        trips.set(hero.name, trip);
    });

    // Whoever is on the road goes before those who still have to step onto it, and then the first in line goes first.
    // How far a hero still has to go to the last corner that they share with another one.
    const left = (trip, other) => lengthOf(trip.points.slice(0, trip.to === other.to ? 4 : 3)) - (trip.walked || trip.goal);
    const inOrder = [...trips.values()].sort((a, b) =>
        (b.walked > 0) - (a.walked > 0)
        || left(a, b) - left(b, a));
    inOrder.forEach((trip, i) => {
        const others = inOrder.slice(0, i).filter(o => o.from === trip.from || o.to === trip.to);
        const isClear = ([x, y]) => others.every(o => Math.abs(o.at[0] - x) >= CLEAR_X || Math.abs(o.at[1] - y) >= CLEAR_Y);
        if (started.includes(trip) && trip.goal > trip.speed) {
            // The page was opened in the middle of this journey.
            for (trip.walked = trip.goal; trip.walked > 0 && !isClear(along(trip.points, trip.walked)); trip.walked--);
            trip.walked = Math.max(0, trip.walked);
            trip.at = along(trip.points, trip.walked);
        }
        const limit = Math.min(trip.goal, trip.walked + passed * trip.speed);
        while (trip.walked < limit) {
            const next = Math.min(limit, trip.walked + 1);
            const at = along(trip.points, next);
            if (!isClear(at)) {
                trip.isWaiting = true;
                break;
            }
            trip.isWaiting = false;
            trip.walked = next;
            trip.at = at;
        }
    });
}

const workersAt = ({ heroes, scene }) => heroes.filter(h => h.location === scene && !h.task?.to);

/** The great monsters stand in the background. */
const fights = hero => !!hero.task && !!art.taskOf(hero.task.name)?.back;

function sceneHeroes(seconds) {
    const present = workersAt(snapshot);
    const fighter = present.find(fights);
    // Whoever is second goes to the other side of the boss, and the third behind the fighter.
    const others = present.filter(h => h !== fighter);
    return present.map((hero, index) => {
        const { task } = hero;
        const working = !!task && isRunning(task, seconds);
        // A placeholder has no clip that shows it at work.
        const hops = working && !reducedMotion.matches && !art.heroClip(hero, 'scene', 'idle');
        const bob = hops ? Math.floor(elapsed(task, seconds) * 4) % 2 * 2 : 0;
        // The first of several heroes works to the left, so that everyone's work spreads out from the middle.
        const turned = index === 0 && present.length > 1 && !!task;
        if (fighter) {
            const side = hero === fighter ? 'fighter' : hero === others[0] ? 'right' : 'left';
            // Everyone faces the boss, except those who work at something else, which stands on their outer side.
            const away = !!task && !fights(hero);
            return { ...hero, isFighter: hero === fighter, turned: (side === 'right') !== away, x: AT_BOSS[side], y: SCENE_HERO_Y - bob, bar: barOf(task, seconds), moving: working };
        }
        return { ...hero, turned, x: 160 + (index - (present.length - 1) / 2) * 72, y: SCENE_HERO_Y - bob, bar: barOf(task, seconds), moving: working };
    });
}

const placeOf = name => map.places[name] ?? map.elsewhere;

function route(from, to, index) {
    const [start, end] = [placeOf(from), placeOf(to)];
    const [startX, startY] = start.spots[index], [endX, endY] = end.spots[index];
    if (start === end) return [[startX, startY], [endX, endY]];
    // Up on the right half of the road and down on the left, and to the left on the far half and to the right on the near one.
    const x = map.trunk - Math.sign(end.road - start.road) * LANE / 2;
    const leaveY = start.road + (map.trunk > startX ? LANE : 0), arriveY = end.road + (endX > map.trunk ? LANE : 0);
    return [[startX, startY], [startX, leaveY], [x, leaveY], [x, arriveY], [endX, arriveY], [endX, endY]];
}

const distance = (a, b) => Math.hypot(b[0] - a[0], b[1] - a[1]);

const lengthOf = points => points.slice(1).reduce((sum, p, i) => sum + distance(points[i], p), 0);

function along(points, walked) {
    for (let i = 1; i < points.length; i++) {
        const [a, b] = [points[i - 1], points[i]];
        const length = distance(a, b);
        if (walked <= length && length > 0) return [a[0] + (b[0] - a[0]) * walked / length, a[1] + (b[1] - a[1]) * walked / length];
        walked -= length;
    }
    return points.at(-1);
}

// --- Drawing ---

function buildBackground() {
    const size = snapshot.scene ? SCENE : map;
    const scale = Math.max(1, Math.floor(Math.min(canvas.width / size.width, canvas.height / size.height)));
    const spare = canvas.height - size.height * scale;
    view = {
        scale,
        x: Math.floor((canvas.width - size.width * scale) / 2),
        // The room that is left over in a scene is mostly sky. The map moves out from under the pins as far as there is room.
        y: Math.floor(snapshot.scene ? spare * 0.7 : Math.max(Math.min(0, spare / 2), (spare - pinsHeight * devicePixelRatio) / 2)),
    };

    stage.style.setProperty('--art-pixel', `${scale / devicePixelRatio}px`);
    // Long texts are smaller where an art pixel is large, but never smaller than one CSS pixel for each pixel of a letter.
    stage.style.setProperty('--text-pixel', `${Math.min(scale, Math.max(Math.ceil(devicePixelRatio), Math.round(scale / 2))) / devicePixelRatio}px`);

    nameWidths.clear();

    background = backgroundCanvas;
    background.width = canvas.width;
    background.height = canvas.height;
    const g = background.getContext('2d', { alpha: false });
    standing = [];
    if (snapshot.scene) {
        paintScene(g);
        if (!snapshot.isRestored) mute(g, art.mutedOf(snapshot.scene) ?? MUTED);
    } else {
        paintMap(g);
    }
    lastDrawn = null;
}

/** Keeps the muted background, over which the one that replaces it appears. */
function startFade() {
    mutedCanvas.width = background.width;
    mutedCanvas.height = background.height;
    mutedCanvas.getContext('2d', { alpha: false }).drawImage(background, 0, 0);
    fadingSince = performance.now();
}

function endFade() {
    if (!fadingSince) return;
    fadingSince = 0;
    mutedCanvas.width = mutedCanvas.height = 0; // Frees its memory.
}

/** Takes this much of the colour out of everything that is painted so far, and leaves it as light as it was. */
function mute(g, amount) {
    g.setTransform(1, 0, 0, 1, 0, 0);
    g.globalCompositeOperation = 'saturation'; // Safari has no canvas filters.
    g.globalAlpha = amount;
    rect(g, '#808080', 0, 0, canvas.width, canvas.height);
}

function applyView(g) {
    g.setTransform(view.scale, 0, 0, view.scale, view.x, view.y);
}

function rect(g, color, x, y, width, height) {
    g.fillStyle = color;
    g.fillRect(x, y, width, height);
}

const allPlaces = () => [...Object.values(map.places), map.elsewhere];

function roadsOf(map) {
    const roads = allPlaces().map(({ road, spots }) => {
        const ends = [map.trunk, ...spots.map(s => s[0])];
        const start = Math.min(...ends) - ROAD / 2;
        return [start, road + ROAD_TOP, Math.max(...ends) + ROAD / 2 - start, ROAD];
    });
    const heights = allPlaces().map(p => p.road);
    roads.push([map.trunk - ROAD / 2, Math.min(...heights) + ROAD_TOP, ROAD, Math.max(...heights) - Math.min(...heights) + ROAD]);
    return roads;
}

/** The ground between the roads and what they lead to. Heroes stand on it, and the road to elsewhere leaves the map. */
function yardsOf(map) {
    const yardOf = ({ road, spots }) => {
        const xs = spots.map(s => s[0]), top = spots[0][1] + FEET_ON_MAP - 9;
        return [Math.min(...xs) - 9, top, Math.max(...xs) - Math.min(...xs) + 18, road + ROAD_TOP + 1 - top];
    };
    const yards = allPlaces().map(yardOf);
    const { 'Village': village, 'Greenwood Forest': forest } = map.places;
    if (village) {
        const [, top] = yardOf(village);
        for (const [x, y] of map.homes) if (y - 3 < top) yards.push([x - 5, y - 3, 11, top + 5 - y]);
    }
    if (forest) yards.push([forest.x - 9, forest.y + 2, 18, yardOf(forest)[1] - forest.y]);
    const { road, spots } = map.elsewhere;
    yards.push([spots[0][0] > map.trunk ? map.trunk : map.trunk - 1000, road + ROAD_TOP, 1000, ROAD]);
    return yards;
}

/** The props that show where a location is. */
function landmarks() {
    const forest = map.places['Greenwood Forest'];
    const trees = snapshot.unlocked.includes('Greenwood Forest') ? '' : '_locked';
    return [
        ['house_red', ...map.homes[0]],
        ['house_blue', ...map.homes[1]],
        ['well', ...map.well],
        ['grove' + trees, forest.x - 34, forest.y + 8],
        ['grove' + trees, forest.x + 34, forest.y + 8],
        ['tree_a' + trees, forest.x + 27, forest.y + 17],
        ['sign', map.elsewhere.x, map.elsewhere.y + 18],
    ];
}

const placesToKeepClear = () => [
    ...allPlaces().flatMap(({ x, y, spots }) => [
        [x - 70, y - 48, 140, 72],
        ...spots.map(([spotX, spotY]) => [spotX - 18, spotY - 34, 36, 60]),
    ]),
    ...map.homes.map(([x, y]) => [x - 30, y - 56, 60, 58]),
];

function paintMap(g) {
    const roads = roadsOf(map);
    const props = landmarks();
    if (art.paintMap(g, view, { roads: [...roads, ...yardsOf(map)], river: map.river, landmarks: props, keepClear: placesToKeepClear() })) {
        standing = props.filter(([name]) => art.hasProp(name));
        return;
    }

    applyView(g);
    const left = -Math.ceil(view.x / view.scale / TILE), top = -Math.ceil(view.y / view.scale / TILE);
    const right = Math.ceil((canvas.width - view.x) / view.scale / TILE);
    const bottom = Math.ceil((canvas.height - view.y) / view.scale / TILE);
    for (let y = top; y < bottom; y++) {
        for (let x = left; x < right; x++) {
            rect(g, (x + y) & 1 ? '#4f8f4a' : '#55984f', x * TILE, y * TILE, TILE, TILE);
        }
    }

    for (const [x, y, width, height] of roads) rect(g, '#8a6f48', x - 1, y - 1, width + 2, height + 2);
    for (const road of roads) rect(g, '#b99b6b', ...road);

    const village = map.places['Village'], forest = map.places['Greenwood Forest'], sign = map.elsewhere;
    for (const [dx, dy] of [[-30, 0], [-8, -10], [14, 0]]) {
        rect(g, '#c98f5a', village.x + dx, village.y + dy, 18, 14);
        rect(g, '#9c3f35', village.x + dx - 2, village.y + dy - 8, 22, 8);
    }
    const unlocked = snapshot.unlocked.includes('Greenwood Forest');
    for (const [dx, dy] of [[-34, -6], [-20, 4], [-6, -8], [8, 4], [22, -6]]) {
        rect(g, '#6b4a2f', forest.x + dx + 5, forest.y + dy + 10, 4, 8);
        rect(g, unlocked ? '#1f5c36' : '#4a5650', forest.x + dx, forest.y + dy - 8, 14, 18);
    }
    rect(g, '#6b4a2f', sign.x - 2, sign.y, 4, 18);
    rect(g, '#d8c08c', sign.x - 12, sign.y - 6, 24, 10);
}

function paintScene(g) {
    if (art.paintScene(g, snapshot.scene, view, SCENE.width / 2, SCENE_HERO_Y + FEET_IN_SCENE)) return;
    if (!map.places[snapshot.scene]) {
        paintPlainScene(g, snapshot.scene, snapshot.region, view);
        return;
    }

    const forest = snapshot.scene === 'Greenwood Forest';
    // Sky and ground continue past the scene to fill whatever whole-number scaling leaves over.
    const horizon = view.y + 100 * view.scale;
    rect(g, forest ? '#5f8f8a' : '#8fc3dd', 0, 0, canvas.width, horizon);
    rect(g, forest ? '#35603a' : '#6fa55b', 0, horizon, canvas.width, canvas.height - horizon);
    applyView(g);
    for (let i = 0; i < 6; i++) {
        if (forest) {
            rect(g, '#4a3524', 22 + i * 54, 60, 10, 52);
            rect(g, '#1f5c36', 6 + i * 54, 18, 42, 48);
        } else if (i % 2 === 0) {
            rect(g, '#c98f5a', 24 + i * 50, 60, 56, 46);
            rect(g, '#9c3f35', 18 + i * 50, 40, 68, 20);
        }
    }
}

function drawHero(hero) {
    const { clip, step, prop, turned } = hero;
    const ground = hero.y + feet();
    if (turned) {
        ctx.save();
        ctx.transform(-1, 0, 0, 1, 2 * hero.x, 0);
    }
    const [propX, propY] = prop?.at ?? [0, 0];
    if (prop?.prop && art.hasProp(prop.prop)) art.drawProp(ctx, prop.prop, hero.x + propX, ground + propY);
    if (!prop?.back) drawOther(hero);
    if (clip) art.drawStep(ctx, clip, step, hero.x, ground);
    else drawPlaceholder(hero);
    if (turned) ctx.restore();
}

/** Draws the monster, person or thing beside a hero. */
function drawOther({ x, y, prop, other, isFighter }) {
    const [propX, propY] = prop?.at ?? [0, 0];
    if (other) art.drawStep(ctx, other.clip, other.step, isFighter ? SCENE.width / 2 : x + propX, y + feet() + propY);
}

function drawBar(hero) {
    if (hero.bar >= 0) {
        const top = hero.y - hero.lift - 5;
        rect(ctx, '#1b1f26', hero.x - 13, top, 26, 4);
        rect(ctx, '#ffd166', hero.x - 12, top + 1, hero.bar, 2);
    }
}

function drawPlaceholder(hero) {
    const size = heroSize();
    const part = (color, x, y, width, height) => {
        // Sizes are given for a 32-pixel hero and rounded, so that edges stay on whole art pixels.
        const px = n => Math.round(n * size / 32);
        rect(ctx, color, hero.x - size / 2 + px(x), hero.y - size / 2 + px(y), px(width), px(height));
    };
    part('#2a2f38', 8, 28, 16, 3);
    part(hero.color, 9, 16, 14, 12);
    part('#f0c9a0', 8, 3, 16, 14);
    part('#3b2a20', 8, 1, 16, 5);
}

function placeButtons(heroes) {
    const shown = new Map(heroes.map(h => [h.name, h]));
    // A finger needs about 48 pixels, even where the hero is drawn smaller.
    const drawn = heroSize() * view.scale / devicePixelRatio;
    const size = Math.max(48, drawn);
    const names = [];
    for (const button of stage.querySelectorAll('[data-world-hero]')) {
        const hero = shown.get(button.dataset.worldHero);
        // Heroes stand as close together on the map as they are wide, so wider buttons would cover each other.
        button.style.width = `${snapshot.scene ? size : drawn}px`;
        button.style.height = `${size}px`;
        place(button, hero);
        if (hero) placeName(button, hero, names);
    }
    for (const button of stage.querySelectorAll('[data-world-place]')) {
        const spot = map.places[button.dataset.worldPlace];
        if (spot) coverPlace(button, spot, button.dataset.worldPlace === 'Village' ? Math.max(...map.homes.map(home => home[1])) + 2 - spot.y : PLACE_BOTTOM);
        else place(button, map.elsewhere);
    }
    const ratio = view.scale / devicePixelRatio;
    const toScreen = (left, top, width, height) => ({ left: view.x / devicePixelRatio + left * ratio, top: view.y / devicePixelRatio + top * ratio, width: width * ratio, height: height * ratio });
    const bodies = heroes.map(hero => ({ hero: hero.name, x: toScreen(hero.x, 0, 0, 0).left, ...toScreen(hero.x - 14, hero.y - hero.lift, 28, hero.lift + feet()) }));
    const faces = heroes.filter(hero => hero.isFighter && hero.other).map(({ other: { clip } }) => toScreen(SCENE.width / 2 - 34, SCENE_HERO_Y + FEET_IN_SCENE - clip.height, 68, 60));
    notices.place(ratio, bodies, faces);
}

/**
 * Puts the button of a place over what is drawn there, with its name just above that. It ends where the heroes stand,
 * whose own buttons would cover it.
 */
function coverPlace(button, { x, y, spots }, bottom) {
    const toScreen = value => (view.y + value * view.scale) / devicePixelRatio;
    const top = Math.max(2, toScreen(y + bottom - PLACE_BOTTOM - PLACE_TOP) - button.firstElementChild.offsetHeight);
    const height = toScreen(Math.min(y + bottom, spots[0][1] - HERO_ON_MAP / 2)) - top;
    button.style.height = `${height}px`;
    button.style.visibility = 'visible';
    button.style.transform = `translate(${(view.x + x * view.scale) / devicePixelRatio}px, ${top}px) translate(-50%, 0)`;
}

function place(button, point) {
    button.style.visibility = point ? 'visible' : 'hidden';
    if (!point) return;
    const x = (view.x + point.x * view.scale) / devicePixelRatio;
    const y = (view.y + point.y * view.scale) / devicePixelRatio;
    button.style.transform = `translate(${x}px, ${y}px) translate(-50%, -50%)`;
}

/** Raises a name that would cover another one, and keeps it inside the screen. */
function placeName(button, hero, names) {
    // The name goes above the progress bar, which ends 5 art pixels above the hero.
    const height = (hero.lift + 6) * view.scale / devicePixelRatio;
    button.style.setProperty('--name-height', `${height}px`);
    const label = button.querySelector('.world-name');
    const text = label.textContent; // The player can change it.
    if (!nameWidths.has(text)) nameWidths.set(text, label.offsetWidth);
    const width = nameWidths.get(text), line = label.offsetHeight;
    const centre = (view.x + hero.x * view.scale) / devicePixelRatio;
    const left = Math.max(2, Math.min(stage.clientWidth - width - 2, centre - width / 2));
    let lift = 0;
    const bottom = (view.y + hero.y * view.scale) / devicePixelRatio - height;
    while (names.some(n => Math.abs(n.bottom - bottom + lift) < line && left < n.right + 4 && n.left < left + width + 4)) lift++;
    names.push({ left, right: left + width, bottom: bottom - lift });
    label.style.setProperty('--name-lift', `${lift}px`);
    label.style.setProperty('--name-shift', `${left + width / 2 - centre}px`);
}

// --- Keyboard shortcuts ---

function pressKey(event) {
    if (event.ctrlKey || event.altKey || event.metaKey || event.repeat || drag) return;
    if (!['1', '2', '3', '?', '/', 'Escape'].includes(event.key) || event.target.closest?.('input, textarea, select')) return;
    event.preventDefault();
    dotnet.invokeMethodAsync('PressKey', event.key);
}

// --- Dragging a quest, cadence, recipe or magic onto a hero or a stat, by mouse, pen or touch ---

function beginDrag(event) {
    const card = event.target.closest('[data-world-pick]');
    if (!card || event.button !== 0 || drag) return;
    if (event.pointerType === 'touch' && !event.target.closest('[data-world-grip]')) return;
    drag = { id: event.pointerId, key: card.dataset.worldPick, x: event.clientX, y: event.clientY, label: null, target: null };
}

function moveDrag(event) {
    if (!drag || event.pointerId !== drag.id) return;
    if (!drag.label) {
        if (Math.hypot(event.clientX - drag.x, event.clientY - drag.y) < 8) return;
        drag.label = document.createElement('div');
        drag.label.textContent = drag.key.split(':').slice(2).join(':');
        drag.label.style.cssText = 'position:fixed;left:0;top:0;z-index:3000;pointer-events:none;padding:4px 8px;border-radius:6px;background:#ffd166;color:#222';
        document.body.append(drag.label);
        dotnet.invokeMethodAsync('PickUp', drag.key);
    }
    drag.label.style.transform = `translate(${event.clientX + 12}px, ${event.clientY - 32}px)`;
    setTarget(document.elementFromPoint(event.clientX, event.clientY)?.closest('[data-world-hero], [data-world-stat]') ?? null);
}

function endDrag(event) {
    if (!drag || event.pointerId !== drag.id) return;
    const { key, label, target } = drag;
    finishDrag();
    if (!label) return; // It never moved, so it is a tap and the click handles it.
    const swallow = e => { e.preventDefault(); e.stopPropagation(); };
    document.addEventListener('click', swallow, { capture: true, once: true });
    setTimeout(() => document.removeEventListener('click', swallow, { capture: true }), 0);
    if (target) dotnet.invokeMethodAsync('Drop', key, target.dataset.worldHero ?? null, target.dataset.worldStat ?? null);
    else dotnet.invokeMethodAsync('PickUp', null);
}

function cancelDrag(event) {
    if (!drag || event.pointerId !== drag.id) return;
    if (drag.label) dotnet.invokeMethodAsync('PickUp', null);
    finishDrag();
}

function finishDrag() {
    if (!drag) return;
    setTarget(null);
    drag.label?.remove();
    drag = null;
}

function setTarget(element) {
    if (drag.target === element) return;
    // An attribute, because Blazor may rewrite the class of an element while something is dragged over it.
    drag.target?.removeAttribute('data-world-target');
    element?.setAttribute('data-world-target', '');
    drag.target = element;
}
