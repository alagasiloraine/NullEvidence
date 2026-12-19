# NULL EVIDENCE

*Every Record Hides a Secret.* A local, single-player ASP.NET Core MVC mystery. New players start with Case 001, The Missing Record (Basic). Solve it to unlock Case 002, The Traitor Protocol (Moderate), then solve that case to unlock Case 003, The Silent Platform (Hard). Existing players keep their previous access. All three cases support final accusations, reconstruction and replay.

## Run locally

Use the .NET 9 SDK and Visual Studio 2022 with ASP.NET and web development, or the .NET CLI. The first restore requires access to NuGet. From the solution directory, run `dotnet run --project NullEvidence --launch-profile https` and open `https://localhost:7153`. In Visual Studio, open `NullEvidence.sln`, choose the HTTPS profile and press Ctrl+F5. Trust the development certificate if prompted. The HTTP profile uses `http://localhost:5252`.

The first launch initializes the game database and three SQLite archives. No manual SQL imports are required. Monaco and the game artwork are local. This is a single local profile, not a multi-user server. Keep the app bound to loopback. Private solutions are embedded in the server assembly, not protected from someone with access to local files.

## Play without spoilers

1. Choose **New Investigation ? Basic ? View cases**, open the briefing and begin. Expand **Optional hints** in the case desk for guidance. Each hint opens separately and does not award evidence.
2. Expand the database explorer. Try `SELECT * FROM Employees ORDER BY EmployeeId;`. Use **Alt+Q** to focus the editor and **Ctrl+Enter** to run the current draft. **Cancel** stops an active request. History recalls recent queries.
3. Separate up to five read-only SQLite statements with semicolons, or highlight just the SQL to run (10,000 characters total). Queries run in order with separate collapsible grids and history entries. An error or cancellation stops the batch without undoing earlier discoveries. Each query is limited to 500 rows, 64 columns, about 2 MB and three seconds. A limited result is not the entire record set.
4. Include the source primary key and relevant facts together in the same returned row. Counts, expressions and compound results may be useful for reasoning without earning evidence. Only displayed rows count. Links between cards do not imply guilt.
5. Review statements, read dispatches and write notes. SQL and unsaved journal drafts are tab-local; use **Save note** for permanent notes. Settings control editor font size and motion.
6. Open **Final accusation** from the workstation or evidence board. Name one suspect and attach records supporting each point in the case prompt. Only attached evidence counts. An unsuccessful submission keeps the case open. After success, review the reconstruction from the case briefing before reopening a fresh investigation.

**Continue Investigation** opens the most recently saved active case. To choose a different active investigation, use **Case Files** and its **Resume** button. Settings opened from a workstation return to that case. During replay, the previous reconstruction remains available from the briefing. Drafts are separate for each investigation and are not permanent saves.

## Investigator Profile

Open **Investigator Profile** from the main menu or a solved verdict. A solved run earns 60 points plus up to 20 for the proportion of clues found (rounded down) and 20 for accuracy, minus 5 per unsuccessful accusation until the accuracy bonus reaches zero. Time, hints and SQL queries carry no penalty. Ratings are Perfect (100), Excellent (90–99), Strong (80–89) and Solved (60–79).

Career XP sums only the best run per case, including past completions. Ranks are Rookie Detective (0 XP), Field Investigator (60 XP) and Master Detective (120 XP). Rank does not replace case prerequisites. Lifetime statistics include replays. Select a case title in completion history to review that run's verdict.

### Achievements

The profile shows six badges calculated from your existing saves. **Evidence Collector** unlocks as soon as one investigation has every clue, even before the verdict. **First Case Solved** rewards your first successful verdict, **Perfect Deduction** requires 100 points, and **Master Detective** requires 120 career XP. **Across the Ranks** requires a solved case at every difficulty. **Second Look** requires two completed runs of the same case. Badges do not grant extra XP or change case access.

## Publish and back up

From the solution directory run `dotnet publish NullEvidence -c Release -o artifacts/NullEvidence`. In that output directory run `dotnet NullEvidence.dll --urls http://127.0.0.1:5252`. The target machine needs the ASP.NET Core 9 runtime. Use a writable directory. A fresh publish uses its own save location.

Stop the app before copying or replacing files. Back up the entire `App_Data` directory under the application content root, including any SQLite sidecar files. `GameSystem.db` holds progress, settings and history. The files in `Cases/` use stable internal IDs, not display numbers: Basic is `Case003.db`, Moderate is `Case001.db`, and Hard is `Case002.db`. Do not rename them. Keep backups outside the publish folder and do not overwrite an existing save with a clean install.

## Developer verification (contains spoilers)

The browser test uses Node.js 24, Edge and Playwright Core 1.52.0. From the solution root:

1. `dotnet publish NullEvidence -c Release -o NullEvidence/obj/qa/published`
2. `npm install --prefix NullEvidence/obj/qa --no-save --ignore-scripts playwright-core@1.52.0`
3. In PowerShell: `$env:PLAYWRIGHT_CORE = (Resolve-Path NullEvidence/obj/qa/node_modules/playwright-core).Path`
4. `node tests/playthrough.cjs`
5. Repeat with the alternate railway proof: `$env:RAIL_PATH = 'alternate'; try { node tests/playthrough.cjs } finally { Remove-Item Env:RAIL_PATH }`

For legacy save checks, use the .NET 9 EF CLI from the solution root. Generate the original schema with `dotnet ef migrations script 0 InitialGameSystem --project NullEvidence --configuration Release --no-build -o NullEvidence/obj/qa/legacy.sql` after publishing, then run `node tests/progression.cjs`. The tests create temporary profiles and compare their saved progress before and after migration. To check the current model, run `dotnet ef migrations has-pending-model-changes --project NullEvidence --configuration Release --no-build`.

The test runs the published app on a temporary loopback port with unique database paths. It removes its own test saves on exit. The deliberate missing-evidence submission returns HTTP 400. The checks cover desktop and narrow layouts, settings, journal recovery, SQL execution and limits, dispatches, restart, evidence, verdicts, replay and database integrity. Do not read the test or private solution before a blind playthrough.
