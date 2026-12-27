// Paints heroes in their outfits on cards that lie over the world, and gives such a card the keyboard.

import * as art from './world-art.js';

const FEET = 3; // Art pixels below them.

export async function show(card) {
    card.querySelector('button').focus({ preventScroll: true });
    await art.load();
    for (const canvas of card.querySelectorAll('canvas[data-figure]')) {
        const clip = art.heroClip({ name: canvas.dataset.figure, cadences: canvas.dataset.cadences.split('|') }, 'scene', 'idle');
        if (clip) art.drawStep(canvas.getContext('2d'), clip, 0, canvas.width / 2, canvas.height - FEET);
    }
}
