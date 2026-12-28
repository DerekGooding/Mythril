// Paints the heads of the heroes in the panels, in the outfits they have on, whenever Blazor adds one or changes its cadences.

import * as art from './world-art.js';

const HAT = 5; // Art pixels of a hat that fit above the face. A taller one is cut off, or it would leave no room for the face.

let observer;

export async function start(root) {
    observer = new MutationObserver(() => paintAll(root));
    observer.observe(root, { childList: true, subtree: true, attributes: true, attributeFilter: ['data-cadences'] });
    await art.load();
    paintAll(root);
}

export function stop() {
    observer?.disconnect();
    observer = null;
}

function paintAll(root) {
    for (const canvas of root.querySelectorAll('canvas[data-portrait]')) {
        const { portrait: name, cadences, painted } = canvas.dataset;
        if (painted === cadences) continue;
        const clip = art.heroClip({ name, cadences: cadences.split('|') }, 'map', 'idle');
        if (!clip) continue; // The art isn't there yet.
        canvas.dataset.painted = cadences;
        const g = canvas.getContext('2d');
        g.clearRect(0, 0, canvas.width, canvas.height);
        const bare = clip.sheet.heights.base;
        art.drawStep(g, clip, 0, canvas.width / 2, (clip.height - bare > HAT ? bare : clip.height) + 1);
    }
}
