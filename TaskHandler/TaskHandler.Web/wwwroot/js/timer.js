(() => {
    const display = document.querySelector('[data-timer-elapsed]');
    if (!display) {
        return;
    }

    const elapsedAtLoad = Number(display.dataset.timerElapsed);
    const loadedAt = performance.now();
    const baseTitle = document.title;

    const format = totalSeconds => {
        const hours = Math.floor(totalSeconds / 3600);
        const minutes = Math.floor((totalSeconds % 3600) / 60);
        const seconds = totalSeconds % 60;
        return `${hours}:${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
    };

    const tick = () => {
        const elapsed = elapsedAtLoad + Math.floor((performance.now() - loadedAt) / 1000);
        const text = format(elapsed);
        display.textContent = text;
        document.title = `${text} – ${baseTitle}`;
    };

    tick();
    setInterval(tick, 1000);
})();
