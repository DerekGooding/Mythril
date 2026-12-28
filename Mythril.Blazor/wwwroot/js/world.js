// Draws the map and the location scenes of the world. WorldScreen.razor.cs sends a snapshot when a task changes
// and about once a second, and this module animates in between. world-art.js draws the art, and anything that has none is
// a placeholder shape here.

import * as art from './world-art.js';
import * as sound from './sound.js';
import * as notices from './notices.js';
import * as camera from './world-camera.js';
import { along, lastShared, lengthOf, load as loadPlaces, placeOf, route } from './world-map.js';
import { paintWorld, propsOf } from './world-ground.js';
import { paintMist } from './world-mist.js';
import * as markers from './world-markers.js';
import { paintPlainScene } from './world-plain.js';

const FRAME_MS = 1000 / 30;
const IDLE_FRAME_MS = 100; // Heroes who only breathe need fewer frames.

const SCENE = { width: 320, height: 180 };
const PANEL_MIN_WIDTH = 300; // CSS pixels, when the panel is beside the scene.

// How large an art pixel of the map is: two CSS pixels, or more on a large screen, but there is always room for one place
// with its heroes. Above the panels of a phone the map is a strip of this height.
const MAP_PIXEL = 2;
const ONE_PLACE = { width: 180, height: 130 };
const LARGE_VIEW = { width: 560, height: 300 };
const STRIP_HEIGHT = 200;
const AROUND_LAND = 110; // How much of the world is painted past the known land. After that the mist has only one colour.
const LAND_EDGE = 20; // How much of the edge of the known land the overview can do without, because there is only mist.
const NOTHING = { left: 0, top: 0, width: 0, height: 0 }; // The painted area before there is one.
const PAINT_MS = 6; // How much of a frame may go into painting the map again.
const DISCOVERY_MS = 3500; // How long the map looks at a place that has just opened.
const MOST_DISCOVERIES = 3; // More at once come from another save.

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
const DEFEAT_SECONDS = 2; // How long before the end of a hunt the monster falls.
const ART_TIMEOUT_MS = 3000; // How long the screen stays empty before the shapes stand in for art that is still loading.
const MUTED = 0.4; // How much colour a place lacks until its story is done, from 0 to 1, unless the manifest says otherwise.
const DRAG_START = 8; // CSS pixels that a finger or a mouse may move during a tap.
const FOCUS_AFTER_TOUCH_MS = 700; // A tap moves the focus as well, a little later.
const FADE_MS = 2500; // How long its colour takes to come back.
const CATCH_UP = 2.5; // How much faster a hero walks after waiting for the others.

const BEYOND = '#2e2b42'; // The colour of the map until its art is there, and past what is painted.
const IN_VIEW = 24; // How far inside the edges a hero must be, in CSS pixels, not to need a marker.
const FACE = 40; // How far apart the faces of heroes are in the overview, in CSS pixels.
const PLACE_WIDTH = 110; // Of the button over a place, in art pixels.

let root, stage, canvas, ctx, dotnet, resizer, listeners;
let snapshot = null;
let receivedAt = 0;
let view = null;
const backgroundCanvas = document.createElement('canvas'); // Reused, because phones limit the memory of all canvases together.
let background = null; // That canvas, or null when it has to be painted again.
let worldCanvas = document.createElement('canvas'); // The map, with one pixel for each art pixel.
let spareCanvas = document.createElement('canvas'); // The next one while it is painted, the one before while mist lifts, and empty otherwise.
let world = null; // The area of the map that is painted there, or null when it has to be painted again.
let before = null; // The area of the one before, while mist lifts.
let painting = null; // The steps in which the next one is painted.
let land = null; // The edges of the known land.
let known = ''; // The places on it, as one text.
const mutedCanvas = document.createElement('canvas'); // A copy of the muted background while its colour comes back, and empty otherwise.
let fadingSince = 0;
let discoveries = []; // Places that have opened, but that the map still has to show.
let discoveryTimer = 0;
let coveredHeight = 0; // Of what lies over the lower part of the map, in CSS pixels.
let standing = []; // The landmarks of the map, which a hero can walk behind.
let isReady = false;
let moving = []; // The things on the map that are animated.
let allPlaces = []; // Their names.
let chosen = null; // The hero whom the map follows.
let hasPanel = false;
let isFar = false; // Whether the map shows the whole known world at once.
let trips = new Map(); // How far along their way the walking heroes are shown, by name.
let nameSizes = new Map(); // Of the names of heroes, by their text, and the heights of those of places.
let steppedAt = 0;
let shownAt = 0; // When the camera last moved.
let lastDrawn = null;
let timer = 0;
let frame = 0;
let drag = null;
let pan = null; // A finger or mouse that is on the map, and what was in the middle when it began to pull.
let touchedAt = -Infinity;

const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');

export function start(element, callback, places) {
    sound.start();
    loadPlaces(places);
    allPlaces = Object.keys(places);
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
    root.addEventListener('click', tapMap, { ...options, capture: true });
    stage.addEventListener('focusin', showFocused, options);

    notices.start(stage, () => {
        nameSizes.clear(); // The font may have changed them.
        markers.forget();
        lastDrawn = null; // What is new has no place yet.
        wake();
    });

    resizer = new ResizeObserver(resize);
    resizer.observe(root);
    resizer.observe(stage);

    const show = () => {
        isReady = true;
        background = world = painting = null;
        lastDrawn = null;
        wake();
    };
    art.load().then(show);
    setTimeout(() => isReady || show(), ART_TIMEOUT_MS);
}

export function update(next) {
    const isSamePlace = snapshot?.scene === next.scene;
    const isOutdated = !isSamePlace || snapshot.isRestored !== next.isRestored;
    const colourReturns = isSamePlace && !snapshot.isRestored && next.isRestored;
    if (snapshot) discover(next.unlocked.filter(name => !snapshot.unlocked.includes(name)), next.unlocked);
    snapshot = next;
    receivedAt = performance.now();
    sound.setPlace({ ...next, isBoss: !!next.scene && workersAt(next).some(fights) });
    notices.prepare(next.heroes.flatMap(hero => hero.task?.rewards ?? []));
    if (!isSamePlace) endFade();
    if (colourReturns && background && !reducedMotion.matches) startFade();
    // On a phone, stories and pins lie over the lower part of the map, from one side to the other.
    const notes = stage.querySelector('.world-notices');
    const isWide = [...notes.children].some(note => note.offsetWidth > stage.clientWidth * 0.6);
    const height = isWide ? notes.offsetHeight : 0;
    if (isOutdated || height !== coveredHeight) background = null;
    coveredHeight = height;
    chosen ??= next.heroes[0].name;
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
    pan = null;
    endFade();
    endDiscoveries();
    snapshot = background = world = chosen = null;
    camera.follow();
    camera.jump();
}

// --- Frames ---

function resize() {
    // The style sheet gives the scene or map exactly this much room, and the panel gets the rest.
    const scaleBelow = Math.max(1, Math.floor(root.clientWidth * devicePixelRatio / SCENE.width));
    const scaleBeside = Math.max(1, Math.floor(Math.min(
        (root.clientWidth - PANEL_MIN_WIDTH) * devicePixelRatio / SCENE.width,
        stage.clientHeight * devicePixelRatio / SCENE.height)));
    root.style.setProperty('--scene-height', `${SCENE.height * scaleBelow / devicePixelRatio}px`);
    root.style.setProperty('--map-height', `${STRIP_HEIGHT * scaleBelow / devicePixelRatio}px`);
    root.style.setProperty('--scene-width', `${SCENE.width * scaleBeside / devicePixelRatio}px`);

    // Work in whole device pixels, so that every art pixel covers the same number of them.
    canvas.width = Math.max(1, Math.round(stage.clientWidth * devicePixelRatio));
    canvas.height = Math.max(1, Math.round(stage.clientHeight * devicePixelRatio));
    if (!isReady) {
        ctx.fillStyle = BEYOND;
        ctx.fillRect(0, 0, canvas.width, canvas.height);
    }
    // What is left of the map beside or above a panel shows the chosen hero.
    if (root.classList.contains('world-with-panel') !== hasPanel) {
        hasPanel = !hasPanel;
        isFar = false;
        camera.setSlack(hasPanel);
        if (hasPanel) camera.follow(); // The end of a discovery is the same.
    }
    camera.jump();
    nameSizes.clear();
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
    if (!snapshot.scene) {
        if (!discoveryTimer) showDiscovery();
        buildWorld();
    }
    if (!background) buildBackground();

    const seconds = reducedMotion.matches ? 0 : (performance.now() - receivedAt) / 1000;
    const heroes = snapshot.scene ? sceneHeroes(seconds) : mapHeroes(seconds);
    const drawn = !snapshot.scene && isFar ? [] : heroes; // The overview shows only their faces.
    for (const hero of heroes) {
        dress(hero, seconds);
        if (snapshot.scene && hero.prop && hero.clip) sound.work(hero.name, hero.clip.name, art.frameOf(hero.clip, hero.step), hero.prop.monster && hero.other?.clip.name);
    }
    const colour = fadingSince ? (performance.now() - fadingSince) / FADE_MS : 1;
    if (colour >= 1 || reducedMotion.matches) endFade();
    const isPanning = !snapshot.scene && moveCamera(heroes);
    const things = snapshot.scene ? [] : moving.map(thing => ({ ...thing, step: art.stepAt(thing.clip, reducedMotion.matches ? 0 : performance.now() / 1000 + thing.x) }));
    const key = `${view.x},${view.y},${things.map(t => t.step)}|` + heroes.map(h => `${h.x},${h.y},${h.turned},${h.bar},${h.clip?.name},${h.step},${h.other?.clip.name},${h.other?.step}`).join('|') + (fadingSince ? colour : '');
    if (key !== lastDrawn) {
        lastDrawn = key;
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        if (snapshot.scene) ctx.drawImage(background, 0, 0);
        else drawWorld(colour);
        if (snapshot.scene && fadingSince) {
            ctx.globalAlpha = 1 - colour;
            ctx.drawImage(mutedCanvas, 0, 0);
            ctx.globalAlpha = 1;
        }
        applyView(ctx);
        ctx.imageSmoothingEnabled = false;
        // What stands nearest to the viewer goes on top.
        const shapes = [
            ...things.map(({ clip, step, x, y }) => ({ ground: y, paint: () => art.drawStep(ctx, clip, step, x, y) })),
            ...drawn.map(hero => ({ ground: hero.y + feet(), paint: () => drawHero(hero) })),
            ...heroes.filter(hero => hero.isFighter).map(hero => ({ ground: hero.y + feet() - 1, paint: () => drawOther(hero) })),
            ...(snapshot.scene ? [] : standing).map(({ name, x, y }) => ({ ground: y, paint: () => art.drawProp(ctx, name, x, y) })),
        ];
        for (const shape of shapes.sort((a, b) => a.ground - b.ground)) shape.paint();
        for (const hero of drawn) drawBar(hero);
        placeButtons(heroes);
    }
    return fadingSince || isPanning || painting || heroes.some(h => h.moving) ? FRAME_MS : heroes.some(h => h.clip) ? IDLE_FRAME_MS : 0;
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
        const [x, ground] = trip ? trip.at : placeOf(hero.location).spots[index];
        // The progress bar of a hero who stands still can wait for the next snapshot.
        // The task can be over before a hero has caught up with it.
        const moving = !!trip && (trip.walked < trip.goal || (!!task && isRunning(task, seconds)));
        return { ...hero, x: Math.round(x), y: Math.round(ground) - FEET_ON_MAP, bar: barOf(task, seconds), moving, facing: moving ? facingOf(trip) : null };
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
                trip = { id, place: task.to, points, length: lengthOf(points), walked: 0 };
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

    // Whoever is on the road goes before those who still have to step onto it, and then the first in line goes first:
    // the one who is nearer to where their ways part. Heroes with no way in common don't wait for each other.
    const progress = trip => trip.walked || trip.goal;
    const shared = (a, b) => a === b ? null : lastShared(a.points, b.points);
    const inOrder = [...trips.values()].sort((a, b) => {
        const last = shared(a, b);
        return (b.walked > 0) - (a.walked > 0) || (last ? last[0] - progress(a) - (last[1] - progress(b)) : 0);
    });
    inOrder.forEach((trip, i) => {
        const others = inOrder.slice(0, i).filter(o => shared(o, trip));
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

// --- The camera ---

/** The names of the places on the map. A save can have a hero in one that isn't open. */
function knownPlaces() {
    const names = new Set([...snapshot.unlocked, ...snapshot.heroes.flatMap(h => [h.location, h.task?.from, h.task?.to])]);
    return allPlaces.filter(name => names.has(name) && !discoveries.includes(name));
}

/** Remembers which places have just opened. The mist stays over them until the player sees it lift. */
function discover(opened, unlocked) {
    discoveries = discoveries.filter(name => unlocked.includes(name));
    if (opened.length <= MOST_DISCOVERIES) discoveries.push(...opened.filter(name => allPlaces.includes(name)));
}

/** Looks at the next place that has opened, and at the hero again after the last one. */
function showDiscovery() {
    if (!discoveries.length || !isReady || snapshot.scene || hasPanel) return;
    const name = discoveries.shift();
    camera.lookAt(...placeOf(name).at);
    discoveryTimer = setTimeout(() => {
        discoveryTimer = 0;
        camera.follow();
        lastDrawn = null;
        wake();
    }, DISCOVERY_MS);
}

/** The player looks at something else. */
function endDiscoveries() {
    clearTimeout(discoveryTimer);
    discoveryTimer = 0;
    discoveries = [];
}

/** Paints the map again when the known places have changed, a little in each frame. The old one stays until it is done. */
function buildWorld() {
    const names = knownPlaces();
    const next = names.map(name => name + (snapshot.restored?.includes(name) ? '' : '*')).join();
    if (!world || known !== next) {
        known = next;
        land = camera.setLand(names);
        background = null; // The view of all of it changes.
        if (fadingSince) endFade(); // It uses the same canvas.
        painting = paintLand(names);
        world ??= NOTHING;
    }
    if (!painting) return;
    const start = performance.now();
    while (!painting.next().done) {
        if (world !== NOTHING && !reducedMotion.matches && performance.now() - start > PAINT_MS) return;
    }
    painting = null;
}

function* paintLand(names) {
    const { left, top, right, bottom } = land;
    const area = { left: Math.floor(left) - AROUND_LAND, top: Math.floor(top) - AROUND_LAND };
    area.width = Math.ceil(right) + AROUND_LAND - area.left;
    area.height = Math.ceil(bottom) + AROUND_LAND - area.top;
    const props = propsOf(names, snapshot.restored ?? []);
    yield* paintWorld(spareCanvas, area, names, props);
    yield* paintMist(spareCanvas.getContext('2d'), area, names);

    [worldCanvas, spareCanvas] = [spareCanvas, worldCanvas];
    before = world;
    world = area;
    standing = props.filter(p => art.hasProp(p.name));
    moving = props.filter(p => !art.hasProp(p.name)).map(p => ({ ...p, clip: art.clip(p.name, 'idle') })).filter(p => p.clip);
    lastDrawn = null;
    fadingSince = performance.now();
    if (before === NOTHING || reducedMotion.matches) endFade();
}

/** Moves the view towards what it follows, in whole pixels of the screen, and returns whether it has further to go. */
function moveCamera(heroes) {
    const now = performance.now();
    const seconds = Math.min(0.1, (now - shownAt) / 1000);
    shownAt = now;
    const isPanning = camera.move(heroes.find(h => h.name === chosen) ?? heroes[0], knownPlaces(), reducedMotion.matches ? Infinity : seconds);
    const { x, y } = isFar ? { x: (land.left + land.right) / 2, y: (land.top + land.bottom) / 2 } : camera.middle();
    view.x = Math.round(canvas.width / 2 - x * view.scale);
    view.y = Math.round((canvas.height - view.covered) / 2 - y * view.scale);
    return isPanning;
}

function drawWorld(colour) {
    rect(ctx, BEYOND, 0, 0, canvas.width, canvas.height);
    if (fadingSince) {
        drawLand(spareCanvas, before);
        ctx.globalAlpha = colour;
    }
    drawLand(worldCanvas, world);
    ctx.globalAlpha = 1;
}

function drawLand(picture, { left, top }) {
    applyView(ctx);
    ctx.imageSmoothingEnabled = isFar; // There, an art pixel doesn't cover whole pixels of the screen.
    ctx.imageSmoothingQuality = 'high';
    ctx.drawImage(picture, left, top);
    ctx.setTransform(1, 0, 0, 1, 0, 0);
}

/** Taps on heroes and on the button of the overview. */
function tapMap(event) {
    if (event.target.closest('[data-world-overview]')) {
        endDiscoveries();
        setFar(!isFar);
        return;
    }
    const button = event.target.closest('[data-world-hero]');
    if (!button) return;
    // A tap on the marker of a hero, or on their face in the overview, goes to them. The next one opens their panel.
    if (isFar || button.dataset.away) event.stopPropagation();
    setFar(false);
    lookAtHero(button.dataset.worldHero);
}

function setFar(value) {
    if (isFar === value) return;
    isFar = value;
    background = null;
    camera.jump();
    wake();
}

function lookAtHero(name) {
    chosen = name;
    endDiscoveries();
    camera.follow();
    wake();
}

/** Brings what the keyboard or a screen reader reaches into view. */
function showFocused({ target }) {
    if (snapshot.scene || isFar || performance.now() - touchedAt < FOCUS_AFTER_TOUCH_MS) return;
    const { worldPlace, worldHero } = target.dataset;
    if (worldHero) lookAtHero(worldHero);
    if (!worldPlace) return;
    endDiscoveries();
    camera.lookAt(...placeOf(worldPlace).at);
    wake();
}

// Dragging the map. A drag can start on a place or a hero, which a finger can hardly avoid.

function beginPan(event) {
    if (pan || snapshot?.scene || isFar || event.button !== 0 || !event.target.closest('.world-stage > canvas, .world-stage .world-hotspot')) return;
    pan = { id: event.pointerId, x: event.clientX, y: event.clientY, from: null };
}

function movePan(event) {
    if (event.pointerId !== pan?.id || !view) return;
    const [right, down] = [event.clientX - pan.x, event.clientY - pan.y];
    if (!pan.from && Math.hypot(right, down) < DRAG_START) return;
    endDiscoveries();
    pan.from ??= camera.middle();
    camera.drag(pan.from, right * devicePixelRatio / view.scale, down * devicePixelRatio / view.scale);
    wake();
}

function endPan(event) {
    if (event.pointerId !== pan?.id) return;
    if (pan.from && event.type === 'pointerup') swallowClick();
    pan = null;
}

// --- Drawing ---

function buildBackground() {
    view = snapshot.scene ? viewOfScene() : viewOfMap();
    const { scale } = view;
    stage.toggleAttribute('data-far', !snapshot.scene && isFar);
    markers.forget();

    stage.style.setProperty('--art-pixel', `${scale / devicePixelRatio}px`);
    // Long texts are smaller where an art pixel is large, but never smaller than one CSS pixel for each pixel of a letter.
    stage.style.setProperty('--text-pixel', `${Math.min(Math.max(1, Math.ceil(scale)), Math.max(Math.ceil(devicePixelRatio), Math.round(scale / 2))) / devicePixelRatio}px`);

    nameSizes.clear();

    lastDrawn = null;
    background = backgroundCanvas;
    if (!snapshot.scene) return;
    background.width = canvas.width;
    background.height = canvas.height;
    const g = background.getContext('2d', { alpha: false });
    paintScene(g);
    if (!snapshot.isRestored) mute(g, art.mutedOf(snapshot.scene) ?? MUTED);
}

function viewOfScene() {
    const scale = Math.max(1, Math.floor(Math.min(canvas.width / SCENE.width, canvas.height / SCENE.height)));
    // The room that is left over is mostly sky.
    return { scale, x: Math.floor((canvas.width - SCENE.width * scale) / 2), y: Math.floor((canvas.height - SCENE.height * scale) * 0.7) };
}

/** The camera decides where the view of the map is. */
function viewOfMap() {
    const fits = ({ width, height }) => Math.floor(Math.min(canvas.width / width, canvas.height / height));
    let scale = Math.max(1, Math.min(Math.max(Math.round(MAP_PIXEL * devicePixelRatio), fits(LARGE_VIEW)), fits(ONE_PLACE)));
    const covered = Math.min(coveredHeight * devicePixelRatio, canvas.height / 2);
    const whole = Math.min(canvas.width / (land.right - land.left - LAND_EDGE * 2), (canvas.height - covered) / (land.bottom - land.top - LAND_EDGE * 2));
    if (whole >= scale) isFar = false;
    const button = stage.querySelector('[data-world-overview]');
    if (button) {
        button.hidden = whole >= scale;
        button.setAttribute('aria-pressed', isFar);
    }
    if (isFar) scale = whole;
    camera.setSize(canvas.width / scale, (canvas.height - covered) / scale);
    return { scale, covered, x: 0, y: 0 };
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
    if (!painting) spareCanvas.width = spareCanvas.height = 0;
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

function paintScene(g) {
    if (art.paintScene(g, snapshot.scene, view, SCENE.width / 2, SCENE_HERO_Y + FEET_IN_SCENE)) return;
    if (!['Village', 'Greenwood Forest'].includes(snapshot.scene)) {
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
    const ratio = view.scale / devicePixelRatio;
    const toScreen = (left, top, width = 0, height = 0) => ({ left: view.x / devicePixelRatio + left * ratio, top: view.y / devicePixelRatio + top * ratio, width: width * ratio, height: height * ratio });
    const bodyOf = hero => ({ hero: hero.name, x: toScreen(hero.x, 0).left, ...toScreen(hero.x - 14, hero.y - hero.lift, 28, hero.lift + feet()) });
    const buttons = new Map([...stage.querySelectorAll('[data-world-hero]')].map(button => [button.dataset.worldHero, button]));
    const area = { width: stage.clientWidth, height: stage.clientHeight - (view.covered ?? 0) / devicePixelRatio };
    const isInView = ({ x, y }) => {
        const { left, top } = toScreen(x, y);
        return left > IN_VIEW && left < area.width - IN_VIEW && top > IN_VIEW && top < area.height - IN_VIEW;
    };
    const isMap = !snapshot.scene;
    const away = isMap && !isFar ? heroes.filter(hero => !isInView(hero)) : [];
    const near = heroes.filter(hero => !away.includes(hero));
    // Read before anything moves, so that the browser has to lay out the page only once.
    const from = stage.getBoundingClientRect();
    const notes = away.length && !hasPanel ? [...stage.querySelectorAll('.world-notices > *, [data-world-overview]')].map(note => {
        const box = note.getBoundingClientRect();
        return { left: box.left - from.left, top: box.top - from.top, width: box.width, height: box.height };
    }) : [];

    for (const [name, button] of buttons) if (!heroes.some(hero => hero.name === name)) place(button, null);
    const names = [];
    if (isMap && isFar) placeFaces(near, buttons, toScreen);
    else for (const hero of near) placeHero(buttons.get(hero.name), hero, names, area.width);

    const labels = [], corner = toScreen(0, 0);
    const places = stage.querySelector('.world-places');
    if (places) places.style.transform = `translate(${corner.left}px, ${corner.top}px)`;
    for (const button of stage.querySelectorAll('[data-world-place]')) {
        const name = button.dataset.worldPlace;
        if (discoveries.includes(name)) place(button, null);
        else labels.push(coverPlace(button, placeOf(name), ratio, corner, area.width));
    }

    const bodies = near.map(bodyOf);
    // The panel has a button for every hero, so nobody needs a marker beside it.
    if (hasPanel) for (const hero of away) place(buttons.get(hero.name), null);
    else {
        const taken = [...notes, ...labels, ...bodies, ...names.map(n => ({ left: n.left, top: n.bottom - n.line, width: n.right - n.left, height: n.line }))];
        for (const hero of away) {
            const { left: x, top: y } = toScreen(hero.x, hero.y);
            const box = markers.place(buttons.get(hero.name), hero, { x, y }, area, taken);
            taken.push(box);
            bodies.push({ hero: hero.name, x: box.left + box.width / 2, ...box });
        }
    }
    const faces = heroes.filter(hero => hero.isFighter && hero.other).map(({ other: { clip } }) => toScreen(SCENE.width / 2 - 34, SCENE_HERO_Y + FEET_IN_SCENE - clip.height, 68, 60));
    notices.place(ratio, bodies, faces);
}

function placeHero(button, hero, names, stageWidth) {
    if (!button) return;
    markers.remove(button);
    // A finger needs about 48 pixels, even where the hero is drawn smaller.
    const drawn = heroSize() * view.scale / devicePixelRatio;
    const size = Math.max(48, drawn);
    // Heroes stand as close together on the map as they are wide, so wider buttons would cover each other.
    button.style.width = `${snapshot.scene ? size : drawn}px`;
    button.style.height = `${size}px`;
    place(button, hero);
    placeName(button, hero, names, stageWidth);
}

/** Puts the faces of the heroes over the overview, side by side where they would cover each other. */
function placeFaces(heroes, buttons, toScreen) {
    const faces = heroes.map(hero => ({ hero, ...toScreen(hero.x, hero.y) })).sort((a, b) => a.left - b.left);
    for (let round = 0; round < 4; round++) {
        faces.forEach((a, i) => {
            for (const b of faces.slice(i + 1)) {
                const missing = FACE - (b.left - a.left);
                if (missing <= 0 || Math.abs(a.top - b.top) >= FACE) continue;
                a.left -= missing / 2;
                b.left += missing / 2;
            }
        });
    }
    for (const { hero, left, top } of faces) {
        const button = buttons.get(hero.name);
        if (!button) continue;
        markers.remove(button);
        markers.paintFace(button, hero);
        button.style.width = button.style.height = `${FACE}px`;
        button.style.visibility = 'visible';
        button.style.transform = `translate(${Math.round(left)}px, ${Math.round(top)}px) translate(-50%, -50%)`;
    }
}

/**
 * Puts the button of a place over what is drawn there, with its name at the top. It ends where the heroes stand, whose
 * own buttons would cover it. Returns the rectangle of the name on the screen.
 * @param corner Where the corner of the world is on the screen, from which all places are measured.
 */
function coverPlace(button, { label: [x, y], spots }, ratio, corner, stageWidth) {
    const name = button.firstElementChild;
    if (!nameSizes.has(name)) nameSizes.set(name, [name.offsetWidth, name.offsetHeight]);
    const [width, height] = nameSizes.get(name);
    const top = y * ratio - height;
    const shown = isFar ? Math.max(width / 2 + 2 - corner.left, Math.min(stageWidth - width / 2 - 2 - corner.left, x * ratio)) : x * ratio;
    button.style.width = `${PLACE_WIDTH * ratio}px`;
    button.style.height = `${(spots[0][1] - FEET_ON_MAP - HERO_ON_MAP / 2) * ratio - top}px`;
    button.style.visibility = 'visible';
    button.style.transform = `translate(${shown}px, ${top}px) translate(-50%, 0)`;
    return { left: corner.left + shown - width / 2, top: corner.top + top, width, height };
}

function place(button, point) {
    button.style.visibility = point ? 'visible' : 'hidden';
    if (!point) return;
    const x = (view.x + point.x * view.scale) / devicePixelRatio;
    const y = (view.y + point.y * view.scale) / devicePixelRatio;
    button.style.transform = `translate(${x}px, ${y}px) translate(-50%, -50%)`;
}

/** Raises a name that would cover another one, and keeps it inside the screen. */
function placeName(button, hero, names, stageWidth) {
    // The name goes above the progress bar, which ends 5 art pixels above the hero.
    const height = (hero.lift + 6) * view.scale / devicePixelRatio;
    button.style.setProperty('--name-height', `${height}px`);
    const label = button.querySelector('.world-name');
    const text = label.textContent; // The player can change it.
    if (!nameSizes.has(text)) nameSizes.set(text, [label.offsetWidth, label.offsetHeight]);
    const [width, line] = nameSizes.get(text);
    const centre = (view.x + hero.x * view.scale) / devicePixelRatio;
    const left = Math.max(2, Math.min(stageWidth - width - 2, centre - width / 2));
    let lift = 0;
    const bottom = (view.y + hero.y * view.scale) / devicePixelRatio - height;
    while (names.some(n => Math.abs(n.bottom - bottom + lift) < line && left < n.right + 4 && n.left < left + width + 4)) lift++;
    names.push({ left, right: left + width, bottom: bottom - lift, line });
    label.style.setProperty('--name-lift', `${lift}px`);
    label.style.setProperty('--name-shift', `${left + width / 2 - centre}px`);
}

// --- Keyboard shortcuts ---

function pressKey(event) {
    if (event.key === 'Escape' && isFar && !snapshot?.scene) {
        setFar(false);
        return;
    }
    if (event.ctrlKey || event.altKey || event.metaKey || event.repeat || drag) return;
    if (!['1', '2', '3', '?', '/', 'Escape'].includes(event.key) || event.target.closest?.('input, textarea, select')) return;
    event.preventDefault();
    dotnet.invokeMethodAsync('PressKey', event.key);
}

// --- Dragging a quest, cadence, recipe or magic onto a hero or a stat, by mouse, pen or touch ---

function beginDrag(event) {
    touchedAt = performance.now();
    beginPan(event);
    const card = event.target.closest('[data-world-pick]');
    if (!card || event.button !== 0 || drag) return;
    if (event.pointerType === 'touch' && !event.target.closest('[data-world-grip]')) return;
    drag = { id: event.pointerId, key: card.dataset.worldPick, x: event.clientX, y: event.clientY, label: null, target: null };
}

function moveDrag(event) {
    movePan(event);
    if (!drag || event.pointerId !== drag.id) return;
    if (!drag.label) {
        if (Math.hypot(event.clientX - drag.x, event.clientY - drag.y) < DRAG_START) return;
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
    touchedAt = performance.now();
    endPan(event);
    if (!drag || event.pointerId !== drag.id) return;
    const { key, label, target } = drag;
    finishDrag();
    if (!label) return; // It never moved, so it is a tap and the click handles it.
    swallowClick();
    if (target) dotnet.invokeMethodAsync('Drop', key, target.dataset.worldHero ?? null, target.dataset.worldStat ?? null);
    else dotnet.invokeMethodAsync('PickUp', null);
}

/** The end of a drag is no tap on what lies below. */
function swallowClick() {
    const swallow = e => { e.preventDefault(); e.stopPropagation(); };
    document.addEventListener('click', swallow, { capture: true, once: true });
    setTimeout(() => document.removeEventListener('click', swallow, { capture: true }), 0);
}

function cancelDrag(event) {
    endPan(event);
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
