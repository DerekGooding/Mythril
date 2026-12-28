// Paints heroes in their outfits on cards that lie over the world, and gives such a card the keyboard.

import * as art from './world-art.js';

const FEET = 3; // Art pixels below them.
const PATH = { x: 214, y: 249, apart: 26 }; // Where the party stands in the picture of the ending, looking at the light.

export async function show(card) {
    card.querySelector('button').focus({ preventScroll: true });
    const picture = card.querySelector('canvas[data-picture]');
    await Promise.all([art.load(), picture && paintPicture(picture)]);
    if (picture) paintParty(picture);
    for (const canvas of card.querySelectorAll('canvas[data-figure]')) {
        const clip = art.heroClip({ name: canvas.dataset.figure, cadences: canvas.dataset.cadences.split('|') }, 'scene', 'idle');
        if (clip) art.drawStep(canvas.getContext('2d'), clip, 0, canvas.width / 2, canvas.height - FEET);
    }
}

async function paintPicture(canvas) {
    const image = new Image();
    image.src = canvas.dataset.picture;
    try {
        await image.decode();
        canvas.getContext('2d').drawImage(image, 0, 0);
    } catch {
        console.warn(`The picture ${canvas.dataset.picture} is missing.`);
    }
}

function paintParty(canvas) {
    const g = canvas.getContext('2d');
    canvas.dataset.party.split(';').forEach((hero, i) => {
        const [name, cadences] = hero.split(':');
        const x = PATH.x + i * PATH.apart, y = PATH.y - (i === 1 ? 6 : 0);
        const clip = art.heroClip({ name, cadences: cadences.split('|') }, 'map', 'walk_up');
        if (!clip) return;
        g.fillStyle = '#0c0b1280';
        g.fillRect(x - 8, y - 1, 16, 3);
        art.drawStep(g, clip, 0, x, y);
    });
}
