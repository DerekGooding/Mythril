// Writing sound files, and measuring them: loudness (ITU-R BS.1770), true peak and spectrum.
import { createRequire } from 'node:module';

/** A 16-bit WAV file. `channels` is a list of sample arrays from -1 to 1. */
export function wav(channels, rate) {
    const length = channels[0].length, count = channels.length, bytes = length * count * 2;
    const file = Buffer.alloc(44 + bytes);
    file.write('RIFF', 0);
    file.writeUInt32LE(36 + bytes, 4);
    file.write('WAVEfmt ', 8);
    file.writeUInt32LE(16, 16);
    file.writeUInt16LE(1, 20);
    file.writeUInt16LE(count, 22);
    file.writeUInt32LE(rate, 24);
    file.writeUInt32LE(rate * count * 2, 28);
    file.writeUInt16LE(count * 2, 32);
    file.writeUInt16LE(16, 34);
    file.write('data', 36);
    file.writeUInt32LE(bytes, 40);
    for (let i = 0; i < length; i++) {
        for (let c = 0; c < count; c++) {
            file.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(channels[c][i] * 32767))), 44 + (i * count + c) * 2);
        }
    }
    return file;
}

export async function mp3(channels, rate, bitrate) {
    const { createMp3Encoder } = createRequire(import.meta.url)('wasm-media-encoders');
    const encoder = await createMp3Encoder();
    encoder.configure({ channels: channels.length, sampleRate: rate, bitrate });
    const body = Buffer.from(encoder.encode(channels.map(c => Float32Array.from(c)))); // Copied, because the encoder reuses its memory.
    return Buffer.concat([body, Buffer.from(encoder.finalize())]);
}

export const decibel = amplitude => 20 * Math.log10(amplitude + 1e-12);

function filter(samples, b0, b1, b2, a1, a2) {
    const out = new Float64Array(samples.length);
    let x1 = 0, x2 = 0, y1 = 0, y2 = 0;
    for (let i = 0; i < samples.length; i++) {
        const x = samples[i], y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
        x2 = x1; x1 = x; y2 = y1; y1 = y;
        out[i] = y;
    }
    return out;
}

/** A low-pass ('low'), high-pass ('high') or band-pass ('band') filter. */
export function biquad(samples, type, frequency, q, rate) {
    const w = 2 * Math.PI * frequency / rate, c = Math.cos(w), alpha = Math.sin(w) / 2 / q, a0 = 1 + alpha;
    const b = { low: [(1 - c) / 2, 1 - c, (1 - c) / 2], high: [(1 + c) / 2, -1 - c, (1 + c) / 2], band: [alpha, 0, -alpha] }[type];
    return filter(samples, b[0] / a0, b[1] / a0, b[2] / a0, -2 * c / a0, (1 - alpha) / a0);
}

/** Filters the samples as an ear hears them. */
export function weight(samples, rate) {
    let k = Math.tan(Math.PI * 1681.974450955533 / rate), q = 0.7071752369554196;
    const high = 10 ** (3.999843853973347 / 20), band = high ** 0.4996667741545416;
    let a0 = 1 + k / q + k * k;
    const shelf = filter(samples, (high + band * k / q + k * k) / a0, 2 * (k * k - high) / a0, (high - band * k / q + k * k) / a0,
        2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
    k = Math.tan(Math.PI * 38.13547087602444 / rate);
    q = 0.5003270373238773;
    a0 = 1 + k / q + k * k;
    return filter(shelf, 1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
}

const toLufs = power => -0.691 + 10 * Math.log10(power + 1e-12);
const toPower = lufs => 10 ** ((lufs + 0.691) / 10);

/** The loudness of every stretch of so many seconds, in LUFS. */
export function stretches(channels, rate, seconds, every) {
    const weighted = channels.map(c => weight(c, rate)), length = Math.round(seconds * rate), step = Math.round(every * rate), out = [];
    for (let from = 0; from + length <= weighted[0].length; from += step) {
        let sum = 0;
        for (const c of weighted) for (let i = from; i < from + length; i++) sum += c[i] ** 2;
        out.push(toLufs(sum / length));
    }
    return out;
}

/** The loudness of the whole, in LUFS, without its silences. */
export function loudness(channels, rate) {
    const average = list => list.reduce((sum, v) => sum + toPower(v), 0) / list.length;
    const heard = stretches(channels, rate, 0.4, 0.1).filter(v => v > -70), gate = toLufs(average(heard)) - 10;
    return toLufs(average(heard.filter(v => v > gate)));
}

/** The loudest tenth of a second, in LUFS, for sounds that are too short for `loudness`. */
export function loudestMoment(samples, rate) {
    const y = weight(samples, rate), n = Math.round(0.1 * rate);
    let sum = 0, most = 0;
    for (let i = 0; i < y.length; i++) {
        sum += y[i] ** 2;
        if (i >= n) sum -= y[i - n] ** 2;
        most = Math.max(most, sum);
    }
    return toLufs(most / n);
}

/** The highest point of the wave between the samples as well, as an amplitude. */
export function truePeak(channels) {
    let peak = 0;
    for (const c of channels) for (const v of c) peak = Math.max(peak, Math.abs(v));
    const suspect = peak * 0.7;
    for (const c of channels) {
        for (let i = 8; i < c.length - 8; i++) {
            if (Math.abs(c[i]) < suspect) continue;
            for (const part of [0.25, 0.5, 0.75]) {
                let v = 0;
                for (let k = -7; k <= 8; k++) {
                    const x = part - k;
                    v += c[i + k] * Math.sin(Math.PI * x) / (Math.PI * x) * (0.5 + 0.5 * Math.cos(Math.PI * x / 8.5));
                }
                peak = Math.max(peak, Math.abs(v));
            }
        }
    }
    return peak;
}

function transform(re, im) {
    const n = re.length;
    for (let i = 1, j = 0; i < n; i++) {
        let bit = n >> 1;
        for (; j & bit; bit >>= 1) j ^= bit;
        j ^= bit;
        if (i < j) {
            [re[i], re[j]] = [re[j], re[i]];
            [im[i], im[j]] = [im[j], im[i]];
        }
    }
    for (let size = 2; size <= n; size <<= 1) {
        const half = size >> 1, angle = -2 * Math.PI / size;
        for (let k = 0; k < half; k++) {
            const c = Math.cos(angle * k), s = Math.sin(angle * k);
            for (let i = k; i < n; i += size) {
                const j = i + half, x = re[j] * c - im[j] * s, y = re[j] * s + im[j] * c;
                re[j] = re[i] - x; im[j] = im[i] - y;
                re[i] += x; im[i] += y;
            }
        }
    }
}

/** How much of the sound lies between two frequencies, in percent of its power. */
export function share(channels, rate, from, to) {
    const n = 4096, power = new Float64Array(n / 2), length = channels[0].length;
    for (let start = 0; start === 0 || start + n <= length; start += n) {
        const re = new Float64Array(n), im = new Float64Array(n);
        for (let i = 0; i < n && start + i < length; i++) {
            for (const c of channels) re[i] += c[start + i];
            re[i] *= 0.5 - 0.5 * Math.cos(2 * Math.PI * i / n);
        }
        transform(re, im);
        for (let i = 0; i < n / 2; i++) power[i] += re[i] ** 2 + im[i] ** 2;
    }
    let inside = 0, all = 0;
    power.forEach((p, i) => {
        all += p;
        if (i * rate / n >= from && i * rate / n < to) inside += p;
    });
    return 100 * inside / all;
}
