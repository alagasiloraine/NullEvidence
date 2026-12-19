const assert = require('node:assert/strict');
const { DatabaseSync } = require('node:sqlite');
const { spawn } = require('node:child_process');
const { once } = require('node:events');
const { randomUUID } = require('node:crypto');
const fs = require('node:fs');
const path = require('node:path');

const cwd = path.resolve(__dirname, '../NullEvidence/obj/qa/published');
// Generate with dotnet ef migrations script 0 InitialGameSystem --project NullEvidence -o NullEvidence/obj/qa/legacy.sql
const schema = fs.readFileSync(path.resolve(cwd, '../legacy.sql'), 'utf8');

async function migrate(state) {
    const folder = 'App_Data/' + randomUUID();
    const base = path.join(cwd, folder);
    const file = path.join(base, 'game.db');
    fs.mkdirSync(base, { recursive: true });
    let server, db;
    try {
        db = new DatabaseSync(file);
        db.exec(schema);
        if (state !== 'empty') db.exec("INSERT INTO Players VALUES (1, 'Detective', CURRENT_TIMESTAMP)");
        if (!['empty', 'profile'].includes(state)) {
            db.prepare('INSERT INTO Investigations VALUES (?, 1, ?, ?, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, ?)')
                .run(randomUUID().toUpperCase(), state === 'railway' ? '002' : '001',
                    state === 'completed' ? 'Completed' : 'Active', state === 'completed' ? new Date().toISOString() : null);
        }
        if (state === 'active') {
            db.exec(`
                INSERT INTO PlayerSettings (PlayerId, ReducedMotion, EditorFontSize) VALUES (1, 1, 18);
                INSERT INTO JournalEntries (InvestigationId, Body, CreatedUtc)
                    SELECT Id, 'Legacy journal marker', CURRENT_TIMESTAMP FROM Investigations;
                INSERT INTO QueryHistory (InvestigationId, SqlText, ExecutedUtc, DurationMs, RowCount, Truncated, Succeeded)
                    SELECT Id, 'SELECT * FROM FileTransfers', CURRENT_TIMESTAMP, 15, 1, 0, 1 FROM Investigations;
                INSERT INTO DiscoveredEvidence SELECT Id, 'E003', CURRENT_TIMESTAMP FROM Investigations;
                INSERT INTO ObjectiveProgress SELECT Id, 'timeline', CURRENT_TIMESTAMP FROM Investigations;
                INSERT INTO StoryEventProgress SELECT Id, 'D01', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP FROM Investigations;
            `);
        }
        const snapshot = () => ['Investigations', 'JournalEntries', 'QueryHistory', 'DiscoveredEvidence',
            'ObjectiveProgress', 'StoryEventProgress'].map(table => db.prepare(`SELECT * FROM ${table}`).all());
        const saves = snapshot();
        db.close();
        db = null;
        server = spawn('dotnet', ['NullEvidence.dll', '--urls', 'http://127.0.0.1:0',
            '--DatabasePaths:GameSystem', `${folder}/game.db`, '--DatabasePaths:Case001', `${folder}/case.db`,
            '--DatabasePaths:Case002', `${folder}/rail.db`, '--DatabasePaths:Case003', `${folder}/basic.db`], { cwd, timeout: 20000 });
        server.stderr.pipe(process.stderr);
        const origin = await new Promise((resolve, reject) => {
            server.stdout.on('data', chunk => {
                const match = String(chunk).match(/Now listening on: (http:\/\/127\.0\.0\.1:\d+)/);
                if (match) resolve(match[1]);
            });
            server.once('exit', () => reject(new Error('Startup failed')));
            server.once('error', reject);
        });
        db = new DatabaseSync(file, { readOnly: true });
        assert.deepEqual(snapshot(), saves);
        const grants = db.prepare('SELECT CaseId FROM PlayerCaseUnlocks WHERE PlayerId=1 ORDER BY CaseId').all();
        assert.deepEqual(grants.map(row => row.CaseId), ['completed', 'railway'].includes(state) ? ['001', '002'] : ['001']);
        assert.equal((await fetch(origin + '/Case/Introduction/003')).status, 200);
        assert.equal((await fetch(origin + '/Case/Introduction/001')).status, 200);
        assert.equal((await fetch(origin + '/Case/Introduction/002')).status, grants.length === 2 ? 200 : 404);
        if (state === 'active') {
            const settings = db.prepare('SELECT * FROM PlayerSettings WHERE PlayerId=1').get();
            assert.deepEqual([settings.ReducedMotion, settings.EditorFontSize, settings.AmbientRain, settings.SoundEffects, settings.Volume], [1, 18, 0, 0, 35]);
            const response = await fetch(origin + '/play/001/Investigation/Workstation', { redirect: 'manual' });
            assert.equal(response.status, 200);
            const html = await response.text();
            for (const marker of ['Legacy journal marker', 'SELECT * FROM FileTransfers', 'E003', 'goal-timeline', 'D01'])
                assert(html.includes(marker), `Missing migrated progress: ${marker}`);
            assert.deepEqual(snapshot(), saves);
        }
        assert.equal(db.prepare('PRAGMA foreign_key_check').all().length, 0);
        console.log('Legacy migration passed:', state);
    } finally {
        db?.close();
        if (server?.pid && server.exitCode === null && server.signalCode === null) {
            const done = once(server, 'exit');
            server.kill();
            await done;
        }
        fs.rmSync(base, { recursive: true, force: true });
    }
}

async function test() {
    for (const state of ['empty', 'profile', 'active', 'completed', 'railway']) await migrate(state);
}

test().catch(error => { console.error(error); process.exitCode = 1; });
