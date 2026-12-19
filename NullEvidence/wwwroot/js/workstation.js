(() => {
    const byId = id => document.getElementById(id);
    const opened = byId('case-opened');
    opened.textContent = new Date(opened.dateTime).toLocaleString(undefined, {
        year: 'numeric', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit', timeZoneName: 'short'
    });
    const host = byId('editor');
    function blockClipboard(event) {
        event.preventDefault();
        event.stopImmediatePropagation();
        byId('status').textContent = 'Clipboard disabled in SQL terminal. Type your query.';
    }
    for (const type of ['copy', 'cut', 'paste', 'drop']) host.addEventListener(type, blockClipboard, true);
    host.addEventListener('beforeinput', event => {
        if (/^(insertFromPaste|insertFromDrop|deleteByCut)/.test(event.inputType)) blockClipboard(event);
    }, true);
    host.addEventListener('keydown', event => {
        if (((event.ctrlKey || event.metaKey) && ['c', 'v', 'x', 'insert'].includes(event.key.toLowerCase())) ||
            (event.shiftKey && ['Insert', 'Delete'].includes(event.key))) blockClipboard(event);
    }, true);
    const fallback = host.querySelector('textarea');
    const key = `null-evidence:${host.dataset.save}:draft`;
    let editor;
    const isDay = () => document.documentElement.dataset.theme === 'day';
    const editorTheme = () => isDay() ? 'archive-day' : 'archive';
    window.addEventListener('themechange', () => {
        if (editor) monaco.editor.setTheme(editorTheme());
    });
    const focus = () => (editor || fallback).focus();
    function store(value) {
        try { sessionStorage.setItem(key, value); }
        catch { byId('status').textContent = 'Draft storage unavailable'; }
    }
    try { fallback.value = sessionStorage.getItem(key) || ''; } catch { /* Storage is optional. */ }
    fallback.style.fontSize = `${host.dataset.size}px`;
    fallback.oninput = () => store(fallback.value);
    byId('focus').onclick = focus;
    document.addEventListener('keydown', event => {
        if (event.altKey && event.code === 'KeyQ') {
            event.preventDefault();
            focus();
        }
    });
    function plainText() {
        byId('status').textContent = 'Plain text mode \u00b7 Ctrl + Enter';
        host.replaceChildren(fallback);
    }
    if (window.require?.config) {
        window.require.config({ paths: { vs: host.dataset.base } });
        window.require(['vs/editor/editor.main'], () => {
            const active = document.activeElement === fallback;
            fallback.remove();
            try {
                monaco.editor.defineTheme('archive', {
                    base: 'vs-dark', inherit: true, rules: [],
                    colors: {
                        'editor.background': '#0b131d', 'editorGutter.background': '#0b131d',
                        'editorError.foreground': '#ff5555',
                        'editorSuggestWidget.background': '#101a25', 'editorSuggestWidget.border': '#40576c',
                        'editorSuggestWidget.selectedBackground': '#203c50',
                        'editor.lineHighlightBackground': '#111f2d', 'editor.lineHighlightBorder': '#111f2d',
                        'editorCursor.foreground': isDay() ? '#8dd9ed' : getComputedStyle(host).getPropertyValue('--accent').trim(), 'editorLineNumber.foreground': '#70869c'
                    }
                });
                monaco.editor.defineTheme('archive-day', {
                    base: 'vs', inherit: true, rules: [],
                    colors: {
                        'editor.background': '#ffffff', 'editorGutter.background': '#ffffff',
                        'editor.lineHighlightBackground': '#edf4fa', 'editor.lineHighlightBorder': '#edf4fa',
                        'editorLineNumber.foreground': '#546b80', 'editorError.foreground': '#c52238',
                        'editorSuggestWidget.background': '#ffffff', 'editorSuggestWidget.border': '#b6c9d8',
                        'editorSuggestWidget.selectedBackground': '#dcecf8'
                    }
                });
                editor = monaco.editor.create(host, {
                    value: fallback.value, language: 'sql', theme: editorTheme(), ariaLabel: 'SQL draft',
                    fontFamily: "Consolas, 'Courier New', monospace", fontLigatures: false,
                    contextmenu: false, dragAndDrop: false, emptySelectionClipboard: false,
                    wordBasedSuggestions: 'off', quickSuggestions: false, suggestSelection: 'first',
                    acceptSuggestionOnEnter: 'on', suggest: { showInlineDetails: true, preview: false },
                    padding: { top: 14, bottom: 12 }, lineNumbersMinChars: 3,
                    fontSize: Number(host.dataset.size), automaticLayout: true, lineNumbers: host.dataset.lines,
                    minimap: { enabled: false }, scrollBeyondLastLine: false, wordWrap: host.dataset.wrap,
                    reducedMotion: document.documentElement.classList.contains('still') ? 'on' : 'auto'
                });
                editor.onDidChangeModelContent(() => store(editor.getValue()));
                editor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.Enter, () => byId('execute').click());
                if (active) focus();
            } catch { plainText(); return; }
            attachSqlAssist(editor);
        }, plainText);
    } else plainText();

    const narrow = matchMedia('(max-width: 1000px)');
    function showPanel(button, visible) {
        byId(button.dataset.panel).hidden = !visible;
        button.setAttribute('aria-expanded', String(visible));
    }
    document.querySelectorAll('[data-panel]').forEach(button => {
        showPanel(button, !narrow.matches);
        narrow.addEventListener('change', () => showPanel(button, !narrow.matches));
        button.onclick = () => {
            const panel = byId(button.dataset.panel);
            showPanel(button, panel.hidden);
            if (narrow.matches && !panel.hidden) panel.scrollIntoView();
        };
    });
    const divider = byId('results-divider');
    const splitKey = 'null-evidence:results-height';
    function setSplit(percent) {
        const share = Math.max(10, Math.min(90, percent));
        divider.parentElement.style.setProperty('--editor-share', `${100 - share}fr`);
        divider.parentElement.style.setProperty('--results-share', `${share}fr`);
        divider.setAttribute('aria-valuenow', Math.round(share));
    }
    function saveSplit() {
        try { localStorage.setItem(splitKey, divider.getAttribute('aria-valuenow')); } catch { /* Storage is optional. */ }
    }
    try {
        const saved = Number(localStorage.getItem(splitKey));
        if (saved >= 10 && saved <= 90) setSplit(saved);
    } catch { /* Storage is optional. */ }

    function paneSizes() {
        const lower = byId('results').offsetHeight + byId('history').offsetHeight;
        return { lower, total: lower + host.offsetHeight };
    }
    let drag;
    divider.onpointerdown = event => {
        if (!event.isPrimary || event.button !== 0) return;
        divider.setPointerCapture(event.pointerId);
        drag = { ...paneSizes(), y: event.clientY };
    };
    divider.onpointermove = event => {
        if (!drag || !divider.hasPointerCapture(event.pointerId)) return;
        setSplit(100 * (drag.lower + drag.y - event.clientY) / drag.total);
    };
    divider.onlostpointercapture = () => {
        drag = null;
        saveSplit();
    };
    divider.ondblclick = () => {
        setSplit(40);
        saveSplit();
    };
    divider.onkeydown = event => {
        const { lower, total } = paneSizes();
        const current = 100 * lower / total;
        const values = { ArrowUp: current + 5, ArrowDown: current - 5, Home: 10, End: 90, Enter: 40 };
        if (!Object.hasOwn(values, event.key)) return;
        event.preventDefault();
        setSplit(values[event.key]);
        saveSplit();
    };

    const views = document.querySelectorAll('[data-view]');
    views.forEach(button => button.onclick = () => {
        views.forEach(item => {
            byId(item.dataset.view).hidden = item !== button;
            item.setAttribute('aria-pressed', String(item === button));
        });
    });
    byId('history').onclick = event => {
        const button = event.target.closest('.recall');
        if (!button) return;
        if (editor) editor.setValue(button.textContent);
        else store(fallback.value = button.textContent);
        focus();
    };

    const query = byId('query');
    const results = byId('results');
    const status = byId('status');
    const execute = byId('execute');
    const cancel = byId('cancel');
    let running;
    function splitStatements(sql) {
        const statements = [];
        // Consume quoted values, identifiers and comments before looking for separators.
        const tokens = /--[^\n]*|\/\*[\s\S]*?(?:\*\/|$)|'(?:''|[^'])*(?:'|$)|"(?:""|[^"])*(?:"|$)|`(?:``|[^`])*(?:`|$)|\[[^\]]*(?:\]|$)|\S/g;
        let start = 0, hasSql = false;
        for (const match of sql.matchAll(tokens)) {
            const token = match[0];
            if (token === ';') {
                if (hasSql) statements.push(sql.slice(start, match.index + 1).trim());
                start = match.index + 1;
                hasSql = false;
            } else if (!token.startsWith('--') && !token.startsWith('/*')) hasSql = true;
        }
        if (hasSql) statements.push(sql.slice(start).trim());
        return statements;
    }
    function message(text, error = false, target = results) {
        const p = document.createElement('p');
        p.textContent = text;
        if (error) p.setAttribute('role', 'alert');
        target.replaceChildren(p);
    }
    function remember(sql) {
        const history = byId('history');
        history.querySelector('p')?.remove();
        const item = document.createElement('button');
        item.className = 'control recall';
        item.textContent = sql;
        history.prepend(item);
        if (history.childElementCount > 50) history.lastElementChild.remove();
        document.querySelector('[data-view="history"]').textContent = `History (${history.childElementCount})`;
    }
    function discover(data) {
        const banner = byId('discovery');
        if (!banner) return;
        if (!data.discoveries.length) return;
        window.archiveAudio.chime('evidence');
        for (const goal of data.completedObjectives) {
            byId(`goal-${goal}`).dataset.complete = 'yes';
        }
        const completed = document.querySelectorAll('.objectives [data-complete=yes]').length;
        byId('goals-done').textContent = completed;
        byId('goal-progress').value = completed;
        for (const clue of data.discoveries) {
            const link = document.createElement('a');
            link.href = `${byId('board').href}#${clue.id}`;
            link.textContent = `${clue.id} \u00b7 ${clue.title}`;
            document.querySelectorAll('.clues').forEach(list => {
                list.querySelector('p')?.remove();
                list.prepend(link.cloneNode(true));
            });
            const entry = document.createElement('p');
            entry.textContent = clue.journalEntry;
            byId('notes').prepend(entry);
        }
        byId('note-count').textContent = byId('notes').childElementCount;
        document.querySelectorAll('.clue-count').forEach(count => count.textContent = document.querySelector('.clues').childElementCount);
        const first = data.discoveries[0];
        banner.href = `${byId('board').href}#${first.id}`;
        banner.textContent = `New evidence \u00b7 ${first.title}${data.discoveries.length > 1 ? ` +${data.discoveries.length - 1}` : ''}`;
    }
    function render(data, target) {
        discover(data);
        if (inbox) deliver(data.dispatches);
        const count = `${data.rowCount} ${data.rowCount === 1 ? 'row' : 'rows'}`;
        status.textContent = `${data.error ? 'Stopped' : count + (data.truncated ? ' \u00b7 Limited' : '')} \u00b7 ${data.durationMs} ms`;
        if (data.error) return message(data.error, true, target);
        const table = document.createElement('table');
        table.setAttribute('aria-label', 'Query results');
        const header = table.createTHead().insertRow();
        for (const name of data.columns) {
            const th = document.createElement('th');
            th.scope = 'col';
            th.textContent = name;
            header.append(th);
        }
        const body = table.createTBody();
        for (const values of data.rows) {
            const row = body.insertRow();
            for (const value of values) {
                const cell = row.insertCell();
                cell.textContent = value ?? 'NULL';
                if (value === null) cell.className = 'null';
            }
        }
        if (data.truncated) {
            message('Result limit reached. Select fewer columns or narrow the search.', false, target);
            target.firstChild.className = 'limit';
            target.append(table);
        } else target.replaceChildren(table);
    }
    fallback.onkeydown = event => {
        if ((event.ctrlKey || event.metaKey) && event.key === 'Enter') {
            event.preventDefault();
            execute.click();
        }
    };
    cancel.onclick = () => running?.abort();
    query.onsubmit = async event => {
        event.preventDefault();
        if (running) return;
        const selected = editor ? editor.getModel().getValueInRange(editor.getSelection())
            : fallback.value.slice(fallback.selectionStart, fallback.selectionEnd);
        const sql = selected.trim() ? selected : (editor?.getValue() ?? fallback.value);
        document.querySelector('[data-view="results"]').click();
        if (!sql.trim() || sql.length > 10000 || sql.includes('\0')) {
            status.textContent = 'Not submitted';
            return message('Enter a query of up to 10,000 characters.', true);
        }
        const statements = splitStatements(sql);
        if (!statements.length || statements.length > 5) {
            status.textContent = 'Not submitted';
            return message('Enter 1 to 5 queries separated by semicolons, or select a smaller batch.', true);
        }
        const batch = statements.length > 1;
        let target = results, current = 0, elapsed = 0;
        running = new AbortController();
        if (byId('discovery')) byId('discovery').textContent = '';
        results.setAttribute('aria-busy', 'true');
        execute.disabled = true;
        cancel.hidden = false;
        status.textContent = 'Running\u2026';
        results.replaceChildren();
        results.scrollTo(0, 0);
        try {
            for (const statement of statements) {
                current++;
                let heading;
                if (batch) {
                    status.textContent = `Running query ${current} of ${statements.length}…`;
                    const group = document.createElement('details');
                    group.open = true;
                    heading = document.createElement('summary');
                    heading.textContent = `Query ${current}`;
                    heading.title = statement;
                    target = document.createElement('div');
                    target.className = 'result-grid';
                    group.append(heading, target);
                    results.append(group);
                }
                const payload = new FormData(query);
                payload.set('sql', statement);
                const response = await fetch(query.action, { method: 'POST', body: payload, signal: running.signal });
                if (response.status === 404) {
                    status.textContent = 'Investigation closed';
                    return message('This investigation is no longer active. Return to the main menu.', true, target);
                }
                if (!response.ok) throw new Error();
                const data = await response.json();
                if (data.recorded) remember(statement);
                render(data, target);
                if (heading) heading.textContent += ` · ${status.textContent}`;
                if (data.error) {
                    if (batch) {
                        status.textContent = `Stopped at query ${current} of ${statements.length}`;
                        target.parentElement.scrollIntoView({ block: 'nearest' });
                    }
                    return;
                }
                elapsed += data.durationMs;
            }
            if (batch) status.textContent = `${current} queries · ${elapsed} ms`;
        } catch {
            status.textContent = running.signal.aborted ? 'Cancelled' : 'Request failed';
            message(running.signal.aborted ? 'Query cancelled.' : 'Could not run the query. Refresh the workstation and retry.', !running.signal.aborted, target);
        } finally {
            running = null;
            results.removeAttribute('aria-busy');
            execute.disabled = false;
            cancel.hidden = true;
        }
    };
    execute.disabled = false;

    const form = document.querySelector('#feed form');
    const inbox = byId('dispatches');
    const transmission = byId('transmission');
    let hideTransmission;
    function notify(text, card) {
        clearTimeout(hideTransmission);
        transmission.textContent = text;
        if (card) {
            const open = document.createElement('button');
            open.className = 'control';
            open.textContent = 'Open';
            open.onclick = () => {
                showPanel(document.querySelector('[data-panel="feed"]'), true);
                card.open = true;
                card.querySelector('summary').focus();
                transmission.replaceChildren();
            };
            transmission.append(open);
        }
        hideTransmission = setTimeout(() => transmission.replaceChildren(), 9000);
    }
    async function storyRequest(url, fields) {
        const payload = new FormData();
        payload.set('__RequestVerificationToken', form.elements.__RequestVerificationToken.value);
        for (const [key, value] of Object.entries(fields)) payload.set(key, value);
        const response = await fetch(url, { method: 'POST', body: payload });
        if (!response.ok) throw new Error();
        return response.status === 204 ? null : response.json();
    }
    function refreshUnread() {
        const count = inbox.querySelectorAll('.unread').length;
        byId('unread').hidden = count === 0;
        byId('unread').textContent = count;
        const label = count ? `Activity and journal, ${count} unread` : 'Activity and journal';
        const toggle = document.querySelector('[data-panel="feed"]');
        toggle.setAttribute('aria-label', label);
        toggle.title = label;
    }
    function deliver(messages, restoring = false) {
        let latest;
        for (const message of messages) {
            const id = `dispatch-${message.id}`;
            if (byId(id)) continue;
            const card = byId('dispatch-card').content.firstElementChild.cloneNode(true);
            card.id = id;
            card.classList.toggle('unread', !message.read);
            card.querySelector('span').textContent = `${message.id} \u00b7 ${message.sender}`;
            card.querySelector('b').textContent = message.subject;
            card.querySelector('p').textContent = message.body;
            const read = card.querySelector('button');
            read.hidden = message.read;
            read.onclick = async () => {
                read.disabled = true;
                try {
                    await storyRequest(inbox.dataset.read, { eventId: message.id });
                    card.classList.remove('unread');
                    read.hidden = true;
                    refreshUnread();
                } catch { read.disabled = false; notify('Read status not saved. Please retry.'); }
            };
            if (restoring) inbox.append(card);
            else {
                card.classList.add('incoming');
                inbox.prepend(card);
                const entry = document.createElement('p');
                entry.textContent = message.journalEntry;
                byId('notes').prepend(entry);
                latest = card;
            }
        }
        refreshUnread();
        if (latest) {
            window.archiveAudio.chime('dispatch');
            byId('note-count').textContent = byId('notes').childElementCount;
            notify(`Incoming dispatch \u00b7 ${latest.querySelector('b').textContent}`, latest);
        }
    }
    if (inbox) {
        deliver(JSON.parse(byId('prior-dispatches').textContent), true);
        storyRequest(inbox.dataset.sync, {}).then(messages => deliver(messages))
            .catch(() => notify('Dispatch sync unavailable. Reload to retry.'));
    }
    document.querySelectorAll('.review').forEach(button => button.onclick = async () => {
        button.disabled = true;
        try {
            const messages = await storyRequest(inbox.dataset.sync, { suspect: button.dataset.suspect });
            button.textContent = 'Reviewed';
            deliver(messages);
        } catch { button.disabled = false; notify('Statement not saved. Please retry.'); }
    });
    const note = form.querySelector('textarea');
    const noteKey = `${key}:journal`;
    try { note.value = sessionStorage.getItem(noteKey) || ''; } catch { /* Storage is optional. */ }
    if (note.value) byId('notice').textContent = 'Unsaved draft restored';
    note.oninput = () => {
        byId('notice').textContent = note.value ? 'Unsaved' : '';
        try { sessionStorage.setItem(noteKey, note.value); }
        catch { byId('notice').textContent = 'Save before leaving this page.'; }
    };
    byId('journal').onclick = () => {
        showPanel(document.querySelector('[data-panel="feed"]'), true);
        note.focus();
    };
    form.onsubmit = async event => {
        event.preventDefault();
        const text = note.value.trim();
        if (!text) { byId('notice').textContent = 'Enter a note first.'; return; }
        const submit = form.querySelector('button');
        submit.disabled = true;
        note.readOnly = true;
        try {
            const response = await fetch(form.action, { method: 'POST', body: new FormData(form) });
            if (response.status !== 204) throw new Error();
            const entry = document.createElement('p');
            entry.textContent = text;
            byId('notes').prepend(entry);
            byId('note-count').textContent = byId('notes').childElementCount;
            byId('notice').textContent = 'Saved';
            note.value = '';
            try { sessionStorage.removeItem(noteKey); } catch { /* The note is already saved. */ }
        } catch { byId('notice').textContent = 'Could not save. Your note is still here.'; }
        finally { submit.disabled = false; note.readOnly = false; }
    };
})();
