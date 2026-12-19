function attachSqlAssist(editor) {
    const model = editor.getModel();
    const schema = JSON.parse(document.getElementById('sql-schema').textContent);
    const tables = schema.map(t => t.table);
    const columns = [...new Set(schema.flatMap(t => t.columns))];
    const keywords = 'SELECT DISTINCT FROM WHERE ORDER GROUP HAVING LIMIT OFFSET INNER LEFT RIGHT FULL OUTER CROSS JOIN UNION EXCEPT INTERSECT BETWEEN LIKE GLOB NOT NULL AND CASE WHEN THEN ELSE END WITH RECURSIVE EXISTS COUNT SUM AVG MIN MAX ROUND LENGTH UPPER LOWER COALESCE ASC DESC OVER PARTITION ROW_NUMBER'.split(' ');
    const known = new Set([...keywords, ...tables, ...columns, 'BY', 'OR', 'ON', 'IN', 'IS', 'AS', 'ALL', 'USING', 'VALUES', 'FILTER', 'CAST', 'DATE', 'TIME', 'RANK', 'ROWS', 'RANGE', 'LAST', 'FIRST', 'NULLS', 'TRUE', 'FALSE'].map(s => s.toUpperCase()));

    // One insertion, deletion, substitution or adjacent transposition.
    function near(a, b) {
        if (Math.abs(a.length - b.length) > 1) return false;
        let i = 0;
        while (i < a.length && a[i] === b[i]) i++;
        if (a.length !== b.length) return a.length > b.length
            ? a.slice(i + 1) === b.slice(i) : b.slice(i + 1) === a.slice(i);
        return a.slice(i + 1) === b.slice(i + 1) ||
            (a[i] === b[i + 1] && a[i + 1] === b[i] && a.slice(i + 2) === b.slice(i + 2));
    }

    const tokens = /--[^\n]*|\/\*[\s\S]*?(?:\*\/|$)|'(?:''|[^'])*(?:'|$)|"(?:""|[^"])*(?:"|$)|`[^`]*(?:`|$)|\[[^\]]*(?:\]|$)|[\p{L}_][\p{L}\d_$]*|\S/gu;
    const kind = monaco.languages.CompletionItemKind;
    const tableItems = tables.map(name => ({ name, kind: kind.Class, detail: 'Table' }));
    const keywordItems = [...new Set([...keywords, 'BY', 'OR', 'ON', 'IN', 'IS', 'AS', 'ALL', 'USING'])]
        .map(name => ({ name, kind: kind.Keyword, detail: 'SQL keyword' }));
    const columnItems = columns.map(name => ({ name, kind: kind.Field,
        detail: schema.filter(t => t.columns.includes(name)).map(t => t.table).join(', ') }));

    function complete(source, position) {
        if (source !== model || model.getValueLength() > 10000) return;
        const offset = model.getOffsetAt(position);
        const sql = model.getValue();
        const words = [];
        for (const token of sql.matchAll(tokens)) {
            if (token.index >= offset) break;
            const text = token[0];
            const comment = text.startsWith('--') || text.startsWith('/*');
            if (comment || /^['"`\[]/.test(text)) {
                if (token.index + text.length >= offset) return;
                continue;
            }
            if (text === ';') words.length = 0;
            else words.push(token);
        }
        const last = words.at(-1);
        const typing = last && /^[A-Za-z_]/.test(last[0]) && last.index + last[0].length >= offset;
        const current = typing ? words.pop() : null;
        const before = words.at(-1)?.[0].toUpperCase();
        const prefix = current ? sql.slice(current.index, offset).toUpperCase() : '';
        const start = current ? model.getPositionAt(current.index).column : position.column;
        const range = new monaco.Range(position.lineNumber, start, position.lineNumber, start + (current?.[0].length ?? 0));
        let items = [...keywordItems, ...columnItems, ...tableItems];
        if (before === 'FROM' || before === 'JOIN') items = tableItems;
        else if (before === '.') {
            const qualifier = words.at(-2)?.[0].toUpperCase();
            const table = schema.find(t => t.table.toUpperCase() === qualifier);
            items = table ? columnItems.filter(c => table.columns.includes(c.name)) : columnItems;
        }
        const suggestions = [];
        for (const item of items) {
            const name = item.name.toUpperCase();
            const correction = !name.startsWith(prefix);
            if (correction && (prefix.length < 3 || name.length < 4 || known.has(prefix) || !near(prefix, name))) continue;
            if (current && name === prefix && current[0].length === prefix.length) continue;
            suggestions.push({
                label: { label: item.name, description: item.detail }, kind: item.kind,
                insertText: item.name, range, filterText: correction ? prefix : item.name,
                sortText: (correction ? '1' : '0') + name
            });
        }
        return { suggestions };
    }
    const provider = monaco.languages.registerCompletionItemProvider('sql', { provideCompletionItems: complete });
    let suggestTimer;
    editor.onDidType(text => {
        clearTimeout(suggestTimer);
        if (!/[\w.]$/.test(text) && !(/\s$/.test(text) && /\b(FROM|JOIN)\s+$/i.test(
            model.getLineContent(editor.getPosition().lineNumber).slice(0, editor.getPosition().column - 1)))) return;
        const cursor = editor.getPosition();
        suggestTimer = setTimeout(() => {
            if (editor.hasTextFocus() && cursor.equals(editor.getPosition()) && complete(model, cursor)?.suggestions.length) {
                editor.trigger('sql', 'editor.action.triggerSuggest', {});
            }
        }, 120);
    });
    editor.onKeyDown(event => { if (event.keyCode === monaco.KeyCode.Escape) clearTimeout(suggestTimer); });
    editor.onDidDispose(() => { clearTimeout(suggestTimer); clearTimeout(timer); provider.dispose(); });

    function check() {
        const sql = model.getValue();
        const markers = [];
        let previous = '';
        const aliases = new Set();
        for (const match of sql.length <= 10000 ? sql.matchAll(tokens) : []) {
            const word = match[0];
            if (word.startsWith('--') || word.startsWith('/*')) continue;
            const upper = word.toUpperCase();
            const before = previous;
            previous = upper;
            if (before === 'AS') aliases.add(upper);
            if (!/^[A-Z_][A-Z_0-9]{2,63}$/.test(upper) || aliases.has(upper) || known.has(upper)) continue;
            const options = before === 'FROM' || before === 'JOIN' ? tables
                : before === '.' ? columns : [...keywords, ...columns];
            const choices = options.filter(name => name.length >= 4 && near(upper, name.toUpperCase()));
            if (choices.length !== 1) continue;
            const replacement = choices[0];
            const start = model.getPositionAt(match.index);
            const range = new monaco.Range(start.lineNumber, start.column, start.lineNumber, start.column + word.length);
            const message = `Did you mean ${replacement}?`;
            markers.push({ ...range, severity: monaco.MarkerSeverity.Error, message });
            if (markers.length === 20) break;
        }
        monaco.editor.setModelMarkers(model, 'sql-spelling', markers);
    }
    let timer;
    editor.onDidChangeModelContent(() => {
        clearTimeout(timer);
        timer = setTimeout(check, 350);
    });
    check();
}
