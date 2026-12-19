const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const { once } = require('node:events');
const { randomUUID } = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require(process.env.PLAYWRIGHT_CORE || 'playwright-core');
const solution = require('../NullEvidence/GameContent/Cases/Case001/Solution.json');
const cwd = path.resolve(__dirname, '../NullEvidence/obj/qa/published');
const folder = 'App_Data/' + randomUUID();
let server, browser;
function unlocks() {
    const { DatabaseSync } = require('node:sqlite');
    const db = new DatabaseSync(path.join(cwd, folder, 'game.db'), { readOnly: true });
    try {
        return db.prepare('SELECT CaseId, UnlockSource FROM PlayerCaseUnlocks WHERE PlayerId=1 ORDER BY CaseId')
            .all().map(row => `${row.CaseId}:${row.UnlockSource}`);
    } finally { db.close(); }
}
async function start() {
    server = spawn('dotnet', ['NullEvidence.dll', '--urls', 'http://127.0.0.1:0',
        '--DatabasePaths:GameSystem', `${folder}/game.db`, '--DatabasePaths:Case001', `${folder}/case.db`,
        '--DatabasePaths:Case002', `${folder}/rail.db`, '--DatabasePaths:Case003', `${folder}/basic.db`],
        { cwd, env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Production' } });
    server.stderr.pipe(process.stderr);
    return new Promise((resolve, reject) => {
        const timeout = setTimeout(() => reject(new Error('Startup timed out')), 20000);
        server.stdout.on('data', chunk => {
            const url = String(chunk).match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
            if (url) { clearTimeout(timeout); resolve(url[1]); }
        });
        server.once('exit', () => { clearTimeout(timeout); reject(new Error('Server exited')); });
    });
}
async function stop() {
    if (server && server.exitCode === null && !server.killed) {
        const done = once(server, 'exit');
        server.kill();
        await done;
    }
}
function verifyRailway() {
    const { DatabaseSync } = require('node:sqlite');
    const db = new DatabaseSync(path.join(cwd, folder, 'rail.db'), { readOnly: true });
    try {
        const spec = require('../NullEvidence/GameContent/Cases/Case002/Solution.json');
        const tables = db.prepare("SELECT name FROM sqlite_schema WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name").all();
        assert.equal(tables.length, 16);
        const counts = tables.map(({name}) => db.prepare(`SELECT count(*) AS n FROM [${name}]`).get().n);
        assert(counts.every(n => n > 0));
        assert.equal(new Set(spec.suspectIds).size, 8);
        assert(spec.suspectIds.includes(spec.culpritId));
        for (const id of spec.suspectIds) assert(db.prepare('SELECT 1 FROM WitnessStatements WHERE WitnessId=?').get(Number(id.slice(1))));
        for (const group of spec.proofGroups) {
            for (const key of group.alternatives.flat()) {
                const [table, row] = key.split(':');
                assert(tables.some(t => t.name === table));
                assert(db.prepare(`SELECT 1 FROM [${table}] WHERE rowid=?`).get(Number(row)));
            }
        }
        assert.equal(db.prepare(`SELECT count(*) AS n FROM PassengerJourneys j
            JOIN TicketTransactions t ON j.EntryId=t.TransactionId
            JOIN TrainSchedules a ON j.BoardingStopId=a.StopId JOIN TrainSchedules b ON j.ExpectedStopId=b.StopId
            LEFT JOIN TicketTransactions x ON j.ExitId=x.TransactionId
            WHERE a.RouteId<>b.RouteId OR a.ServiceDate<>b.ServiceDate OR a.StopOrder>=b.StopOrder
            OR t.ScannedAt>a.ActualAt OR t.StationId<>a.StationId OR t.ScanType<>'Entry'
            OR x.ScannedAt<b.ActualAt OR x.CardId<>t.CardId OR x.StationId<>b.StationId OR x.ScanType<>'Exit'`).get().n, 0);
        assert.equal(db.prepare(`SELECT count(*) AS n FROM TicketTransactions a JOIN TicketTransactions b USING(CardId)
            JOIN Stations s ON b.StationId=s.StationId JOIN LostAndFound l ON l.CardId=b.CardId AND l.BatchCode=b.BatchCode
            WHERE a.TransactionId=9009 AND date(a.ScannedAt,'+3 days')=date(b.ScannedAt)
            AND s.ClosedToPassengersFrom < b.ScannedAt AND l.FoundAt BETWEEN a.ScannedAt AND b.ScannedAt`).get().n, 1);
        console.log('Railway archive:', tables.length, 'tables,', counts.reduce((a,b) => a+b), 'records');
        return counts;
    } finally { db.close(); }
}
async function test() {
    assert(!fs.existsSync(path.join(cwd, 'GameContent/Cases/Case002/Solution.json')));
    assert(!fs.existsSync(path.join(cwd, 'GameContent/Cases/Case001/Solution.json')));
    assert(!fs.existsSync(path.join(cwd, 'GameContent/Cases/Case003/Solution.json')));
    assert(fs.existsSync(path.join(cwd, 'wwwroot/lib/monaco-editor/vs/basic-languages/sql/sql.js')));
    const url = await start();
    assert.deepEqual(unlocks(), []);
    const initialRailway = verifyRailway();
    browser = await chromium.launch({ channel: 'msedge', headless: true });
    const context = await browser.newContext({ viewport: { width: 1366, height: 768 } });
    const page = await context.newPage();
    page.setDefaultTimeout(8000);
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    page.on('response', r => { if (r.status() >= 400) console.log(r.status(), new URL(r.url()).pathname); });
    const el = s => page.locator(s);
    const click = text => page.getByText(text, { exact: false }).first().click();
    async function checkWidth() {
        assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth + 1), `Horizontal overflow: ${page.url()}`);
    }
    async function run(sql) {
        await page.waitForSelector('.monaco-editor');
        await page.keyboard.press('Alt+q');
        await page.keyboard.press('Control+a');
        await page.keyboard.insertText(sql);
        const response = page.waitForResponse(r => r.url().includes('/Query/Execute'));
        await page.keyboard.press('Control+Enter');
        assert.equal((await response).status(), 200);
        await page.waitForSelector('#execute:enabled');
    }
    await page.emulateMedia({ reducedMotion: 'no-preference' });
    await page.setViewportSize({ width: 320, height: 720 });
    await page.goto(url);
    const favicon = await el('link[rel="icon"]').getAttribute('href');
    assert(favicon.includes('images/null-evidence.svg'));
    const iconResponse = await page.request.get(new URL(favicon, url).href);
    assert.equal(iconResponse.status(), 200);
    assert.match(iconResponse.headers()['content-type'], /image\/svg\+xml/);
    await el('#welcome[open]').waitFor();
    assert(await el('#welcome').evaluate(d => d.scrollWidth <= d.clientWidth));
    await el('#welcome').waitFor({ state: 'hidden' });
    await page.reload();
    assert.equal(await el('#welcome').isVisible(), false);
    await page.setViewportSize({ width: 1366, height: 768 });
    const firstVisit = async reducedMotion => {
        const tab = await page.context().newPage();
        await tab.emulateMedia({ reducedMotion });
        await tab.goto(url);
        return tab;
    };
    const skip = await firstVisit('no-preference');
    await skip.locator('#welcome button').click();
    assert.equal(await skip.locator('#welcome').isVisible(), false);
    await skip.close();
    const quiet = await firstVisit('reduce');
    assert.equal(await quiet.locator('#welcome').isVisible(), false);
    await quiet.close();
    await page.getByRole('button', { name: 'Switch to day mode' }).click();
    const checkDay = async tab => {
        assert.equal(await tab.locator('html').getAttribute('data-theme'), 'day');
        assert.equal(await tab.locator('body').evaluate(e => getComputedStyle(e).colorScheme), 'light');
    };
    await checkDay(page);
    await click('Investigator Profile');
    await checkDay(page);
    assert.equal(await el('#xp').innerText(), '0 XP');
    assert.equal(await el('#rank').innerText(), 'Rookie Detective');
    const earned = () => el('.achievements .earned h3').allTextContents();
    assert.deepEqual(await earned(), []);
    const medalFill = name => el('.achievements li').filter({ hasText: name }).locator('.medal svg')
        .evaluate(node => getComputedStyle(node).getPropertyValue('--filled').trim());
    assert.equal(await el('.achievements .medal').count(), 6);
    assert.equal(await medalFill('Evidence Collector'), '0%');
    assert.equal(await el('.achievements progress').count(), 6);
    assert.equal(await el('.career-history article').count(), 0);
    await click('Main menu');
    await click('Settings');
    await checkDay(page);
    await el('#DisplayName').fill('Detective Quinn');
    await el('#accent-Emerald').check();
    assert.equal(await el('html').getAttribute('data-accent'), 'Emerald');
    await el('#ReducedMotion').check();
    await click('SQL editor');
    await el('#EditorFontSize').fill('18');
    await el('#HideLineNumbers').check();
    await el('#DisableWrap').check();
    assert.equal(await el('#preview').evaluate(e => getComputedStyle(e).fontSize), '18px');
    await page.setViewportSize({ width: 320, height: 720 });
    await checkWidth();
    await click('Audio');
    assert.equal(await el('#AmbientRain').isChecked(), false);
    await el('#AmbientRain').check();
    await el('#SoundEffects').check();
    await el('#Volume').fill('12');
    await click('Preview chime');
    await checkWidth();
    await page.setViewportSize({ width: 1366, height: 768 });
    assert.equal(await el('#changes').textContent(), 'Unsaved changes');
    await click('Save settings');
    await el('.menu').waitFor();
    assert.equal(await el('html').getAttribute('data-accent'), 'Emerald');
    await click('Investigator Profile');
    await el('.stamp:text("Detective Quinn")').waitFor();
    await click('Main menu');
    await click('Settings');
    assert.equal(await el('#Volume').inputValue(), '12');
    assert(await el('#AmbientRain').isChecked());
    assert(await el('#SoundEffects').isChecked());
    await click('Restore defaults');
    assert.equal(await el('#Volume').inputValue(), '35');
    assert.equal(await el('#DisplayName').inputValue(), 'Detective');
    await click('Main menu');
    console.log('Settings previews, profile name, persistence and unsaved defaults passed');
    const still = await firstVisit('no-preference');
    assert.equal(await still.locator('#welcome').isVisible(), false);
    await still.close();
    console.log('Welcome animation, auto-entry, skip, repeat visits and reduced motion passed');
    await click('New Investigation');
    await el('h1:text("Select difficulty")').waitFor();
    await checkDay(page);
    assert.equal(await el('.level').count(), 3);
    assert.deepEqual(await el('.level h2').allTextContents(), ['BASIC', 'MODERATE', 'HARD']);
    assert.deepEqual(await el('.level dd:last-of-type').allTextContents(), ['Low', '1 of 1', 'Medium', '0 of 1', 'High', '0 of 1']);
    for (const [width, columns] of [[320, 1], [768, 2], [1366, 3]]) {
        await page.setViewportSize({ width, height: 768 });
        await checkWidth();
        assert.equal(await el('.levels').evaluate(grid => getComputedStyle(grid).gridTemplateColumns.split(' ').length), columns);
    }
    const viewLevel = level => page.getByRole('link', { name: `View cases: ${level}` }).click();
    await viewLevel('Basic');
    await checkDay(page);
    await el('.available h2:text("The Missing Record")').waitFor();
    assert.equal(await el('.folder .action').count(), 1);
    await click('Select difficulty');
    await viewLevel('Hard');
    await el('.locked p:text("Complete Case 002")').waitFor();
    assert.equal(await el('.folder').count(), 1);
    await click('Select difficulty');
    await click('Main menu');
    await click('Case Files');
    assert.equal(await el('.folder').count(), 3);
    await page.waitForSelector('.locked p:text("Complete Case 002")');
    await page.setViewportSize({ width: 320, height: 720 });
    const filters = el('.case-filters');
    assert.equal(await filters.locator('a').count(), 4);
    for (const [label, numbers] of [['BASIC', ['Case 001']], ['MODERATE', ['Case 002']], ['HARD', ['Case 003']], ['All cases', ['Case 001', 'Case 002', 'Case 003']]]) {
        await filters.getByText(label, { exact: true }).click();
        assert.equal(await filters.locator('[aria-current="page"]').textContent(), label);
        assert.deepEqual(await el('.case-heading span:first-child').allTextContents(), numbers);
        assert.equal(await el('.locked .action').count(), 0);
        await checkWidth();
    }
    assert.deepEqual(await el('.difficulty-badge').allTextContents(), ['Basic', 'Moderate', 'Hard']);
    assert.deepEqual(await el('.case-state span:first-child').allTextContents(), ['Available', 'Locked', 'Locked']);
    await page.setViewportSize({ width: 1366, height: 768 });
    console.log('Case Files filters, display numbers and locked state passed');
    for (const route of ['/Case/Introduction/002', '/play/002/Investigation/Workstation', '/play/002/Accusation',
        '/play/002/evidence', '/play/001/Investigation/Workstation', '/Case/Introduction/001', '/Investigation/Workstation', '/play/999/Evidence']) {
        assert.equal((await page.request.get(url + route)).status(), 404);
    }
    await click('Open briefing');
    assert.equal(await el('.briefing details').count(), 3);
    await checkDay(page);
    const basicToken = await el('input[name=__RequestVerificationToken]').first().inputValue();
    assert.equal((await page.request.post(url + '/Case/Start/001', { form: { __RequestVerificationToken: basicToken } })).status(), 404);
    await click('BEGIN INVESTIGATION');
    await el('#dispatch-M01').waitFor();
    await checkDay(page);
    await el('#editor .monaco-editor.vs').waitFor();
    const themeTab = await firstVisit('reduce');
    await checkDay(themeTab);
    await themeTab.locator('#theme-toggle').click();
    await el('#editor .monaco-editor.vs-dark').waitFor();
    await themeTab.close();
    await page.bringToFront();
    console.log('Shared day theme, navigation and cross-tab Monaco sync passed');
    assert.equal(await el('link[rel="icon"]').getAttribute('href'), favicon);
    for (const panel of ['files', 'feed']) {
        const toggle = el(`[data-panel="${panel}"]`);
        await toggle.click();
        assert.equal(await toggle.getAttribute('aria-expanded'), 'false');
        assert(await el('#' + panel).isHidden());
        assert(await el('#unread').isVisible());
        await toggle.click();
        assert(await el('#' + panel).isVisible());
    }
    console.log('SVG favicon, both panel toggles and unread badge passed');
    assert.equal(await el('.goal-count').textContent(), '0 / 3');
    assert.equal(await el('.goal-complete:visible').count(), 0);
    const basicId = await el('#editor').getAttribute('data-save');
    await el('.monaco-editor').waitFor();
    assert(await page.evaluate(async () => (await document.fonts.load('400 16px Poppins')).length > 0));
    assert.match(await el('body').evaluate(e => getComputedStyle(e).fontFamily), /Poppins/);
    assert.match(await el('.monaco-editor .view-lines').evaluate(e => getComputedStyle(e).fontFamily), /Consolas/);
    await page.keyboard.press('Alt+q');
    const suggestions = el('.suggest-widget.visible .monaco-list-row');
    const option = name => suggestions.filter({ hasText: name }).first();
    await page.keyboard.type('Selct');
    await el('.monaco-editor .squiggly-error').first().waitFor();
    await option('SELECT').waitFor();
    assert((await option('SELECT').boundingBox()).y > (await el('.view-lines .view-line').first().boundingBox()).y);
    await page.keyboard.press('Tab');
    await page.keyboard.type(' FullNme');
    await option('FullName').click();
    await page.keyboard.type(' FROM ');
    await option('Employees').waitFor();
    assert.equal(await option('Stations').count(), 0);
    await page.keyboard.type('Employes');
    await option('Employees').waitFor();
    await page.keyboard.press('Enter');
    await page.keyboard.type(" WHERE FullName = 'Selct' -- Employes");
    await el('.monaco-editor .squiggly-error').first().waitFor({ state: 'detached' });
    assert.equal(await page.evaluate(() => monaco.editor.getModels()[0].getValue()), "SELECT FullName FROM Employees WHERE FullName = 'Selct' -- Employes");
    for (const type of ['copy', 'cut', 'paste']) {
        assert(await el('#editor .inputarea').evaluate((e, name) => !e.dispatchEvent(new ClipboardEvent(name, { bubbles: true, cancelable: true })), type));
        assert(await el('#feed textarea').evaluate((e, name) => e.dispatchEvent(new ClipboardEvent(name, { bubbles: true, cancelable: true })), type));
    }
    await page.keyboard.press('Control+v');
    await el('#status:text("Clipboard disabled")').waitFor();
    console.log('Poppins, SQL font, clipboard scope and SQL corrections passed');
    assert.equal(new URL(page.url()).pathname, '/play/003/Investigation/Workstation');
    assert.equal(await el('#files details[open] .nested').count(), 4);
    const deskIcons = el('#files svg:visible');
    assert.ok(await deskIcons.count() > 0);
    assert.deepEqual(await deskIcons.evaluateAll(icons => icons.filter(icon => {
        const { width, height } = icon.getBoundingClientRect();
        const style = getComputedStyle(icon);
        return width < 12 || width > 22 || height !== width || style.fill !== 'none' || style.stroke !== style.color;
    }).map(icon => icon.parentElement.textContent.trim())), [], 'Case desk icons must be compact outlines');
    await el('#hints > summary').click();
    assert.equal(await el('#hints .nested').count(), 3);
    for (const hint of await el('#hints .nested summary').all()) await hint.click();
    await page.setViewportSize({ width: 320, height: 720 });
    await el('[data-panel=files][aria-expanded=false]').click();
    await el('#hints .nested p').last().waitFor();
    await checkWidth();
    await page.setViewportSize({ width: 1366, height: 768 });
    await el('#hints > summary').click();
    await el('details:has(> .nested .review) > summary').first().click();
    for (let i = 0; i < 3; i++) {
        const button = el('.review').nth(i);
        await button.locator('../summary').click();
        await button.click();
        await el(`#dispatch-M0${5 + i}`).waitFor({ state: 'attached' });
    }
    await run('SELECT DISTINCT Department FROM Employees ORDER BY Department LIMIT 3');
    assert.equal(await el('#results tbody tr').count(), 3);
    const draftBeforeTheme = await page.evaluate(() => monaco.editor.getModels()[0].getValue());
    await page.getByRole('button', { name: 'Switch to day mode' }).click();
    await el('#editor .monaco-editor.vs').waitFor();
    assert.equal(await el('#results tbody tr').count(), 3);
    assert.equal(await page.evaluate(() => monaco.editor.getModels()[0].getValue()), draftBeforeTheme);
    assert.equal(await el('body').evaluate(e => getComputedStyle(e).colorScheme), 'light');
    await page.reload();
    await el('#editor .monaco-editor.vs').waitFor();
    assert.equal(await el('html').getAttribute('data-theme'), 'day');
    await page.getByRole('button', { name: 'Switch to night mode' }).click();
    await el('#editor .monaco-editor.vs-dark').waitFor();
    assert.equal(await el('body').evaluate(e => getComputedStyle(e).colorScheme), 'dark');
    console.log('Workstation theme switching, draft, results and persistence passed');
    assert.equal(await el('#feed .clues a').count(), 0);
    await run("SELECT * FROM Documents WHERE Classification = 'Confidential' AND Status = 'Missing'");
    await el('#dispatch-M02').waitFor();
    assert.equal(await el('.goal-count').textContent(), '1 / 3');
    assert.equal(await el('.goal-complete:visible').textContent(), '\u2713 Complete');
    await click('Final accusation');
    await el('input[name=SuspectId]').first().check();
    await el('input[value=B01]').check();
    await click('Submit accusation');
    await el('h1:text("Insufficient evidence")').waitFor();
    assert.equal(await el('#case-score').count(), 0);
    assert.deepEqual(unlocks(), []);
    await click('Continue investigation');
    await el('#dispatch-M08').waitFor();
    await run('SELECT * FROM DocumentActivity WHERE DocumentId = 204 ORDER BY ActivityTime');
    await run('SELECT * FROM Employees ORDER BY EmployeeId LIMIT 3');
    await run("SELECT * FROM ArchiveAccess WHERE AccessTime >= '2026-09-10 18:00' ORDER BY AccessTime");
    assert.equal(await el('[data-complete=yes]').count(), 3);
    await run('SELECT * FROM DocumentActivity WHERE DocumentId = 204 OR DocumentId = 206');
    assert.equal(await el('#feed .clues a').count(), 10);
    assert.equal(await el('.dispatch').count(), 8);
    await run('SELECT * FROM DocumentActivity');
    await page.reload();
    await el('#dispatch-M04').waitFor();
    assert.equal(await el('.goal-count').textContent(), '3 / 3');
    assert.equal(await el('.goal-complete:visible').count(), 3);
    assert.equal(await el('.review:disabled').count(), 3);
    assert.equal(await el('.dispatch').count(), 8);
    assert.equal(await el('#notes p').count(), 18);
    assert.deepEqual(unlocks(), []);
    await page.goto(url + '/Game/Profile');
    assert.deepEqual(await earned(), ['Evidence Collector']);
    assert.equal(await medalFill('Evidence Collector'), '100%');
    assert.equal(await el('#xp').innerText(), '0 XP');
    await page.goto(url + '/play/003/Investigation/Workstation');
    await el('#board').click();
    await el('#B10').waitFor();
    await el('#theme-toggle').click();
    await checkDay(page);
    await click('Final accusation');
    await checkDay(page);
    const basic = require('../NullEvidence/GameContent/Cases/Case003/Solution.json');
    const submitBasic = async id => {
        await el(`input[value="${id}"]`).check();
        for (let i = 1; i <= 8; i++) await el(`input[value=B0${i}]`).check();
        await click('Submit accusation');
    };
    await submitBasic(basic.suspectIds.find(id => id !== basic.culpritId));
    await el('h1:text("Accusation not sustained")').waitFor();
    await checkDay(page);
    await el('#theme-toggle').click();
    assert(!(await el('article').innerText()).includes(basic.method));
    assert.deepEqual(unlocks(), []);
    await click('Continue investigation');
    await el('#dispatch-M08').waitFor();
    assert.equal(await el('#notes p:text("Dispatch M08")').count(), 1);
    await click('Final accusation');
    await submitBasic(basic.culpritId);
    await el('h1:text("Case closed")').waitFor();
    assert((await el('article').innerText()).includes(basic.closingMessage));
    assert.match(await el('#case-score').innerText(), /^90\/100/);
    await click('Investigator Profile');
    assert.equal(await el('#rank').innerText(), 'Field Investigator');
    assert.equal(await el('#xp').innerText(), '90 XP');
    assert.deepEqual(await earned(), ['First Case Solved', 'Evidence Collector']);
    assert.equal(await el('progress[aria-label="Perfect Deduction"]').getAttribute('value'), '90');
    assert.equal(await medalFill('Perfect Deduction'), '90%');
    assert.equal(await medalFill('Master Detective'), '75%');
    assert.equal(await medalFill('Second Look'), '50%');
    await el('.career-history a').click();
    await el('#case-score').waitFor();
    assert.deepEqual(unlocks(), ['001:Progression']);
    console.log('Basic hints, single-table solution, 10 clues, 3 objectives and Moderate unlock passed');
    await click('Main menu');
    await click('New Investigation');
    await viewLevel('Moderate');
    assert.equal(await el('.folder').count(), 1);
    await click('Open briefing');
    const csrf = await el('input[name=__RequestVerificationToken]').first().inputValue();
    assert.equal((await page.request.post(url + '/Case/Start/002', { form: { __RequestVerificationToken: csrf } })).status(), 404);
    await click('BEGIN INVESTIGATION');
    await page.waitForSelector('#dispatch-D01');
    assert.equal(await el('#hints').count(), 0);
    const accessLogs = el('.schema .nested').filter({ has: el('summary:text("AccessLogs")') });
    await accessLogs.locator('summary').click();
    assert.deepEqual((await accessLogs.locator('.field:visible').allTextContents()).slice(0, 3)
        .map(text => text.trim().replace(/\s+/g, ' ')), [
        'AccessId (PK, INTEGER, NOT NULL)', 'EmployeeId (TEXT, NOT NULL)', 'DeviceId (TEXT, NULL)'
    ]);
    await accessLogs.locator('summary').click();
    assert.equal(new URL(page.url()).pathname, '/play/001/Investigation/Workstation');
    await el('header span:text("Case 002 / The Traitor Protocol")').waitFor();
    assert((await el('#query').getAttribute('action')).startsWith('/play/001/Query/Execute/'));
    await page.waitForSelector('.monaco-editor');
    assert.equal(await el('#editor').getAttribute('data-size'), '18');
    assert.equal(await el('#editor').getAttribute('data-lines'), 'off');
    assert.equal(await el('#editor').getAttribute('data-wrap'), 'off');
    await checkWidth();
    await el('#dispatch-D01 summary').click();
    await el('#dispatch-D01 button').click();
    await page.waitForSelector('#dispatch-D01:not(.unread)');
    await el('#feed textarea').fill('Compare the copies.');
    await page.reload();
    await page.waitForSelector('.monaco-editor');
    assert.equal(await el('#feed textarea').inputValue(), 'Compare the copies.');
    await el('#feed form button').click();
    await page.waitForSelector('#notes p:text("Compare the copies.")');
    await run('SELECT * FROM Employees');
    assert.equal(await el('#results tbody tr').count(), 6);
    const divider = el('#results-divider');
    const paneHeight = async selector => (await el(selector).boundingBox()).height;
    const originalHeight = await paneHeight('#results');
    const grip = await divider.boundingBox();
    await page.mouse.move(grip.x + grip.width / 2, grip.y + grip.height / 2);
    await page.mouse.down();
    await page.mouse.move(grip.x + grip.width / 2, grip.y + grip.height / 2 - 90, { steps: 6 });
    await page.mouse.up();
    const expanded = await paneHeight('#results');
    assert(expanded > originalHeight + 75);
    await el('[data-view=history]').click();
    assert(Math.abs(await paneHeight('#history') - expanded) < 3);
    await page.reload();
    await el('.monaco-editor').waitFor();
    assert(Math.abs(await paneHeight('#results') - expanded) < 6);
    await divider.press('ArrowDown');
    assert(await paneHeight('#results') < expanded);
    await divider.dblclick();
    assert(Math.abs(await paneHeight('#results') - originalHeight) < 3);
    console.log('Results drag, history, persistence, keyboard and reset passed');
    await run('SELECT e.EmployeeId, COUNT(s.ScheduleId) FROM Employees e LEFT JOIN EmployeeSchedules s ON s.EmployeeId = e.EmployeeId GROUP BY e.EmployeeId HAVING COUNT(s.ScheduleId) > 0');
    assert.equal(await el('#results tbody tr').count(), 6);
    await el('[data-view=history]').click();
    await el('.recall').first().click();
    console.log('Settings, dispatch, journal, Monaco, SQL and history passed');
    await run('SELECT FROM Employees');
    await page.waitForSelector('#results [role=alert]');
    await page.evaluate(() => monaco.editor.getModels()[0].setValue('WITH RECURSIVE seq(i) AS (VALUES(1) UNION ALL SELECT i+1 FROM seq) SELECT sum(i) FROM seq'));
    await el('#execute').click();
    await el('#cancel').click();
    await page.waitForSelector('#status:text("Cancelled")');
    await page.waitForTimeout(350);
    await el('#execute').click();
    await page.waitForSelector('#results [role=alert]:text("3 seconds")');
    await run('WITH RECURSIVE seq(i) AS (VALUES(1) UNION ALL SELECT i+1 FROM seq WHERE i<501) SELECT i FROM seq');
    assert.equal(await el('#results tbody tr').count(), 500);
    await el('#results .limit').waitFor();
    await page.setViewportSize({ width: 375, height: 812 });
    await checkWidth();
    await el('[data-panel=files][aria-expanded=false]').click();
    await el('#files').waitFor();
    await checkWidth();
    await page.setViewportSize({ width: 1366, height: 768 });
    console.log('Error rendering, cancellation and narrow workstation passed');
    await stop();
    await page.goto(await start());
    assert.deepEqual(verifyRailway(), initialRailway);
    await click('Continue Investigation');
    await page.waitForSelector('#notes p:text("Compare the copies.")');
    await page.waitForSelector('#dispatch-D01:not(.unread)');
    assert.equal(await el('#feed textarea').inputValue(), '');
    const priorHistory = await el('.recall').count();
    await run('SELECT * FROM FileTransfers;\nSELECT * FROM Documents;');
    assert.equal(await el('#results .result-grid table').count(), 2);
    assert.equal(await el('.recall').count(), priorHistory + 2);
    assert.equal(await el('#goal-timeline').getAttribute('data-complete'), 'yes');
    await el('#results summary').first().click();
    assert.equal(await el('#results table:visible').count(), 1);
    await run("SELECT 'a;b' AS value; -- comment ;\n SELECT 2 /* ; */; ;");
    assert.deepEqual(await el('#results td').allTextContents(), ['a;b', '2']);
    await run('SELECT 1; SELECT FROM Documents; SELECT 3;');
    assert.equal(await el('#results details').count(), 2);
    assert.equal(await el('#results [role=alert]').count(), 1);
    assert.equal(await el('#results td').textContent(), '1');
    await page.keyboard.press('Alt+q');
    await page.keyboard.press('Control+a');
    await page.keyboard.insertText('SELECT 1;\nSELECT 42;');
    await page.keyboard.press('Shift+Home');
    await el('#execute').click();
    await el('#results td:text("42")').waitFor();
    assert.equal(await el('#results table').count(), 1);
    console.log('Multiple results, history, evidence, quoted semicolons, error handling and selected SQL passed');
    for (const table of ['FileTransfers','AccessLogs','SecurityLogs','ArchivedRecords','FinancialTransactions','Messages','EmployeeSchedules']) await run('SELECT * FROM '+table);
    await page.waitForSelector('#feed .clues a:nth-child(21)');
    assert.equal(await el('[data-complete=yes]').count(),3);
    const notes = await el('#notes p').count();
    await run('SELECT * FROM Messages');
    assert.equal(await el('#notes p').count(), notes);
    await el('#board').click();
    await page.waitForSelector('.board');
    assert.equal(await el('.board article').count(),21);
    await el('.board summary').first().click();
    await el('.board details[open] a').first().click();
    await page.setViewportSize({ width: 375, height: 812 });
    await checkWidth();
    await click('Final accusation');
    await checkWidth();
    const suspect = () => el(`input[value="${solution.culpritId}"]`).check();
    await suspect();
    await click('Submit accusation');
    await page.waitForSelector('.validation-summary-errors');
    assert.equal(await el('[name=SuspectId]:checked').count(), 1);
    await el('[name=EvidenceIds]').first().check();
    await click('Submit accusation');
    await page.waitForSelector('h1:text("Insufficient evidence")');
    assert.deepEqual(unlocks(), ['001:Progression']);
    await click('Review accusation');
    await el(`input[name=SuspectId]:not([value="${solution.culpritId}"])`).first().check();
    for (const key of ['E002','E003','E008','E009','E010','E013']) await el(`input[value="${key}"]`).check();
    await click('Submit accusation');
    await page.waitForSelector('h1:text("Accusation not sustained")');
    assert.deepEqual(unlocks(), ['001:Progression']);
    await click('Review accusation');
    await suspect();
    for (const key of ['E002','E003','E008','E009','E010','E013']) await el(`input[value="${key}"]`).check();
    await click('Submit accusation');
    await page.waitForSelector('h1:text("Case closed")');
    await checkWidth();
    const closed = page.url();
    await click('Investigator Profile');
    assert.equal(await el('#rank').innerText(), 'Master Detective');
    assert.equal(await el('#xp').innerText(), '180 XP');
    assert.deepEqual(await earned(), ['First Case Solved', 'Evidence Collector', 'Master Detective']);
    assert.deepEqual(unlocks(), ['001:Progression', '002:Progression']);
    await page.goto(new URL('/Case/Difficulty', closed).href);
    assert.equal(await el('.level:has(#level-Hard) dd').last().innerText(), '1 of 1');
    await viewLevel('Hard');
    console.log('Difficulty layout, case lists, navigation and availability passed');
    await el('.folder:has-text("The Silent Platform") .action').click();
    await el('.rail-dossier').waitFor();
    assert.equal(await el('.briefing details').count(), 8);
    await checkWidth();
    await click('BEGIN INVESTIGATION');
    await el('#editor').waitFor();
    assert.equal(new URL(page.url()).pathname, '/play/002/Investigation/Workstation');
    await el('header span:text("Case 003 / The Silent Platform")').waitFor();
    await el('#dispatch-S01.unread').waitFor({ state: 'attached' });
    assert.equal(await el('.dispatch').count(), 1);
    assert.equal(await el('.review').count(), 8);
    assert.equal(await el('.recall, #feed .clues a').count(), 0);
    assert.equal(await el('a[href="/play/002/Accusation"]').count(), 1);
    assert.equal(await el('#feed h2:text("Missing person")').count(), 1);
    assert.equal(await el('#board').getAttribute('href'), '/play/002/Evidence');
    assert.equal(await el('#files ol li').count(), 4);
    assert.equal(await el('#files details[open] .nested').count(), 16);
    await checkWidth();
    await page.setViewportSize({ width: 1366, height: 768 });
    await el('#dispatch-S01 summary').click();
    await el('#dispatch-S01 button').click();
    await el('#dispatch-S01:not(.unread)').waitFor();
    await el('details:has(> .nested .review) > summary').first().click();
    for (let i = 0; i < 8; i++) {
        const review = el(`.review[data-suspect="P${102 + i}"]`);
        await review.locator('../summary').click();
        await review.click();
        await el(`#dispatch-S${14 + i}.unread`).waitFor({ state: 'attached' });
    }
    await page.keyboard.press('Alt+q');
    await page.keyboard.press('Control+a');
    await page.keyboard.type('SELECT * FROM Sta');
    await option('Stations').waitFor();
    assert.equal(await option('Employees').count(), 0);
    await page.keyboard.press('Escape');
    await run('SELECT Name FROM Stations ORDER BY StationId');
    assert.equal(await el('#results tbody tr').count(), 7);
    await run('SELECT * FROM Employees');
    await el('#results [role=alert]').waitFor();
    await el('#feed textarea').fill('Railway note');
    await el('#feed form button').click();
    await el('#notes p:text("Railway note")').waitFor();
    assert.equal((await page.request.get(new URL('/play/002/Accusation/Verdict', closed).href)).status(), 404);
    const railwayId = await el('#editor').getAttribute('data-save');
    const railwayToken = await el('#query input[name=__RequestVerificationToken]').inputValue();
    const syncRail = fields => page.request.post(new URL(`/play/002/Story/Sync/${railwayId}`, closed).href,
        { form: { __RequestVerificationToken: railwayToken, ...fields } });
    assert.deepEqual(await (await syncRail({})).json(), []);
    assert.deepEqual(await (await syncRail({ suspect: 'P102' })).json(), []);
    assert.equal((await syncRail({ suspect: 'EMP001' })).status(), 404);
    assert.equal(await el('header nav a svg').count(), 4);
    await el('header').getByRole('link', { name: 'Main menu' }).click();
    await click('Continue Investigation');
    await el('#notes p:text("Railway note")').waitFor();
    assert.equal(await el('#editor').getAttribute('data-save'), railwayId);
    await el('#dispatch-S01:not(.unread)').waitFor();
    assert.equal(await el('.dispatch.unread').count(), 8);
    assert.equal(await el('.review:disabled').count(), 8);
    assert.equal(await el('.recall').count(), 2);
    console.log('Railway statements, case isolation, journal and resume passed');
    await run('WITH stops AS (SELECT StationId, Name FROM Stations) SELECT Name, ROW_NUMBER() OVER (ORDER BY StationId) AS Sequence FROM stops');
    assert.equal(await el('#results tbody tr').count(), 7);
    assert.equal(await el('#hints').count(), 0);
    await run('SELECT JourneyId FROM PassengerJourneys WHERE JourneyId=9105');
    assert.equal(await el('#feed .clues a').count(), 0);
    assert.equal(await el('.dispatch').count(), 9);
    await run('SELECT j.JourneyId AS ref, j.EntryId, j.Carriage, j.ExpectedStopId, j.ExitId FROM PassengerJourneys j JOIN TicketTransactions t ON j.EntryId=t.TransactionId WHERE j.ExitId IS NULL');
    await el('#discovery').waitFor();
    assert.equal(await el('#feed .clues a').count(), 1);
    await el('#dispatch-S02').waitFor();
    const legacy = new (require('node:sqlite').DatabaseSync)(path.join(cwd, folder, 'game.db'));
    try {
        legacy.prepare("DELETE FROM StoryEventProgress WHERE InvestigationId = upper(?) AND EventId = 'S02'").run(railwayId);
        legacy.prepare("DELETE FROM JournalEntries WHERE InvestigationId = upper(?) AND Body LIKE 'Dispatch S02 %'").run(railwayId);
    } finally { legacy.close(); }
    await page.reload();
    assert(!(await el('#prior-dispatches').textContent()).includes('S02'));
    await el('#dispatch-S02.unread').waitFor();
    assert.equal(await el('#notes p:text("Dispatch S02")').count(), 1);
    const alternate = process.env.RAIL_PATH === 'alternate';
    const pathQueries = [
        'TicketTransactions WHERE TransactionId IN (9009,9010)', 'LostAndFound WHERE ItemId=9202',
        'TrainSchedules WHERE StopId=2123', 'StaffSchedules WHERE ShiftId=8033',
        'WitnessStatements WHERE StatementId IN (9405,9409,9410)',
        alternate ? 'IncidentReports WHERE IncidentId IN (9706,9707)' : 'IncidentReports WHERE IncidentId IN (9702,9704,9705,9706,9707)',
        alternate ? 'ArchivedRecords WHERE ArchiveId IN (9802,9803,9804,9806,9807)' : 'Messages WHERE MessageId IN (9504,9513)',
        'Messages WHERE MessageId=9506', alternate ? 'FinancialTransactions WHERE PaymentId=9603' : 'FinancialTransactions WHERE PaymentId=9605'
    ];
    for (const source of pathQueries) await run('SELECT * FROM ' + source);
    assert.equal(await el('[data-complete=yes]').count(), 4);
    for (const id of ['S03', 'S05', 'S08', 'S10', 'S11', 'S12', 'S13'])
        assert.equal(await el('#dispatch-' + id).count(), 1);
    for (const table of ['Stations','TicketTransactions','TrainSchedules','LostAndFound','IncidentReports','ArchivedRecords','WitnessStatements','StaffSchedules','Messages','FinancialTransactions','MissingPersonReports']) {
        await run('SELECT * FROM '+table+' ORDER BY 1 DESC');
    }
    assert.equal(await el('#feed .clues a').count(), 36);
    const dispatchCount = await el('.dispatch').count();
    assert.equal(dispatchCount, 21);
    const railwayNotes = 1 + 36 + dispatchCount;
    assert.equal(await el('#notes p').count(), railwayNotes);
    await run('SELECT * FROM ArchivedRecords');
    assert.equal(await el('#notes p').count(), railwayNotes);
    await page.reload();
    await page.waitForSelector('#editor');
    await el('#dispatch-S09').waitFor();
    assert.equal(await el('.dispatch').count(), dispatchCount);
    assert.equal(await el('[data-complete=yes]').count(), 4);
    await el('#board').click();
    await el('.board').waitFor();
    assert.equal(await el('.board article').count(), 36);
    assert.equal(await el('.entry').count(), railwayNotes);
    assert.equal(await el('a[href="/play/002/Accusation"]').count(), 1);
    assert((await el('#R02').innerText()).includes('Not recorded (NULL)'));
    const sources = new Map(await el('.board code').evaluateAll(nodes => nodes.map(node =>
        [node.textContent.replace(' #', ':'), node.closest('article').id])));
    const rail = require('../NullEvidence/GameContent/Cases/Case002/Solution.json');
    for (const group of rail.proofGroups)
        for (const key of group.alternatives.flat()) assert(sources.has(key));
    await el('.board summary').first().click();
    await el('.board details[open] a').first().click();
    await page.setViewportSize({ width: 375, height: 812 });
    await checkWidth();
    console.log('Railway 36 clues, 4 objectives, proof sources and duplicate prevention passed:', alternate ? 'alternate' : 'primary');
    await click('Final accusation');
    await checkWidth();
    assert.equal(await el('[name=SuspectId]').count(), 8);
    assert.equal(await el('[name=EvidenceIds]').count(), 36);
    const proof = rail.proofGroups.flatMap(group => group.alternatives[alternate ? 1 : 0]).map(key => sources.get(key));
    const submitRail = async (person, keys, outcome) => {
        await el(`input[value="${person}"]`).check();
        for (const key of keys) await el(`input[value="${key}"]`).check();
        await click('Submit accusation');
        await el(`h1:text("${outcome}")`).waitFor();
        assert(new URL(page.url()).pathname.startsWith('/play/002/Accusation/Verdict/'));
        if (outcome !== 'Case closed') {
            assert.equal(await el('dl, h2:text("Final dispatch")').count(), 0);
            assert(!(await el('body').innerText()).includes(rail.method));
        }
    };
    await submitRail(rail.culpritId, proof.slice(1), 'Insufficient evidence');
    await click('Review accusation');
    await submitRail(rail.suspectIds.find(id => id !== rail.culpritId), proof, 'Accusation not sustained');
    await click('Continue investigation');
    await el('#dispatch-S22').waitFor({ state: 'attached' });
    assert.equal(await el('#notes p:text("Dispatch S22")').count(), 1);
    await click('Final accusation');
    await submitRail(rail.culpritId, proof, 'Case closed');
    await checkWidth();
    assert.equal(await el('dl dt').count(), Object.keys(rail.timelineLocal).length);
    assert((await el('article').innerText()).includes(rail.closingMessage));
    const railClosed = page.url();
    await click('Case briefing and replay');
    await click('Review closed case and reconstruction');
    await el('h2:text("Final dispatch")').waitFor();
    await click('Case briefing and replay');
    await click('REOPEN INVESTIGATION');
    await el('#dispatch-S01').waitFor({ state: 'attached' });
    assert.notEqual(await el('#editor').getAttribute('data-save'), railwayId);
    assert.equal(await el('#feed .clues a, .recall, #dispatch-S22, .review:disabled').count(), 0);
    await page.goto(railClosed);
    await el('h2:text("Final dispatch")').waitFor();
    console.log('Railway verdicts, closing dispatch and replay passed');
    await page.goto(closed);
    await click('Case briefing and replay');
    await click('REOPEN INVESTIGATION');
    await page.waitForSelector('#editor');
    assert.equal(await el('#notes p:text("Railway note"), .recall').count(), 0);
    assert.equal(await el('#feed .clues a').count(),0);
    await page.setViewportSize({ width: 1366, height: 768 });
    await el('#dispatch-D01').waitFor({ state: 'attached' });
    const replayIds = new Map();
    async function saveReplay(id) {
        replayIds.set(id, await el('#editor').getAttribute('data-save'));
        assert.equal(await el('#feed textarea').inputValue(), '');
        await el('#feed textarea').fill(`Saved ${id}`);
        await el('#feed form button').click();
        await el(`#notes p:text("Saved ${id}")`).waitFor();
        await el('#feed textarea').fill(`Draft ${id}`);
        await el('.monaco-editor').waitFor();
        await page.evaluate(value => monaco.editor.getModels()[0].setValue(value), `SELECT '${id}'`);
    }
    await saveReplay('001');
    await click('Briefing');
    await click('Case files');
    assert.deepEqual(await el('.case-state span:first-child').allTextContents(), ['Completed', 'Replay in progress', 'Replay in progress']);
    assert.deepEqual(await el('.case-state span:last-child').allTextContents(), ['Solved', 'Solved', 'Solved']);
    for (const width of [320, 768, 1024, 1366]) {
        await page.setViewportSize({ width, height: 800 });
        await checkWidth();
    }
    await click('Resume Case 003');
    await el('#dispatch-S01').waitFor();
    await saveReplay('002');
    await click('Settings');
    assert.equal(await el('a:text("Back to Case 003")').getAttribute('href'), '/play/002/Investigation/Workstation');
    await click('SQL editor');
    await el('#EditorFontSize').fill('19');
    await click('Save settings');
    for (const id of ['002', '001']) {
        await el('.monaco-editor').waitFor();
        assert.equal(await el('#editor').getAttribute('data-save'), replayIds.get(id));
        assert.equal(await el('#editor').getAttribute('data-size'), '19');
        assert.equal(await el('#feed textarea').inputValue(), `Draft ${id}`);
        assert.equal(await el('#notice').innerText(), 'Unsaved draft restored');
        assert.equal(await page.evaluate(() => monaco.editor.getModels()[0].getValue()), `SELECT '${id}'`);
        await click('Briefing');
        await click('Review closed case and reconstruction');
        assert(new URL(page.url()).pathname.startsWith(`/play/${id}/Accusation/Verdict`));
        await click('Case briefing and replay');
        await click('Case files');
        if (id === '002') await click('Resume Case 002');
    }
    await stop();
    const restarted = await start();
    assert.deepEqual(unlocks(), ['001:Progression', '002:Progression']);
    await page.goto(restarted);
    await click('Continue Investigation');
    for (const id of ['002', '001']) {
        await el(`#notes p:text("Saved ${id}")`).waitFor();
        assert.equal(await el('#editor').getAttribute('data-save'), replayIds.get(id));
        assert.equal(await el('#notes p:text("Saved ")').count(), 1);
        assert.equal(await el('#notes p:text("Draft ")').count(), 0);
        assert.equal(await el('#feed .clues a, .recall').count(), 0);
        await page.setViewportSize({ width: 320, height: 720 });
        await checkWidth();
        await page.setViewportSize({ width: 1366, height: 768 });
        if (id === '002') {
            await page.goto(restarted + '/Case');
            await click('Resume Case 002');
        }
    }
    console.log('Two active replays, settings return, draft isolation, responsive layouts and restart passed');
    await page.goto(restarted + '/Game/Profile');
    assert.equal(await el('#xp').innerText(), '270 XP');
    assert.deepEqual(await earned(), ['First Case Solved', 'Evidence Collector', 'Master Detective', 'Across the Ranks']);
    assert.equal(await el('.career-history article').count(), 3);
    await page.setViewportSize({ width: 320, height: 720 });
    await checkWidth();
    await page.setViewportSize({ width: 1366, height: 768 });
    await page.goto(restarted + '/Case/Introduction/003');
    await click('REOPEN INVESTIGATION');
    await el('#dispatch-M01').waitFor();
    assert.notEqual(await el('#editor').getAttribute('data-save'), basicId);
    assert.equal(await el('#feed .clues a, .recall, #dispatch-M08').count(), 0);
    for (const table of ['Employees', 'Documents', 'ArchiveAccess', 'DocumentActivity']) await run('SELECT * FROM ' + table);
    await click('Final accusation');
    await submitBasic(basic.culpritId);
    await el('#case-score').waitFor();
    assert.match(await el('#case-score').innerText(), /^100\/100/);
    await click('Investigator Profile');
    assert.equal(await el('#xp').innerText(), '280 XP');
    assert.deepEqual(await earned(), ['First Case Solved', 'Evidence Collector', 'Perfect Deduction', 'Master Detective', 'Across the Ranks', 'Second Look']);
    assert.equal(await el('.achievements progress').count(), 0);
    console.log('All six achievements, active evidence, restart and perfect replay passed');
    assert.equal(await el('.career-history article').count(), 4);
    assert.equal(await el('.career-history .stamp:text("Personal best")').count(), 3);
    console.log('Profile, rank, verdict scores, history and best-only replay XP passed');
    assert.deepEqual(unlocks(), ['001:Progression', '002:Progression']);
    assert.deepEqual(errors, []);
    await stop();
    const { DatabaseSync } = require('node:sqlite');
    for (const name of ['case.db','game.db','rail.db','basic.db']) {
        const db = new DatabaseSync(path.join(cwd, folder, name), { readOnly: true });
        try {
            assert.equal(db.prepare('PRAGMA integrity_check').get().integrity_check, 'ok');
            assert.equal(db.prepare('PRAGMA foreign_key_check').all().length, 0);
        } finally { db.close(); }
    }
    console.log('All four database integrity checks passed');
    console.log('Restart, 21 clues, 3 objectives, board, verdicts and replay passed');
}
test().catch(e => { console.error(e); process.exitCode = 1; }).finally(async () => {
    await browser?.close();
    await stop();
    fs.rmSync(path.join(cwd, folder), { recursive: true, force: true });
});
