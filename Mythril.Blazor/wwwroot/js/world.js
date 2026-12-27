// Draws the map and location scenes of the world prototype. WorldScreen.razor.cs sends a snapshot when a task changes
// and about once a second, and this module animates in between. All art is placeholder shapes.

const TILE = 16;
const FRAME_MS = 1000 / 30;

const SCENE = { width: 320, height: 180 };
const PANEL_MIN_WIDTH = 300; // CSS pixels, when the panel is beside the scene.

// Each layout's size is the part of the map that must always be visible. The ground continues past it to fill the
// screen. 'elsewhere' stands in for every location that the prototype doesn't draw. The road has a lane for each
// hero, side by side across its main direction, so that nobody hides anybody else's face, name or progress.
const LANDSCAPE = {
    width: 320,
    height: 200,
    places: {
        'Village': { x: 80, y: 104, road: [128, 122] },
        'Greenwood Forest': { x: 232, y: 36, road: [182, 100] },
    },
    elsewhere: { x: 240, y: 126, road: [186, 150] },
    lanes: [[0, -36], [0, 0], [0, 36]],
};
const PORTRAIT = {
    width: 192,
    height: 320,
    places: {
        'Village': { x: 60, y: 152, road: [116, 178] },
        'Greenwood Forest': { x: 112, y: 40, road: [128, 114] },
    },
    elsewhere: { x: 104, y: 230, road: [158, 234] },
    lanes: [[-28, 0], [0, 0], [28, 0]],
};

const HERO_ON_MAP = 32;
const HERO_IN_SCENE = 48;
const HERO_BELOW_PLACE = 40;
const STANDING_LANES = [[-32, 0], [0, 14], [32, 0]];

let root, stage, canvas, ctx, dotnet, resizer, listeners;
let snapshot = null;
let receivedAt = 0;
let view = null;
let background = null;
let map = LANDSCAPE;
let lastDrawn = '';
let timer = 0;
let frame = 0;
let drag = null;

const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');

export function start(element, callback) {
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

    resizer = new ResizeObserver(resize);
    resizer.observe(root);
    resizer.observe(stage);
}

export function update(next) {
    const sceneChanged = snapshot?.scene !== next.scene || snapshot?.unlocked.length !== next.unlocked.length;
    snapshot = next;
    receivedAt = performance.now();
    if (sceneChanged) background = null;
    lastDrawn = ''; // Blazor may have added buttons that have no position yet.
    wake();
}

export function stop() {
    listeners?.abort();
    resizer?.disconnect();
    clearTimeout(timer);
    cancelAnimationFrame(frame);
    timer = frame = 0;
    cancelDrag();
    snapshot = background = null;
}

// --- Frames ---

function resize() {
    // The style sheet gives the scene exactly this much room, and the panel gets the rest.
    const scaleBelow = Math.max(1, Math.floor(root.clientWidth * devicePixelRatio / SCENE.width));
    const scaleBeside = Math.max(1, Math.floor(Math.min(
        (root.clientWidth - PANEL_MIN_WIDTH) * devicePixelRatio / SCENE.width,
        root.clientHeight * devicePixelRatio / SCENE.height)));
    root.style.setProperty('--scene-height', `${SCENE.height * scaleBelow / devicePixelRatio}px`);
    root.style.setProperty('--scene-width', `${SCENE.width * scaleBeside / devicePixelRatio}px`);

    // Work in whole device pixels, so that every art pixel covers the same number of them.
    canvas.width = Math.max(1, Math.round(stage.clientWidth * devicePixelRatio));
    canvas.height = Math.max(1, Math.round(stage.clientHeight * devicePixelRatio));
    map = stage.clientHeight > stage.clientWidth ? PORTRAIT : LANDSCAPE;
    background = null;
    wake();
}

function wake() {
    clearTimeout(timer);
    timer = 0;
    if (!snapshot || document.hidden) {
        cancelAnimationFrame(frame);
        frame = 0;
        return;
    }
    frame ||= requestAnimationFrame(tick);
}

function tick() {
    frame = 0;
    const moving = draw();
    if (moving && !reducedMotion.matches) {
        timer = setTimeout(wake, FRAME_MS - 8); // The rest of the wait is for the next animation frame.
    }
}

/** Draws if anything looks different, and returns whether anything is animating. */
function draw() {
    if (!background) buildBackground();

    const seconds = reducedMotion.matches ? 0 : (performance.now() - receivedAt) / 1000;
    const heroes = snapshot.scene ? sceneHeroes(seconds) : mapHeroes(seconds);
    const key = heroes.map(h => `${h.x},${h.y},${h.bar}`).join('|');
    if (key !== lastDrawn) {
        lastDrawn = key;
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        ctx.drawImage(background, 0, 0);
        applyView(ctx);
        // The hero nearest the viewer goes on top.
        for (const hero of [...heroes].sort((a, b) => a.y - b.y)) drawHero(hero);
        placeButtons(heroes);
    }
    return heroes.some(h => h.moving);
}

function elapsed(task, seconds) {
    return Math.min(task.elapsed + seconds, task.duration);
}

const isRunning = (task, seconds) => task.elapsed + seconds < task.duration;

function barOf(task, seconds) {
    return task ? Math.round(24 * Math.max(0, elapsed(task, seconds)) / Math.max(1, task.duration)) : -1;
}

function mapHeroes(seconds) {
    return snapshot.heroes.map((hero, index) => {
        const { task } = hero;
        let position = standingAt(hero.location, index);
        if (task?.to) {
            const progress = Math.max(0, elapsed(task, seconds)) / Math.max(1, task.duration);
            position = along(route(task.from, task.to, index), progress);
        }
        // The progress bar of a hero who stands still can wait for the next snapshot.
        return { ...hero, x: Math.round(position[0]), y: Math.round(position[1]), bar: barOf(task, seconds), moving: !!task?.to && isRunning(task, seconds) };
    });
}

function sceneHeroes(seconds) {
    const present = snapshot.heroes.filter(h => h.location === snapshot.scene && !h.task?.to);
    return present.map((hero, index) => {
        const { task } = hero;
        const working = !!task && isRunning(task, seconds);
        const bob = working && !reducedMotion.matches ? Math.floor(elapsed(task, seconds) * 4) % 2 * 2 : 0;
        return { ...hero, x: 160 + (index - (present.length - 1) / 2) * 72, y: 126 - bob, bar: barOf(task, seconds), moving: working };
    });
}

const placeOf = name => map.places[name] ?? map.elsewhere;

const shifted = ([x, y], [dx, dy]) => [x + dx, y + dy];

function standingAt(name, index) {
    const place = placeOf(name);
    return shifted([place.x, place.y + HERO_BELOW_PLACE], STANDING_LANES[index]);
}

function route(from, to, index) {
    if (placeOf(from) === placeOf(to)) return [standingAt(from, index), standingAt(to, index)];
    const road = name => shifted(placeOf(name).road, map.lanes[index]);
    return [standingAt(from, index), road(from), road(to), standingAt(to, index)];
}

function along(points, progress) {
    const lengths = points.slice(1).map((p, i) => Math.hypot(p[0] - points[i][0], p[1] - points[i][1]));
    let left = progress * lengths.reduce((a, b) => a + b, 0);
    for (let i = 0; i < lengths.length; i++) {
        if (left <= lengths[i] && lengths[i] > 0) {
            const t = left / lengths[i];
            return [points[i][0] + (points[i + 1][0] - points[i][0]) * t, points[i][1] + (points[i + 1][1] - points[i][1]) * t];
        }
        left -= lengths[i];
    }
    return points.at(-1);
}

// --- Drawing ---

function buildBackground() {
    const size = snapshot.scene ? SCENE : map;
    const scale = Math.max(1, Math.floor(Math.min(canvas.width / size.width, canvas.height / size.height)));
    view = {
        scale,
        x: Math.floor((canvas.width - size.width * scale) / 2),
        y: Math.floor((canvas.height - size.height * scale) / 2),
    };

    background = document.createElement('canvas');
    background.width = canvas.width;
    background.height = canvas.height;
    const g = background.getContext('2d', { alpha: false });
    if (snapshot.scene) paintScene(g);
    else paintMap(g);
    lastDrawn = '';
}

function applyView(g) {
    g.setTransform(view.scale, 0, 0, view.scale, view.x, view.y);
}

function rect(g, color, x, y, width, height) {
    g.fillStyle = color;
    g.fillRect(x, y, width, height);
}

function paintMap(g) {
    applyView(g);
    const left = -Math.ceil(view.x / view.scale / TILE), top = -Math.ceil(view.y / view.scale / TILE);
    const right = Math.ceil((canvas.width - view.x) / view.scale / TILE);
    const bottom = Math.ceil((canvas.height - view.y) / view.scale / TILE);
    for (let y = top; y < bottom; y++) {
        for (let x = left; x < right; x++) {
            rect(g, (x + y) & 1 ? '#4f8f4a' : '#55984f', x * TILE, y * TILE, TILE, TILE);
        }
    }

    for (const [from, to] of [['Village', 'Greenwood Forest'], ['Village', '']]) {
        for (const lane of map.lanes.keys()) {
            const points = route(from, to, lane);
            for (let t = 0; t <= 1; t += 0.01) {
                const [x, y] = along(points, t);
                rect(g, '#b99b6b', Math.round(x) - 7, Math.round(y) + 9, 14, 8);
            }
        }
    }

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
    const size = snapshot.scene ? HERO_IN_SCENE : HERO_ON_MAP;
    const part = (color, x, y, width, height) => {
        // Sizes are given for a 32-pixel hero and rounded, so that edges stay on whole art pixels.
        const px = n => Math.round(n * size / 32);
        rect(ctx, color, hero.x - size / 2 + px(x), hero.y - size / 2 + px(y), px(width), px(height));
    };
    part('#2a2f38', 8, 28, 16, 3);
    part(hero.color, 9, 16, 14, 12);
    part('#f0c9a0', 8, 3, 16, 14);
    part('#3b2a20', 8, 1, 16, 5);
    if (hero.bar >= 0) {
        const top = hero.y - size / 2 - 5;
        rect(ctx, '#1b1f26', hero.x - 13, top, 26, 4);
        rect(ctx, '#ffd166', hero.x - 12, top + 1, hero.bar, 2);
    }
}

function placeButtons(heroes) {
    const shown = new Map(heroes.map(h => [h.name, h]));
    // A finger needs about 48 pixels, even where the hero is drawn smaller.
    const size = Math.max(48, (snapshot.scene ? HERO_IN_SCENE : HERO_ON_MAP) * view.scale / devicePixelRatio);
    for (const button of stage.querySelectorAll('[data-world-hero]')) {
        button.style.width = button.style.height = `${size}px`;
        place(button, shown.get(button.dataset.worldHero));
    }
    for (const button of stage.querySelectorAll('[data-world-place]')) place(button, map.places[button.dataset.worldPlace]);
}

function place(button, point) {
    button.style.visibility = point ? 'visible' : 'hidden';
    if (!point) return;
    const x = (view.x + point.x * view.scale) / devicePixelRatio;
    const y = (view.y + point.y * view.scale) / devicePixelRatio;
    button.style.transform = `translate(${x}px, ${y}px) translate(-50%, -50%)`;
}

// --- Dragging a quest onto a hero, by mouse, pen or touch ---

function beginDrag(event) {
    const row = event.target.closest('[data-world-quest]');
    if (!row || event.button !== 0 || drag) return;
    if (event.pointerType === 'touch' && !event.target.closest('[data-world-grip]')) return;
    drag = { id: event.pointerId, quest: row.dataset.worldQuest, x: event.clientX, y: event.clientY, label: null, target: null };
}

function moveDrag(event) {
    if (!drag || event.pointerId !== drag.id) return;
    if (!drag.label) {
        if (Math.hypot(event.clientX - drag.x, event.clientY - drag.y) < 8) return;
        drag.label = document.createElement('div');
        drag.label.textContent = drag.quest;
        drag.label.style.cssText = 'position:fixed;left:0;top:0;z-index:3000;pointer-events:none;padding:4px 8px;border-radius:6px;background:#ffd166;color:#222';
        document.body.append(drag.label);
    }
    drag.label.style.transform = `translate(${event.clientX + 12}px, ${event.clientY - 32}px)`;
    setTarget(document.elementFromPoint(event.clientX, event.clientY)?.closest('[data-world-hero]') ?? null);
}

function endDrag(event) {
    if (!drag || event.pointerId !== drag.id) return;
    const { quest, label, target } = drag;
    cancelDrag();
    if (!label) return; // It never moved, so it is a tap and the click handles it.
    const swallow = e => { e.preventDefault(); e.stopPropagation(); };
    document.addEventListener('click', swallow, { capture: true, once: true });
    setTimeout(() => document.removeEventListener('click', swallow, { capture: true }), 0);
    if (target) dotnet.invokeMethodAsync('AssignAsync', quest, target.dataset.worldHero);
}

function cancelDrag(event) {
    if (!drag || (event && event.pointerId !== drag.id)) return;
    setTarget(null);
    drag.label?.remove();
    drag = null;
}

function setTarget(element) {
    if (drag.target === element) return;
    drag.target?.classList.remove('world-drop-target');
    element?.classList.add('world-drop-target');
    drag.target = element;
}
