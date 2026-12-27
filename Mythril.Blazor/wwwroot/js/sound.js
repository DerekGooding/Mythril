// Plays the sound effects and the music that wwwroot/assets/sound/manifest.json lists. A file is loaded the first time
// it is needed, and one that is missing or broken is skipped. A browser allows sound only after a tap or a key press.

const FOLDER = new URL('../assets/sound/', import.meta.url);
const SETTINGS = 'mythril_sound';
const DEFAULTS = { effects: 70, music: 0 }; // In percent. Music starts only when the player turns it on.
const WORK = ['axe', 'strike', 'pickaxe', 'gather', 'tap']; // Each time a little higher or lower.
const SMALL = [...WORK, 'defeat', 'equip', 'refused', 'story']; // Everything else is a chime.
const COMMON = ['complete', 'craft', 'full']; // These chimes give way to any that was just heard.
const CHIME_GAP = 0.6; // For so many seconds.
const SAME_GAP = 0.09; // Seconds before the same small effect can be heard again.
const VOICES = 4; // How many effects can sound at once. A rare chime comes on top of them.
const CROWDED = 0.5; // How much each of them turns down the next one, so that they never add up to something loud.
const WORN = 0.8, WORN_LEAST = 0.35, REST = 20; // An effect that keeps coming back gets quieter, until it has been silent for so many seconds.
const FADE = 0.4; // Music gets this many seconds closer to its new volume, and is there after four times as long.

let listeners;
let context = null, effectsGain, musicGain;
let manifest = null; // A promise.
let volumes = readVolumes();
const buffers = new Map(); // Promises of the loaded takes of each effect, by name.
const heard = new Map(); // When each effect was last played, and how often lately.
let chimedAt = -Infinity; // When the last chime was played.
const voices = new Set();
const workers = new Map(); // The clip and frame in which each hero was last seen.
const turns = new Map(); // How many times each effect was played, which decides its next take.
let place = { region: null, notes: 0, isAwake: false, isBoss: false };
let wanted = null; // The track that belongs to the place. It may still be loading.
let playing = null;
const resumeAt = new Map(); // Where in its track the music of each region was left.

export function start() {
    if (listeners) return;
    listeners = new AbortController();
    const options = { signal: listeners.signal, capture: true };
    for (const type of ['pointerup', 'keydown']) document.addEventListener(type, allow, options);
    document.addEventListener('click', event => {
        allow();
        if (event.target.closest?.('button')) play('tap');
    }, options);
    document.addEventListener('visibilitychange', hush, options);
}

export function stop() {
    listeners?.abort();
    context?.close();
    listeners = context = wanted = playing = null;
    resumeAt.clear();
    turns.clear();
    buffers.clear();
    heard.clear();
    chimedAt = -Infinity;
    voices.clear();
    workers.clear();
}

// --- Settings ---

function readVolumes() {
    try {
        const saved = JSON.parse(localStorage.getItem(SETTINGS)) ?? {};
        const valid = name => Number.isFinite(saved[name]) ? Math.max(0, Math.min(100, saved[name])) : DEFAULTS[name];
        return { effects: valid('effects'), music: valid('music') };
    } catch {
        return { ...DEFAULTS };
    }
}

export const settings = () => ({ ...volumes });

export function setVolume(name, percent) {
    volumes[name] = percent;
    try {
        localStorage.setItem(SETTINGS, JSON.stringify(volumes));
    } catch {
        // It then lasts until the page is closed.
    }
    applyVolumes();
    playMusic();
}

/** Squared, because an ear hears half the amplitude as much more than half as loud. */
const gainOf = percent => (percent / 100) ** 2;

function applyVolumes() {
    if (!context) return;
    effectsGain.gain.setTargetAtTime(gainOf(volumes.effects), context.currentTime, 0.02);
    musicGain.gain.setTargetAtTime(gainOf(volumes.music), context.currentTime, 0.02);
}

// --- Context ---

/** Called on every tap and key press, because a phone can also take the sound away again, for a call for instance. */
function allow() {
    if (document.hidden || !(volumes.effects || volumes.music)) return;
    if (!context) {
        try {
            context = new AudioContext();
        } catch {
            return;
        }
        effectsGain = new GainNode(context, { gain: gainOf(volumes.effects) });
        musicGain = new GainNode(context, { gain: gainOf(volumes.music) });
        effectsGain.connect(context.destination);
        musicGain.connect(context.destination);
    }
    if (context.state !== 'running') context.resume().catch(() => { });
    playMusic();
}

function hush() {
    workers.clear();
    if (!context) return;
    if (document.hidden) {
        for (const voice of voices) voice.stop();
        context.suspend().catch(() => { });
    } else {
        context.resume().catch(() => { });
        playMusic();
    }
}

// --- Files ---

function readManifest() {
    return manifest ??= fetch(new URL('manifest.json', FOLDER))
        .then(response => response.json())
        .catch(() => ({ effects: {}, work: {}, music: {} }));
}

async function load(file) {
    try {
        const response = await fetch(new URL(file, FOLDER));
        return response.ok ? await context.decodeAudioData(await response.arrayBuffer()) : null;
    } catch {
        return null;
    }
}

// --- Effects ---

export async function play(name) {
    if (!context || !volumes.effects || document.hidden) return;
    const asked = performance.now(), isChime = !SMALL.includes(name);
    if (!buffers.has(name)) buffers.set(name, readManifest().then(async ({ effects }) => (await Promise.all([effects[name] ?? []].flat().map(load))).filter(Boolean)));
    const takes = await buffers.get(name);
    const turn = turns.get(name) ?? 0;
    const buffer = takes[turn % takes.length];
    // An effect that took long to load would no longer belong to what the player sees.
    const isLate = performance.now() - asked > (isChime ? 1000 : 250);
    if (!buffer || isLate || context?.state !== 'running' || document.hidden || voices.size >= VOICES + (isChime && !COMMON.includes(name))) return;

    const now = context.currentTime;
    const since = now - (heard.get(name)?.at ?? -Infinity);
    if (since < (isChime ? CHIME_GAP : SAME_GAP) || (COMMON.includes(name) && now - chimedAt < CHIME_GAP)) return;
    if (isChime) chimedAt = now;
    const times = since < REST ? heard.get(name).times + 1 : 0;
    heard.set(name, { at: now, times });
    turns.set(name, turn + 1);

    const source = new AudioBufferSourceNode(context, { buffer, playbackRate: WORK.includes(name) ? 0.94 + Math.random() * 0.12 : 1 });
    const gain = new GainNode(context, { gain: (name === 'tap' ? 1 : Math.max(WORN_LEAST, WORN ** times)) / (1 + CROWDED * voices.size) });
    source.connect(gain).connect(effectsGain);
    source.onended = () => {
        voices.delete(source);
        gain.disconnect();
    };
    voices.add(source);
    source.start();
}

/**
 * Called whenever a hero at work in a scene is drawn. It plays the sound of their work in the frame in which the tool
 * or the hand arrives.
 */
export async function work(hero, clip, frame, monster) {
    const before = workers.get(hero);
    workers.set(hero, { clip, frame, monster, at: performance.now() });
    if (!context || !before || performance.now() - before.at > 1000) return;
    if (monster === 'defeated' && before.monster !== 'defeated') play('defeat');
    if (clip !== before.clip || frame === before.frame) return;
    const job = (await readManifest()).work[clip.split('/')[1]];
    if (job?.frame === frame) play(monster && job.onMonster || job.effect);
}

// --- Music ---

/**
 * Says what is on screen.
 * @param region The kind of place, or null for the map.
 * @param notes How many notes the player has recovered. The map has a version of its music for each number.
 * @param isBoss Whether a fight with one of the great monsters is on screen.
 * @param isAwake Whether the note of the region is one of them. Regions have a version of their music for before and after.
 */
export function setPlace(region, notes = 0, isAwake = false, isBoss = false) {
    if (region !== place.region) workers.clear();
    else if (notes === place.notes && isAwake === place.isAwake && isBoss === place.isBoss) return;
    place = { region, notes, isAwake, isBoss };
    playMusic();
}

/** A region without a track of its own has that of the map. */
function trackOf({ region, notes, isAwake, isBoss }, music) {
    const name = isBoss && music.Boss ? 'Boss' : music[region] ? region : 'World';
    if (!music[name]) return null;
    const { versions, start, end } = music[name];
    return { name, start, end, file: versions[Math.min(name === 'World' ? notes : Number(isAwake), versions.length - 1)] };
}

const positionOf = track => (context.currentTime - track.began) % (track.end - track.start);

function fadeOut() {
    if (!playing) return;
    resumeAt.set(playing.name, positionOf(playing));
    playing.gain.gain.setTargetAtTime(0, context.currentTime, FADE);
    playing.source.stop(context.currentTime + 6 * FADE);
    playing = null;
}

/** Changes to the track that belongs to the place. The one before goes on until the next is loaded. */
async function playMusic() {
    if (!context) return;
    const next = volumes.music ? trackOf(place, (await readManifest()).music) : null;
    if (!context || next?.file === wanted?.file) return;
    wanted = next;
    if (next?.file === playing?.file) return;
    if (!next) return fadeOut();
    const buffer = await load(next.file); // Not kept, because a minute of music takes 20 MB of memory.
    if (!context || wanted !== next) return;
    // Another version of the same track goes on where this one is, and a region where it was left.
    const position = playing?.name === next.name ? positionOf(playing) : resumeAt.get(next.name) ?? 0;
    fadeOut();
    if (!buffer) return;
    next.began = context.currentTime - position;
    next.source = new AudioBufferSourceNode(context, { buffer, loop: true, loopStart: next.start, loopEnd: next.end });
    next.gain = new GainNode(context, { gain: 0 });
    next.source.onended = () => next.gain.disconnect();
    next.source.connect(next.gain).connect(musicGain);
    next.gain.gain.setTargetAtTime(1, context.currentTime, FADE);
    next.source.start(0, next.start + position);
    playing = next;
}
