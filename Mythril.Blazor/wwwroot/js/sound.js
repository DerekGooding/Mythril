// Plays the sound effects and the music that wwwroot/assets/sound/manifest.json lists. A file is loaded the first time
// it is needed, and one that is missing or broken is skipped. A browser allows sound only after a tap or a key press.

const FOLDER = new URL('../assets/sound/', import.meta.url);
const SETTINGS = 'mythril_sound';
const DEFAULTS = { effects: 70, music: 0 }; // In percent. Music starts only when the player turns it on.
const CHIMES = ['complete', 'craft', 'unlock'];
const CHIME_GAP = 0.6; // Seconds in which only one of the chimes above is heard.
const SAME_GAP = 0.09; // Seconds before the same effect can be heard again.
const VOICES = 4; // How many effects can sound at once.
const CROWDED = 0.5; // How much each of them turns down the next one, so that they never add up to something loud.
const WORN = 0.8, WORN_LEAST = 0.35, REST = 20; // An effect that keeps coming back gets quieter, until it has been silent for so many seconds.
const FADE = 1.5; // Seconds in which music comes and goes.

let listeners;
let context = null, effectsGain, musicGain;
let manifest = null; // A promise.
let volumes = readVolumes();
const buffers = new Map(); // Promises of loaded effects, by name.
const heard = new Map(); // When each effect was last played, and how often lately.
const voices = new Set();
const workers = new Map(); // The clip and frame in which each hero was last seen.
let region = null, track = null;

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
    listeners = context = track = null;
    buffers.clear();
    heard.clear();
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

export async function settings() {
    return { ...volumes, hasMusic: Object.values((await readManifest()).music).some(Boolean) };
}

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
    const asked = performance.now();
    if (!buffers.has(name)) buffers.set(name, readManifest().then(({ effects }) => effects[name] ? load(effects[name]) : null));
    const buffer = await buffers.get(name);
    // An effect that took long to load would no longer belong to what the player sees.
    const isLate = performance.now() - asked > (CHIMES.includes(name) ? 1000 : 250);
    if (!buffer || isLate || context?.state !== 'running' || document.hidden || voices.size >= VOICES) return;

    const now = context.currentTime;
    const since = other => now - (heard.get(other)?.at ?? -Infinity);
    if (since(name) < SAME_GAP) return;
    if (CHIMES.some(c => c === name) && (name === 'unlock' ? since('unlock') : Math.min(...CHIMES.map(since))) < CHIME_GAP) return;
    const times = since(name) < REST ? heard.get(name).times + 1 : 0;
    heard.set(name, { at: now, times });

    const isTuned = CHIMES.includes(name) || name === 'equip' || name === 'defeat';
    const source = new AudioBufferSourceNode(context, { buffer, playbackRate: isTuned ? 1 : 0.94 + Math.random() * 0.12 });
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

/** Says which kind of place is on screen, or null for the map. */
export function setRegion(next) {
    next ??= 'World';
    if (next === region) return;
    region = next;
    workers.clear();
    playMusic();
}

async function playMusic() {
    if (!context) return;
    const file = volumes.music ? (await readManifest()).music[region] ?? null : null;
    if (!context || file === (track?.file ?? null)) return;
    if (track?.source) {
        track.gain.gain.setTargetAtTime(0, context.currentTime, FADE / 4);
        track.source.stop(context.currentTime + FADE);
    }
    const mine = track = file ? { file } : null;
    if (!mine) return;
    const buffer = await load(file); // Not kept, because a minute of music takes 20 MB of memory.
    if (!buffer || track !== mine) return;
    mine.source = new AudioBufferSourceNode(context, { buffer, loop: true });
    mine.gain = new GainNode(context, { gain: 0 });
    mine.source.onended = () => mine.gain.disconnect();
    mine.source.connect(mine.gain).connect(musicGain);
    mine.gain.gain.setTargetAtTime(1, context.currentTime, FADE / 4);
    mine.source.start();
}
