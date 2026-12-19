(() => {
    const welcome = document.getElementById('welcome');
    const reduced = matchMedia('(prefers-reduced-motion: reduce)');
    const key = 'null-evidence:welcome';
    if (!welcome?.showModal) return;
    try {
        if (sessionStorage.getItem(key)) return;
        sessionStorage.setItem(key, 'seen');
    } catch { return; }
    if (document.documentElement.classList.contains('still') || reduced.matches) return;

    let timer;
    function close() {
        clearTimeout(timer);
        welcome.close();
        reduced.removeEventListener('change', close);
        window.removeEventListener('pagehide', close);
    }
    welcome.querySelector('button').onclick = close;
    welcome.oncancel = close;
    reduced.addEventListener('change', close);
    window.addEventListener('pagehide', close);
    welcome.showModal();
    timer = setTimeout(() => {
        welcome.classList.add('leaving');
        timer = setTimeout(close, 330);
    }, 3700);
})();
