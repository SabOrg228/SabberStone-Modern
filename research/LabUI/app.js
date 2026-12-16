"use strict";
const $ = (id) => document.getElementById(id);
const token = location.hash.slice(1);
const sides = ["A", "B"];
const policies = {"basic-aggro": "Basic Aggro", random: "Random", silverfish: "Silverfish"};
function botOptions(select, exclude) {
	select.replaceChildren();
	for (const [id, label] of Object.entries(policies))
		if (id !== exclude) select.add(new Option(label, id));
}
botOptions($("fixed"));
for (const [id, label] of Object.entries(policies)) {
	const item = document.createElement("label");
	item.className = "tick";
	const box = document.createElement("input");
	box.type = "checkbox";
	box.value = id;
	box.checked = id !== "silverfish";
	item.append(box, label);
	$("entrants").append(item);
}
const selectedBots = () => Array.from($("entrants").querySelectorAll(":checked"), box => box.value);
const splits = ["train", "validation", "test", "transfer"];
const limits = {
	MaxTurns: ["Turns", 100],
	MaxActions: ["Actions", 2000],
	MaxSeconds: ["Seconds", 60],
	SearchDepth: ["Depth", 10],
	SearchWidth: ["Width", 8],
	SearchNodes: ["Nodes", 128],
};
let run = "",
	busy = false,
	previousSwap = true;
const dataset = () => $("settings").elements.mode.value === "dataset";
const number = (id) => $(id).valueAsNumber;
const decks = Object.create(null);
function refreshDecks() {
	$("library").replaceChildren(...Object.keys(decks).map(n => new Option(n,n)));
	$("useDeck").disabled = !Object.keys(decks).length;
	for (const k of sides) {
		$("list" + k).replaceChildren(new Option("(none)", ""));
		for (const name of Object.keys(decks))
			$("list" + k).add(new Option(name, name));
	}
}
for (const k of sides) {
	$("decks").insertAdjacentHTML(
		"beforeend",
		`
    <section class="deck ${k}">
    <h2 class="legend">Deck ${k}</h2><div class="title"><label for="list${k}">Saved deck</label><select aria-label="Saved deck ${k}" id="list${k}"></select></div>
    <textarea id="code${k}" aria-label="Deck code ${k}" required placeholder="Paste a Wild deck code or HDT export" spellcheck="false"></textarea>
    <div class="bot">
    <label>Bot<select id="policy${k}"></select></label>
    <label>Bot seed<input id="seed${k}" type="number" min="0" required value="${k === "A" ? 17 : 29}"></label>
    <button type="button" id="save${k}">Save deck...</button></div>
    <details hidden><summary id="status${k}"></summary><pre id="support${k}"></pre></details>
    </section>`,
	);
	botOptions($("policy" + k));
	$("list" + k).onchange = (e) => {
		if (e.target.value) $("code" + k).value = decks[e.target.value];
		clearChecks();
	};
	$("save" + k).onclick = () => {
		const code = $("code" + k).value.trim();
		if (!code) return $("code" + k).reportValidity();
		const name = prompt("Deck name")?.trim();
		if (
			!name ||
			(Object.hasOwn(decks, name) && !confirm("Replace saved deck?"))
		)
			return;
		decks[name] = code;
		api("decks", decks).catch(fail);
		refreshDecks();
		$("list" + k).value = name;
	};
}
$("policyB").value = "random";
refreshDecks();
for (const [id, [label, value]] of Object.entries(limits))
	$("limits").insertAdjacentHTML(
		"beforeend",
		`<label>${label}<input id="${id}" type="number" min="1" required value="${value}"></label>`,
	);

function clearChecks() {
	for (const k of sides) {
		const details = $("status" + k).parentElement;
		details.hidden = true;
		details.open = false;
	}
}
function update() {
	const d = dataset();
	$("sampling").hidden = !d;
	for (const key of splits) $(key).disabled = !d;
	if (d && !$("Swap").disabled) previousSwap = $("Swap").checked;
	if (d) $("Swap").checked = true;
	else if ($("Swap").disabled) $("Swap").checked = previousSwap;
	$("Swap").disabled = d;
	$("Games").min = $("Games").step = d ? 2 : 1;
	const n = Math.floor(number("Games") / 2);
	const train = n - number("test") - number("validation") - number("transfer");
	$("train").value = train;
	$("estimate").textContent =
		train < 0 || (number("transfer") && number("transfer") !== n)
			? "Adjust pair counts. Transfer requires a separate series."
			: "Estimated size: " +
				((number("Games") * 288643) / 1048576).toFixed(1) +
				" MiB";
}
function settings() {
	const config = { Swap: $("Swap").checked };
	for (const id of ["Games", "Seed", ...Object.keys(limits)])
		config[id] = number(id);
	for (const k of sides)
		config[k] = {
			Code: $("code" + k).value.trim(),
			Policy: $("policy" + k).value,
			Seed: number("seed" + k),
		};
	return {
		config,
		mode: dataset() ? "dataset" : "stats",
		sides: $("sides").value,
		excludeRandom: $("excludeRandom").checked,
		split: Object.fromEntries(splits.map((k) => [k, number(k)])),
		output: $("output").value.trim(),
		run,
	};
}
function load(data) {
	const c = data.config;
	for (const k of sides) {
		$("code" + k).value = c[k].Code;
		$("policy" + k).value = c[k].Policy;
		$("seed" + k).value = c[k].Seed;
		$("list" + k).value = "";
	}
	for (const k of ["Games", "Seed", ...Object.keys(limits)]) $(k).value = c[k];
	$("Swap").disabled = false;
	$("Swap").checked = c.Swap;
	$("settings").elements.mode.value = data.mode;
	$("sides").value = data.sides;
	$("excludeRandom").checked = data.excludeRandom;
	for (const k of splits) $(k).value = data.split[k];
	$("output").value = data.output;
	run = data.run || "";
	$("resume").hidden = !run;
	$("results").hidden = true;
	clearChecks();
	update();
}
function download(name, body) {
	const a = document.createElement("a");
	a.href = URL.createObjectURL(new Blob([body]));
	a.download = name;
	a.click();
	setTimeout(() => URL.revokeObjectURL(a.href), 1000);
}
async function api(action, data = {}) {
	const response = await fetch("/" + action, {
		method: "POST",
		headers: { "X-Lab": token, "Content-Type": "application/json" },
		body: JSON.stringify(data),
	});
	if (response.status === 403)
		throw Error("Open the full session link from the terminal.");
	if (!response.ok) throw Error((await response.json()).error);
	return action.endsWith("csv") ? response.text() : response.json();
}
function show(s) {
	busy = s.busy;
	$("switchView").disabled = $("cupControls").disabled = busy;
	$("haltCup").hidden = !busy || !s.tournament;
	$("cupStatus").textContent = s.tournament ?
		(s.split ? s.split + " · " : "") + s.phase + " · " + s.done + " / " + s.total + " games" : "";
	$("standings").hidden = !s.report;
	if (s.report) renderCup(s.report);
	$("check").textContent = s.phase === "Checking" ? "Checking..." : "Check decks";
	for (const id of ["controls", "load", "save", "check", "start", "resume"])
		$(id).disabled = busy;
	$("stop").hidden = !busy;
	$("error").textContent = s.error || "";
	if (s.check)
		sides.forEach((k, i) => {
			const p = s.check.Match["Player" + (i + 1)],
				r = s.check["Support" + (i + 1)];
			$("status" + k).parentElement.hidden = false;
			$("status" + k).textContent =
				"Checked · " +
				p.Main.length +
				" cards + " +
				p.Band.length +
				" reserve";
			$("support" + k).textContent =
				"Hero DBF " +
				p.Hero +
				" · combinations " +
				r.Combinations +
				"\nPool weights unknown\n" +
				Object.entries(r.Effects)
					.map(
						([id, v]) =>
							id + "   " + v + (r.Pools[id] ? " · pool " + r.Pools[id] : ""),
					)
					.join("\n");
		});
	if (s.run) run = s.run;
	$("resume").hidden = !run || busy || s.phase === "Complete";
	$("start").textContent = s.phase === "Complete" ? "Run again" : "Run series";
	$("results").hidden = !s.folder;
	$("phase").textContent =
		s.phase +
		(s.folder
			? " · " +
				s.done +
				" / " +
				s.total +
				" games · " +
				(s.total - s.done) +
				" left"
			: "");
	$("rate").textContent = s.speed ? s.speed + " games/s" : "";
	$("progress").max = s.total || 1;
	$("progress").value = s.done || 0;
	$("progress").hidden = !s.folder;
	$("folder").textContent = s.folder || "";
	if (s.folder && s.folder !== $("source").value) {
		$("source").value = s.folder;
		clearReview();
	}
	$("reader").disabled = busy;
	$("open").hidden = !s.folder;
	$("open").textContent = s.dataset ? "Open JSONL folder" : "Open folder";
	$("csv").hidden = !s.done || !!s.tournament;
	const t = s.totals || {};
	$("summary").textContent = s.folder
		? `A wins ${t.A || 0}   ·   B wins ${t.B || 0}   ·   Draws ${t.draw || 0}   ·   Turn limits ${t.turn_limit || 0}   ·   Action limits ${t.action_limit || 0}   ·   Time limits ${t.game_time_limit || 0}` +
			(s.dataset
				? `\nAccepted ${t.selected || 0}   ·   Excluded by side / bot ${t.filtered || 0}   ·   Unfinished decisions ${t.unfinished || 0}`
				: "")
		: "";
}
const fail = (e) => ($("error").textContent = e.message);
async function poll() {
	try {
		show(await api("state"));
	} catch (e) {
		fail(e);
	}
	if (busy) setTimeout(poll, 350);
}
async function launch(action) {
	if (busy || !$("settings").reportValidity()) return;
	clearChecks();
	try {
		const data = settings();
		show({ phase: "Checking", busy: true });
		show(await api(action, data));
		if (busy) setTimeout(poll, 250);
	} catch (e) {
		show({ phase: "Failed", busy: false, error: e.message });
	}
}
$("settings").oninput = (e) => {
	if (/^(code|list|policy)/.test(e.target.id)) clearChecks();
	if (e.target.id === "Games" && number("Games") <= 4)
		$("test").value = $("validation").value = 0;
	update();
};
$("settings").onsubmit = (e) => {
	e.preventDefault();
	launch("start");
};
$("check").onclick = () => launch("check");
$("resume").onclick = () => launch("resume");
$("stop").onclick = () => api("stop").catch(fail);
$("save").onclick = () =>
	download("experiment.json", JSON.stringify(settings(), null, 2));
$("load").onclick = () => $("file").click();
$("file").onchange = async (e) => {
	try {
		load(JSON.parse(await e.target.files[0].text()));
	} catch {
		fail(Error("Invalid experiment."));
	}
	e.target.value = "";
};
$("csv").onclick = () =>
	api("csv")
		.then((body) => download("statistics.csv", body))
		.catch(fail);
$("open").onclick = () => api("open").catch(fail);
update();
api("init")
	.then((s) => {
		Object.assign(decks, s.decks);
		refreshDecks();
		$("output").value = s.output;
		if (s.form) load(s.form);
		if (s.tournament) {
			if (!s.split) loadCup(s.tournament);
			viewCup(true);
		}
		show(s);
		if (busy) poll();
	})
	.catch(fail);

// Decision indices in saved packets are zero-based. Controls are one-based.
let reviewData, cursor;
function clearReview() {
	reviewData = null;
	$("viewer").hidden = true;
	$("reviewStatus").textContent = "";
}
function cardLine(c) {
	return c.CardId + " #" + c.EntityId +
		(c.Cost != null ? " (" + c.Cost + ")" : " " + c.Attack + "/" + c.Health) +
		Object.keys(c).filter(k => c[k] === true).map(k => " " + k).join("");
}
function visible(r) {
	const o = r.Observation;
	const zones = [];
	for (const side of ["Opponent", "Friendly"]) {
		const hero = o[side + "Hero"], p = r[side];
		zones.push(side + " · " + p.Class + " #" + hero.EntityId +
			" · " + hero.Health + " HP + " + hero.Armor + " armor" +
			(hero.HasWeapon ? " · weapon " + hero.WeaponAttack + "/" + hero.WeaponDurability : ""),
			"Deck " + o[side + "DeckCount"] + " · hand " +
			(side === "Friendly" ? o.FriendlyHand.length : o.OpponentHandCount) +
			" · secrets " + o[side + "SecretCount"],
			...o[side + "Board"].map(cardLine),
			...p.Locations.map(l => "Location #" + l.Id + " · " + l.Durability), "");
	}
	zones.push("Mana " + o.CurrentMana + "/" + o.BaseMana + " · power " +
		o.FriendlyHero.HeroPowerCardId + " (" + r.Friendly.Cost + ")",
		...o.FriendlyHand.map(cardLine), ...r.Secrets,
		...(r.Choices || []).map(c => "Choice #" + c.Id + " " + c.Card));
	return zones.join("\n");
}
function changes(before, after, key = "") {
	if (JSON.stringify(before) === JSON.stringify(after)) return [];
	if (before && after && typeof before === "object" && typeof after === "object") {
		return [...new Set([...Object.keys(before), ...Object.keys(after)])].flatMap(k =>
			changes(before[k], after[k], key ? key + "." + k : k));
	}
	const format = x => x?.CardId ? cardLine(x) : (x ?? "–");
	return [key + "   " + format(before) + " → " + format(after)];
}
function jump(n) {
	const m = reviewData.Match;
	cursor = Math.min(m.Actions.length, Math.max(1, n || 1));
	const i = cursor - 1, r = m.Decisions?.[i];
	$("decisionNo").value = cursor;
	$("decisionNo").max = m.Actions.length;
	$("turnNo").value = r?.Observation.Turn || "";
	$("turnNo").disabled = !r;
	$("prev").disabled = cursor === 1;
	$("next").disabled = cursor === m.Actions.length;
	$("position").textContent = r ? visible(r) : "No recorded observation.";
	$("moves").textContent = r ? r.Legal.map(a =>
		(a.ActionId === r.Chosen ? "► " : "  ") + a.Type +
		(a.SourceEntityId ? " #" + a.SourceEntityId : "") +
		(a.TargetEntityId ? " → #" + a.TargetEntityId : "") +
		(a.ZonePosition >= 0 && a.Type === "PLAY_CARD" ? " · slot " + a.ZonePosition : "") +
		(a.ChooseOne > 0 ? " · option " + a.ChooseOne : "") +
		(a.ChoiceEntityIds.length ? " · " + a.ChoiceEntityIds.join(", ") : "")
	).join("\n") : m.Actions[i];
	$("changes").textContent = reviewData.After ?
		changes(r.Observation, reviewData.After[i]).join("\n") || "No visible change." :
		"Replay to compare before and after from the same seat.";
	$("forkTools").hidden = reviewData.Mode !== "verified";
	const seat = r && m["Player" + r.Seat];
	const policy = seat && reviewData.Side === seat.Side && cursor >= reviewData.Decision ?
		reviewData.Bot : seat?.Policy;
	$("seat").textContent = "of " + m.Actions.length + (seat ? " · " + seat.Side + " · " + policy : "");
	botOptions($("replacement"), policy);
}
async function inspectGame(view, fork = null) {
	const input = {folder: $("source").value.trim(), game: number("gameNo"), view};
	if (fork) {
		input.fork = fork;
		input.bot = $("replacement").value;
	}
	$("reader").disabled = true;
	$("reviewStatus").textContent = view ? "Reading…" : "Replaying…";
	try {
		reviewData = await api("review", input);
		const m = reviewData.Match, winner = m.Outcome?.WinnerPlayerId;
		const outcome = m.Status === "completed" ? (winner ? "Winner " + m["Player" + (winner-1)].Side : "Draw") : m.Status;
		$("reviewStatus").textContent = reviewData.Mode + " · " + outcome +
			(reviewData.Parent ? " · game " + reviewData.Parent.Game + " branched at " + reviewData.Decision : "") +
			(reviewData.Saved ? " · " + reviewData.Saved : "");
		$("turnNo").replaceChildren(...Array.from(new Set((m.Decisions || []).map(r => r.Observation.Turn)), t => new Option(t,t)));
		$("viewer").hidden = !m.Actions.length;
		if (m.Actions.length) jump(fork || reviewData.Decision || 1);
	} catch (e) {
		clearReview();
		$("reviewStatus").textContent = e.message + (view ? "" : " Try View record for unverified data.");
	} finally {
		$("reader").disabled = busy;
	}
}
$("source").oninput = $("gameNo").oninput = clearReview;
$("recorded").onclick = () => inspectGame(true);
$("verify").onclick = () => inspectGame(false);
$("fork").onclick = () => inspectGame(false, cursor);
$("prev").onclick = () => jump(cursor - 1);
$("next").onclick = () => jump(cursor + 1);
$("decisionNo").onchange = () => jump(Math.trunc(number("decisionNo")));
$("turnNo").onchange = () => jump(1 + reviewData.Match.Decisions.findIndex(r => r.Observation.Turn === Number($("turnNo").value)));

function viewCup(active) {
	$("cup").hidden = !active;
	for (const id of ["settings", "load", "save"]) $(id).hidden = active;
	$("switchView").textContent = active ? "← Back to experiments" : "Tournaments";
	$("results").hidden = active || !$("folder").textContent;
}
$("switchView").onclick = () => viewCup($("cup").hidden);
for (const [id, [label, value]] of Object.entries(limits))
	$("cupLimits").insertAdjacentHTML("beforeend",
		`<label>${label}<input id="cup${id}" type="number" min="1" required value="${value}"></label>`);
function budget() {
	const n = $("entries").childElementCount, bots = $("compare").value === "bots";
	$("fixedLabel").hidden = bots;
	$("entrants").hidden = !bots;
	const count = selectedBots().length;
	$("budget").textContent = bots && count < 2 ? "Select at least two bots." :
		(n * (bots ? count * (count - 1) : n - 1) * number("rounds")) + " games · both seats";
}
function addDeck(name = "", code = "") {
	const row = document.createElement("div");
	row.className = "tools";
	row.innerHTML = '<input aria-label="Deck name" placeholder="Name" required><input aria-label="Deck code" placeholder="Wild deck code" required><button type="button">Remove</button>';
	row.children[0].value = name;
	row.children[1].value = code;
	row.lastChild.onclick = () => { row.remove(); budget(); };
	$("entries").append(row);
	budget();
}
$("addDeck").onclick = () => addDeck();
$("useDeck").onclick = () => addDeck($("library").value, decks[$("library").value]);
$("cupForm").oninput = budget;
function loadCup(spec) {
	$("compare").value = spec.mode;
	if (spec.mode === "bots") {
		for (const box of $("entrants").querySelectorAll("input")) box.checked = spec.bots.includes(box.value);
		// Preserve the pair order of imported schedules.
		for (const bot of spec.bots) {
			const box = Array.from($("entrants").querySelectorAll("input")).find(item => item.value === bot);
			if (box) $("entrants").append(box.parentElement);
		}
	} else $("fixed").value = spec.bots[0];
	$("rounds").value = spec.rounds;
	$("cupSeed").value = spec.seed;
	for (const k of Object.keys(limits)) $("cup" + k).value = spec.limits[k];
	$("entries").replaceChildren();
	for (const [name, code] of Object.entries(spec.decks)) addDeck(name, code);
	budget();
}
function cupSettings() {
	const mode = $("compare").value, lists = Object.create(null);
	for (const row of $("entries").children) {
		const name = row.children[0].value.trim();
		if (Object.hasOwn(lists, name)) throw Error("Duplicate deck name.");
		lists[name] = row.children[1].value.trim();
	}
	if (mode === "bots" && selectedBots().length < 2) throw Error("Select at least two bots.");
	return { mode, decks: lists, rounds: number("rounds"), seed: number("cupSeed"),
		bots: mode === "bots" ? selectedBots() : [$("fixed").value],
		limits: Object.fromEntries(Object.keys(limits).map(k => [k, number("cup" + k)])) };
}
$("importCup").onclick = () => $("cupFile").click();
$("cupFile").onchange = async e => {
	try { loadCup(JSON.parse(await e.target.files[0].text())); }
	catch { fail(Error("Invalid tournament.")); }
	e.target.value = "";
};
$("saveCup").onclick = () => {
	try { download("tournament.json", JSON.stringify(cupSettings(), null, 2)); }
	catch (e) { fail(e); }
};
$("haltCup").onclick = () => api("stop").catch(fail);
$("cupForm").onsubmit = async e => {
	e.preventDefault();
	try {
		show(await api("tournament", cupSettings()));
		if (busy) setTimeout(poll, 250);
	} catch (err) { fail(err); }
};
function exportCup(pair) {
	api("tournament-csv", {pair}).then(body => download("games.csv", body)).catch(fail);
}
function tableHeader(table, labels) {
	table.replaceChildren();
	const row = table.insertRow();
	for (const label of labels) {
		const th = document.createElement("th");
		th.textContent = label;
		row.append(th);
	}
}
function openPair(report, x, y) {
	$("pairGames").hidden = false;
	$("pairTitle").textContent = x + " vs " + y;
	$("pairCsv").onclick = () => exportCup([x,y]);
	const table = $("gameTable");
	tableHeader(table, ["#", "Seed", "Seat 1", "Seat 2", "First", "Winner", "Turns", "Actions", "Status"]);
	for (const g of report.games) {
		if (![x,y].includes(g.seat1) || ![x,y].includes(g.seat2)) continue;
		const row = table.insertRow();
		for (const v of [g.game, g.seed, g.deck1 + " · " + g.bot1, g.deck2 + " · " + g.bot2,
			g.first, g.winner ?? (g.status === "completed" ? "Draw" : "—"), g.turns, g.actions,
			g.status + (g.error ? " · " + g.error : "")]) row.insertCell().textContent = v ?? "—";
	}
}
for (const split of ["tuning", "control"]) {
	$(split).onclick = async () => {
		try {
			show(await api("benchmark", {split}));
			if (busy) setTimeout(poll, 250);
		} catch (err) { fail(err); }
	};
}
function renderRatings(report) {
	$("benchmark").hidden = !report.ratings;
	if (!report.ratings) return;
	const {split, series, method, hardware, ratings, completed, limitedEvidence} = report;
	$("seriesTitle").textContent = split + " · " + completed + " completed · series " + series.slice(0, 12);
	$("seriesInfo").textContent = "Elo " + method.initial + " · K " + method.k + " · scale " +
		method.scale + " · " + hardware.cpu + " · " + hardware.system;
	const table = $("ratings");
	tableHeader(table, ["Bot", "Elo", "95% bootstrap", "Reverse Elo", "Decisions", "Median ms", "p95 ms"]);
	const points = x => x == null ? "—" : x.toFixed(2);
	for (const [bot, r] of Object.entries(ratings)) {
		const row = table.insertRow();
		for (const v of [bot, points(r.elo), r.bootstrap95?.map(points).join("–") ?? "—",
			points(r.reverseElo), r.decisions, r.medianMs?.toFixed(4), r.p95Ms?.toFixed(4)])
			row.insertCell().textContent = v ?? "—";
	}
	$("evidence").textContent = limitedEvidence ?
		"Limited evidence. Too few independent rounds or outcomes to establish superiority." :
		"Results apply only to these decks, rules and limits.";
}
function renderCup(report) {
	renderRatings(report);
	const { spec, matrix } = report, table = $("matrix"), names = Object.keys(matrix);
	$("pairGames").hidden = true;
	$("saveReport").onclick = () => download("results.json", JSON.stringify(report));
	$("allCsv").onclick = () => exportCup();
	$("scope").textContent = "Wild " + report.build.rules + " · " + spec.bots.join(" vs ") +
		" · " + Object.keys(spec.decks).join(", ") + " · seed " + spec.seed + " · rounds " + spec.rounds +
		" · " + Object.entries(spec.limits).map(([k,v]) => k + " " + v).join(" · ");
	tableHeader(table, ["Entrant", ...names]);
	for (const x of names) {
		const row = table.insertRow();
		row.insertCell().textContent = x;
		for (const y of names) {
			const cell = row.insertCell();
			if (x === y) { cell.textContent = "—"; continue; }
			const c = matrix[x][y], button = document.createElement("button");
			const interval = c.win95 ? c.win95.map(n => (100*n).toFixed(1) + "%").join("–") : "No data";
			button.textContent = `${c.wins} / ${c.draws} / ${c.losses} · n=${c.completed}\n${interval}\nFirst wins ${c.firstWins}/${c.first}\nLimits ${c.limits} · Errors ${c.errors}`;
			button.onclick = () => openPair(report, x, y);
			cell.append(button);
		}
	}
}
fetch("/tournament.example.json").then(r => r.json()).then(spec => {
	if (!$("rounds").value) loadCup(spec);
}).catch(fail);
