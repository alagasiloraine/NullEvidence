(() => {
    const settings = document.currentScript.dataset;
    let rain = settings.rain === 'on', effects = settings.effects === 'on';
    let volume = Number(settings.volume) / 100;
    let context, master, noise;
    function activate(preview = false) {
        if (!window.AudioContext || (!rain && !effects && !preview && !context)) return;
        if (!context) {
            context = new AudioContext();
            master = context.createGain();
            master.connect(context.destination);
        }
        if (context.state === 'suspended') context.resume().catch(() => {});
        master.gain.setTargetAtTime(volume, context.currentTime, .03);
        if (rain && !noise) {
            const buffer = context.createBuffer(1, context.sampleRate * 5, context.sampleRate);
            const samples = buffer.getChannelData(0);
            let previous = 0;
            for (let i = 0; i < samples.length; i++) {
                const drop = Math.random() < .002 ? .7 : .11;
                previous = previous * .88 + (Math.random() * 2 - 1) * drop;
                samples[i] = previous * .35;
            }
            noise = context.createBufferSource();
            noise.buffer = buffer;
            noise.loop = true;
            noise.connect(master);
            noise.start();
        } else if (!rain && noise) {
            noise.stop();
            noise.disconnect();
            noise = null;
        }
    }
    function chime(kind) {
        if (kind === 'preview') activate(true);
        else if (!effects) return;
        if (!context || document.hidden) return;
        const tone = context.createOscillator();
        const envelope = context.createGain();
        const now = context.currentTime + (kind === 'dispatch' ? .14 : 0);
        tone.frequency.value = kind === 'dispatch' ? 523 : 784;
        envelope.gain.setValueAtTime(0, now);
        envelope.gain.linearRampToValueAtTime(.12, now + .015);
        envelope.gain.exponentialRampToValueAtTime(.0001, now + .4);
        tone.connect(envelope).connect(master);
        tone.start(now);
        tone.stop(now + .42);
    }
    window.archiveAudio = {
        chime,
        configure(enabled, alerts, level) {
            rain = enabled;
            effects = alerts;
            volume = level / 100;
            activate();
        }
    };
    const start = () => { if (!context || context.state === 'suspended') activate(); };
    document.addEventListener('pointerup', start);
    document.addEventListener('keydown', start);
    document.addEventListener('visibilitychange', () => {
        if (document.hidden) context?.suspend();
        else if (context) activate();
    });
})();
