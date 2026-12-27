// Saves the game when the player leaves it or opens it in another page. A page that is being closed waits for nothing, so this has to be done when the handler returns.
let game = null;

/** Called once the saved game is loaded; before that, there is nothing worth saving. */
export function start(persistence) {
    if (!game) {
        document.addEventListener('visibilitychange', () => { if (document.hidden) game.invokeMethod('SaveNow'); });
        addEventListener('pagehide', () => game.invokeMethod('SaveNow'));
        addEventListener('storage', giveWay);
        // The browser can bring back a page that was left, as it was then. The game may have gone on in another page since.
        addEventListener('pageshow', event => {
            if (!event.persisted) return;
            game.invokeMethod('StopSaving');
            location.reload();
        });
    }
    game = persistence;
    giveWay(); // Another page may have been opened while this one was loading.
}

function giveWay() {
    const owner = localStorage.getItem('mythril_page');
    if (owner && owner !== window.mythrilPage) game.invokeMethod('GiveWay');
}
