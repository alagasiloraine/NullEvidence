(() => {
    const form = document.querySelector('.preferences');
    const byId = id => document.getElementById(id);
    const buttons = form.querySelectorAll('.categories button');
    function show(id) {
        for (const button of buttons) {
            const section = byId(button.getAttribute('aria-controls'));
            section.hidden = section.id !== id;
            button.setAttribute('aria-pressed', String(!section.hidden));
        }
    }
    for (const button of buttons) button.onclick = () => show(button.getAttribute('aria-controls'));
    form.classList.add('ready');
    show('appearance');
    form.addEventListener('invalid', event => show(event.target.closest('section').id), true);
    const snapshot = () => new URLSearchParams(new FormData(form)).toString();
    const saved = snapshot();
    function preview() {
        const size = byId('EditorFontSize').value;
        const sample = byId('preview');
        sample.style.fontSize = `${size}px`;
        sample.classList.toggle('no-lines', byId('HideLineNumbers').checked);
        sample.style.whiteSpace = byId('DisableWrap').checked ? 'nowrap' : 'normal';
        byId('size-value').textContent = `${size} px`;
        byId('volume-value').textContent = `${byId('Volume').value}%`;
        document.documentElement.dataset.accent = form.elements.Accent.value;
        document.documentElement.classList.toggle('still', byId('ReducedMotion').checked);
        byId('changes').textContent = saved === snapshot() ? '' : 'Unsaved changes';
    }
    function update() {
        preview();
        window.archiveAudio.configure(byId('AmbientRain').checked, byId('SoundEffects').checked, byId('Volume').value);
    }
    form.addEventListener('input', update);
    byId('defaults').onclick = () => {
        for (const input of form.querySelectorAll('input[type=checkbox]')) input.checked = false;
        byId('DisplayName').value = 'Detective';
        byId('accent-Cyan').checked = true;
        byId('EditorFontSize').value = 15;
        byId('Volume').value = 35;
        update();
    };
    byId('test-sound').onclick = () => window.archiveAudio.chime('preview');
    preview();
})();
