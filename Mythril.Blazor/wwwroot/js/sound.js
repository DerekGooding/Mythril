// Plays the sound effects, the music and the ambience that wwwroot/assets/sound/manifest.json lists. A file is loaded the first time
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
const NOTICED = 5, SETTLED = 0.5, SETTLING = 3; // Ambience is louder for so many seconds, and then sinks this far, about this slowly.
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
let place = { scene: null };
let isSong = false; // Whether the music of the ending has started and isn't over.
let music = null, ambience = null; // Each plays one loop at a time.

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
    listeners = context = music = ambience = null;
    isSong = false;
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
    playPlace();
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
        music = new Loops(musicGain, {
            onEnd: () => {
                isSong = false;
                playPlace();
            },
        });
        ambience = new Loops(effectsGain, { settles: true });
    }
    if (context.state !== 'running') context.resume().catch(() => { });
    playPlace();
}

function hush() {
    workers.clear();
    if (!context) return;
    if (document.hidden) {
        for (const voice of voices) voice.stop();
        context.suspend().catch(() => { });
    } else {
        context.resume().catch(() => { });
        playPlace();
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

// --- Music and ambience ---

/** Plays one loop after another. A track that is played `once` ends by itself. */
class Loops {
    #output;
    #onEnd;
    #settles;
    #wanted = null; // What belongs to the place. It may still be loading.
    #playing = null;
    #leftAt = new Map(); // Where in each track the music was left.

    /**
     * @param settles Whether a loop gets quieter once the player has noticed it.
     * @param onEnd Called when a track that is played `once` is over, or can't be loaded.
     */
    constructor(output, { settles = false, onEnd } = {}) {
        this.#output = output;
        this.#settles = settles;
        this.#onEnd = onEnd;
    }

    /** Changes to another track, or to none. The one before goes on until the next is loaded. */
    async change(next) {
        if (next?.file === this.#wanted?.file) return;
        this.#wanted = next;
        if (next?.file === this.#playing?.file) return;
        if (!next) return this.#fadeOut();
        const buffer = await load(next.file); // Not kept, because a minute of music takes 20 MB of memory.
        const { context } = this.#output;
        if (context.state === 'closed' || this.#wanted !== next) return;
        // Another version of the same track goes on where this one is, and another track where it was left.
        const position = this.#playing?.name === next.name ? this.#position() : this.#leftAt.get(next.name) ?? 0;
        this.#fadeOut();
        if (!buffer) return next.once ? this.#onEnd() : undefined;
        const source = new AudioBufferSourceNode(context, { buffer, loop: !next.once, loopStart: next.start, loopEnd: next.end });
        const gain = new GainNode(context, { gain: next.once ? 1 : 0 });
        source.onended = () => {
            gain.disconnect();
            if (this.#playing?.source !== source) return;
            this.#playing = this.#wanted = null;
            this.#onEnd();
        };
        source.connect(gain).connect(this.#output);
        gain.gain.setTargetAtTime(1, context.currentTime, FADE);
        if (this.#settles) gain.gain.setTargetAtTime(SETTLED, context.currentTime + NOTICED, SETTLING);
        source.start(0, next.start + position);
        this.#playing = { ...next, source, gain, began: context.currentTime - position };
    }

    #position() {
        const { began, start, end } = this.#playing;
        return (this.#output.context.currentTime - began) % (end - start);
    }

    #fadeOut() {
        if (!this.#playing) return;
        const { name, source, gain } = this.#playing, now = this.#output.context.currentTime;
        this.#leftAt.set(name, this.#position());
        gain.gain.cancelScheduledValues(now);
        gain.gain.setTargetAtTime(0, now, FADE);
        source.stop(now + 6 * FADE);
        this.#playing = null;
    }
}

/**
 * Says what is on screen, with a snapshot of the world.
 * @param next `scene` is the name of the place and `region` its kind, both null for the map. The map has a version of its
 * music for each number of `notes` that the player has recovered, and a region one for before and one for after its own,
 * which `isAwake` tells. `isRestored` does the same for a place with music of its own. `isBoss` says that a fight with
 * one of the great monsters is on screen, and `isEnding` that the end of the story is told, which has music that plays once.
 */
export function setPlace(next) {
    if (next.scene !== place.scene) workers.clear();
    if (next.isEnding && !place.isEnding && context && volumes.music) isSong = true;
    place = next;
    playPlace();
}

async function playPlace() {
    if (!context) return;
    const manifest = await readManifest();
    music?.change(volumes.music ? musicOf(manifest) : null);
    ambience?.change(volumes.effects ? ambienceOf(manifest) : null);
}

function trackOf(tracks, name, version) {
    if (!tracks?.[name]) return null;
    const { versions, start, end, once } = tracks[name];
    return { name, start, end, once, file: versions[Math.min(version, versions.length - 1)] };
}

/** A region without a track of its own has that of the map. */
function musicOf({ music, places }) {
    const { scene, region, notes, isAwake, isRestored, isBoss } = place;
    return (isSong && trackOf(music, 'Ending', 0))
        || (isBoss && trackOf(music, 'Boss', 0))
        || trackOf(music, places?.[scene], Number(isRestored))
        || trackOf(music, region, Number(isAwake))
        || trackOf(music, 'World', notes ?? 0);
}

/** The map has none. */
const ambienceOf = ({ ambience, places }) => trackOf(ambience, places?.[place.scene], 0) ?? trackOf(ambience, place.region, 0);
