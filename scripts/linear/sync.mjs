#!/usr/bin/env node
// Sincroniza el backlog del repositorio con Linear (sin dependencias, Node 20+).
//
//   node scripts/linear/sync.mjs pr-opened [--base <ref>] [--head <ref>] [--text "<título, cuerpo, rama>"] [--dry]
//   node scripts/linear/sync.mjs pr-merged [--base <ref>] [--head <ref>] [--text "..."] [--dry]
//   node scripts/linear/sync.mjs openspec <cambio>... [--dry]
//
// pr-opened: las tareas que el PR marca [x] en openspec/changes/*/tasks.md y los CU-/T-/HAW- que
//            menciona pasan a «In Review».
// pr-merged: crea o actualiza en Linear los cambios de OpenSpec que tocó el PR y lo nuevo de
//            docs/PRD.md y docs/TRASPASO.md; lo implementado pasa a «Done» y se archiva.
// openspec:  crea o actualiza los cambios indicados (padre + una subissue por tarea).
//
// Variables: LINEAR_API_KEY (obligatoria; sin ella sale sin error), LINEAR_TEAM (por defecto HAW),
// LINEAR_ARCHIVE_DONE (por defecto true: el plan gratuito de Linear admite 250 issues activas).
// En GitHub Actions lee el PR de GITHUB_EVENT_PATH y compara HEAD^1 con HEAD (el commit de merge).

import { execFileSync } from 'node:child_process';
import fs from 'node:fs';

const args = process.argv.slice(2);
const command = args[0];
const flag = (name) => {
  const i = args.indexOf(`--${name}`);
  return i >= 0 ? args[i + 1] : undefined;
};
const DRY = args.includes('--dry');
const KEY = process.env.LINEAR_API_KEY;
const TEAM_KEY = process.env.LINEAR_TEAM || 'HAW';
const ARCHIVE_DONE = (process.env.LINEAR_ARCHIVE_DONE ?? 'true') !== 'false';
const REPO_URL = `https://github.com/${process.env.GITHUB_REPOSITORY || 'HawinCaraballo/project-rexi'}/blob/main/`;
const PROJECTS = { mvp: 'Rexi · MVP 1', evolutivos: 'Rexi · Evolutivos (OpenSpec)' };
const LABEL_COLORS = { bloqueado: '#EB5757', PRD: '#F2994A', TRASPASO: '#9B51E0' };

const log = (...m) => console.log(...m);

// ---------- git ----------
const git = (...a) => execFileSync('git', a, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024, stdio: ['ignore', 'pipe', 'pipe'] });
const show = (ref, path) => {
  try { return git('show', `${ref}:${path}`).replace(/\r/g, ''); } catch { return null; }
};

function resolveRange() {
  const event = process.env.GITHUB_EVENT_PATH && fs.existsSync(process.env.GITHUB_EVENT_PATH)
    ? JSON.parse(fs.readFileSync(process.env.GITHUB_EVENT_PATH, 'utf8')) : null;
  const pr = event?.pull_request;
  const text = flag('text') ?? (pr ? [pr.title, pr.body, pr.head?.ref].filter(Boolean).join('\n') : '');
  let base = flag('base');
  let head = flag('head') || 'HEAD';
  if (!base) base = pr ? `${head}^1` : git('merge-base', 'origin/main', head).trim();
  return { base, head, text, prNumber: pr?.number, prUrl: pr?.html_url };
}

// ---------- Linear ----------
async function gql(query, variables = {}) {
  for (let attempt = 1; ; attempt++) {
    const res = await fetch('https://api.linear.app/graphql', {
      method: 'POST',
      headers: { Authorization: KEY, 'Content-Type': 'application/json' },
      body: JSON.stringify({ query, variables }),
    });
    const json = await res.json().catch(() => ({}));
    if (res.ok && !json.errors) return json.data;
    const msg = JSON.stringify(json.errors || json).slice(0, 400);
    const retry = res.status >= 500 || res.status === 429 || /RATELIMITED/.test(msg);
    if (!retry || attempt >= 4) throw new Error(`Linear ${res.status}: ${msg}`);
    await new Promise((r) => setTimeout(r, 2000 * attempt));
  }
}

const ISSUE = 'id identifier title description archivedAt state { name type } parent { id }';
let team;

async function loadTeam() {
  const d = await gql(`query($k:String!){ teams(filter:{ key:{ eq:$k } }){ nodes{ id
    states{ nodes{ id name type } } labels(first:100){ nodes{ id name } } } } }`, { k: TEAM_KEY });
  const t = d.teams.nodes[0];
  if (!t) throw new Error(`No existe el equipo ${TEAM_KEY} en Linear.`);
  const p = await gql(`{ projects(first:50){ nodes{ id name } } }`);
  team = {
    id: t.id,
    states: Object.fromEntries(t.states.nodes.map((s) => [s.name, s])),
    labels: Object.fromEntries(t.labels.nodes.map((l) => [l.name, l.id])),
    projects: Object.fromEntries(p.projects.nodes.map((x) => [x.name, x.id])),
  };
}

const stateId = (name) => {
  const s = team.states[name];
  if (!s) throw new Error(`El equipo ${TEAM_KEY} no tiene el estado «${name}».`);
  return s.id;
};

async function labelId(name) {
  if (team.labels[name]) return team.labels[name];
  if (DRY) return `dry-${name}`;
  const d = await gql(`mutation($i:IssueLabelCreateInput!){ issueLabelCreate(input:$i){ issueLabel{ id } } }`,
    { i: { teamId: team.id, name, color: LABEL_COLORS[name] } });
  return (team.labels[name] = d.issueLabelCreate.issueLabel.id);
}

async function projectId(name) {
  if (team.projects[name]) return team.projects[name];
  if (DRY) return `dry-${name}`;
  const d = await gql(`mutation($i:ProjectCreateInput!){ projectCreate(input:$i){ project{ id } } }`,
    { i: { name, teamIds: [team.id] } });
  log(`Proyecto creado: ${name}`);
  return (team.projects[name] = d.projectCreate.project.id);
}

async function findByTitle(title) {
  const d = await gql(`query($t:String!,$k:String!){ issues(first:5, includeArchived:true,
    filter:{ team:{ key:{ eq:$k } }, title:{ eq:$t } }){ nodes{ ${ISSUE} } } }`, { t: title, k: TEAM_KEY });
  return d.issues.nodes.find((i) => !i.parent) || d.issues.nodes[0] || null;
}

async function findByTitlePrefix(prefix) {
  const d = await gql(`query($t:String!,$k:String!){ issues(first:10, includeArchived:true,
    filter:{ team:{ key:{ eq:$k } }, title:{ startsWith:$t } }){ nodes{ ${ISSUE} } } }`, { t: prefix, k: TEAM_KEY });
  return d.issues.nodes;
}

async function children(parentId) {
  const d = await gql(`query($id:String!){ issue(id:$id){ children(first:100, includeArchived:true){ nodes{ ${ISSUE} } } } }`, { id: parentId });
  return d.issue.children.nodes;
}

async function createIssue(input) {
  if (DRY) { log(`  [dry] crear «${input.title}»`); return { id: `dry-${input.title}`, identifier: 'DRY', title: input.title, state: { type: 'backlog' } }; }
  const d = await gql(`mutation($i:IssueCreateInput!){ issueCreate(input:$i){ issue{ ${ISSUE} } } }`,
    { i: { teamId: team.id, ...input } });
  const issue = d.issueCreate.issue;
  log(`  ${issue.identifier} creada: ${issue.title}`);
  return issue;
}

async function updateIssue(issue, input, reason) {
  if (DRY || issue.id.startsWith('dry-')) { log(`  [dry] ${issue.identifier} ${reason}`); return; }
  await gql(`mutation($id:String!,$i:IssueUpdateInput!){ issueUpdate(id:$id, input:$i){ success } }`, { id: issue.id, i: input });
  log(`  ${issue.identifier} ${reason}`);
}

async function archive(issue) {
  if (!ARCHIVE_DONE || issue.archivedAt) return;
  if (DRY || issue.id.startsWith('dry-')) { log(`  [dry] ${issue.identifier} archivar`); return; }
  await gql(`mutation($id:String!){ issueArchive(id:$id){ success } }`, { id: issue.id });
}

// Mueve una issue a un estado sin retroceder: Done no vuelve a In Review.
const ORDER = { backlog: 0, unstarted: 1, triage: 1, started: 2, completed: 3, canceled: 3, duplicate: 3 };
async function moveIssue(issue, stateName, why) {
  const target = team.states[stateName];
  if (issue.state.name === stateName) return false;
  if (ORDER[issue.state.type] > ORDER[target.type] ||
      (issue.state.name === 'In Review' && stateName === 'In Progress')) return false;
  if (issue.archivedAt && !DRY) await gql(`mutation($id:String!){ issueUnarchive(id:$id){ success } }`, { id: issue.id });
  await updateIssue(issue, { stateId: target.id }, `→ ${stateName}${why ? ` (${why})` : ''}`);
  issue.state = { name: stateName, type: target.type };
  if (target.type === 'completed') await archive(issue);
  return true;
}

// ---------- OpenSpec ----------
const changeName = (path) => {
  const m = path.match(/^openspec\/changes\/(?:archive\/(?:\d{4}-\d{2}-\d{2}-)?)?([^/]+)\//);
  return m && m[1] !== 'archive' ? m[1] : null;
};

function findChangeDir(name, ref) {
  if (show(ref, `openspec/changes/${name}/tasks.md`) !== null) return `openspec/changes/${name}`;
  let entries = [];
  try { entries = git('ls-tree', '--name-only', `${ref}:openspec/changes/archive`).split('\n'); } catch { /* sin archivo */ }
  const archived = entries.find((d) => d.replace(/^\d{4}-\d{2}-\d{2}-/, '') === name);
  return archived ? `openspec/changes/archive/${archived}` : null;
}

function parseTasks(md, rel) {
  const tasks = [];
  let group = '';
  let decision = 0;
  for (const line of (md || '').split('\n')) {
    const g = line.match(/^## (.+)$/);
    if (g) { group = g[1].trim(); continue; }
    const cut = (s, n) => (s.length > n ? `${s.slice(0, n - 3).trimEnd()}…` : s);
    const first = (s) => s.replace(/[`*]/g, '').split(/(?<=\.)\s/)[0].replace(/\.$/, '');
    const t = line.match(/^- \[( |x|X)\] (\d+(?:\.\d+)+)\s+(.+)$/);
    if (t) {
      tasks.push({ key: t[2], title: `${t[2]} ${cut(first(t[3].trim()), 110)}`, done: t[1] !== ' ', labels: [],
        description: `**Grupo:** ${group}\n\n${t[3].trim()}\n\n**Fuente:** [${rel}/tasks.md](${REPO_URL}${rel}/tasks.md) › ${t[2]}.` });
      continue;
    }
    const d = line.match(/^\s*- \[( |x|X)\] (.+)$/);
    if (d) {
      decision++;
      tasks.push({ key: `D${decision}`, title: `Decisión pendiente: ${cut(first(d[2].trim()), 100)}`, done: d[1] !== ' ',
        labels: d[1] !== ' ' ? [] : ['bloqueado'],
        description: `**Grupo:** ${group}\n\nDecisión o insumo externo que condiciona el cambio (no es código):\n\n${d[2].trim()}\n\n**Fuente:** [${rel}/tasks.md](${REPO_URL}${rel}/tasks.md).` });
    }
  }
  return tasks;
}

function changeDescription(name, rel, ref) {
  const proposal = show(ref, `${rel}/proposal.md`) || '';
  const section = (h) => (proposal.match(new RegExp(`## ${h}\\s*\\n([\\s\\S]*?)(?=\\n## |$)`)) || [, ''])[1].trim();
  return `## Por qué\n${section('Why')}\n\n## Qué cambia\n${section('What Changes')}\n\n` +
    `**Fuente:** [openspec/changes/${name}](${REPO_URL}openspec/changes/${name}) (proposal, design, specs y tasks).`;
}

const decisionKey = (title) => title.replace(/…$/, '').slice(0, 80).toLowerCase();
const taskMatches = (issue, task) => (task.key.startsWith('D')
  ? decisionKey(issue.title) === decisionKey(task.title)
  : issue.title.startsWith(`${task.key} `));

async function syncChange(name, ref, { moveDone }) {
  const rel = findChangeDir(name, ref);
  if (!rel) { log(`OpenSpec · ${name}: no tiene tasks.md en ${ref}, se omite.`); return; }
  const tasks = parseTasks(show(ref, `${rel}/tasks.md`), rel);
  const project = await projectId(PROJECTS.evolutivos);
  const title = `OpenSpec · ${name}`;
  log(`${title} (${tasks.length} tareas)`);
  let parent = await findByTitle(title);
  if (!parent) parent = await createIssue({ title, description: changeDescription(name, rel, ref), projectId: project, stateId: stateId('Backlog') });
  const existing = parent.id.startsWith('dry-') ? [] : await children(parent.id);
  for (const task of tasks) {
    let issue = existing.find((i) => taskMatches(i, task));
    if (!issue) {
      issue = await createIssue({ title: task.title, description: task.description, projectId: project, parentId: parent.id,
        stateId: stateId(task.done ? 'Done' : 'Backlog'), labelIds: await Promise.all(task.labels.map(labelId)) });
      existing.push(issue);
      if (task.done) await archive(issue);
    } else if (task.done && moveDone) {
      await moveIssue(issue, 'Done', 'marcada [x] en tasks.md');
    }
  }
  await refreshParent(parent, existing);
}

async function refreshParent(parent, kids) {
  if (parent.id.startsWith('dry-') || !kids.length) return;
  const types = kids.map((k) => k.state.type);
  const target = types.every((t) => t === 'completed' || t === 'canceled') ? 'Done'
    : types.some((t) => t !== 'backlog') ? 'In Progress' : null;
  if (target) await moveIssue(parent, target, 'según sus subissues');
}

// Tareas que el rango marca [x] y antes no lo estaban, por cambio.
function checkedTasks(base, head, files) {
  const result = {};
  for (const name of new Set(files.filter((f) => f.endsWith('/tasks.md')).map(changeName).filter(Boolean))) {
    const headDir = findChangeDir(name, head);
    if (!headDir) continue;
    const baseDir = findChangeDir(name, base);
    const before = new Set(parseTasks(baseDir ? show(base, `${baseDir}/tasks.md`) : '', '').filter((t) => t.done).map((t) => t.key));
    const now = parseTasks(show(head, `${headDir}/tasks.md`), headDir).filter((t) => t.done && !before.has(t.key));
    if (now.length) result[name] = now;
  }
  return result;
}

// ---------- PRD.md y TRASPASO.md ----------
function traspasoItems(md) {
  if (!md) return [];
  const start = md.search(/^## Siguiente/m);
  if (start < 0) return [];
  const rest = md.slice(start).split('\n').slice(1);
  const end = rest.findIndex((l) => /^## /.test(l));
  const lines = end < 0 ? rest : rest.slice(0, end);
  const items = [];
  let blocked = false;
  for (const line of lines) {
    if (/^\S/.test(line) && !/^(\d+\.|-)\s/.test(line)) { blocked = /^Bloquead/i.test(line); continue; }
    const m = line.match(/^(?:\d+\.|-)\s+(.+)$/);
    if (!m) continue;
    const text = m[1].trim();
    const bold = text.match(/^\*\*(.+?)\*\*/);
    const raw = bold ? bold[1] : text.split(/:\s/)[0];
    const name = raw.replace(/[:.]\s*$/, '').replace(/\*\*/g, '').trim().slice(0, 150);
    items.push({ name, text, blocked });
  }
  return items;
}

function prdItems(md) {
  if (!md) return [];
  return md.split(/^(?=### )/m).filter((s) => s.startsWith('### ')).map((s) => {
    const [first, ...body] = s.split('\n');
    return { name: first.slice(4).trim(), text: body.join('\n').replace(/\n---\s*$/, '').trim(), blocked: false };
  });
}

async function syncDocs(base, head, files, prRef) {
  const sources = [
    { path: 'docs/TRASPASO.md', label: 'TRASPASO', project: PROJECTS.mvp, parse: traspasoItems },
    { path: 'docs/PRD.md', label: 'PRD', project: PROJECTS.evolutivos, parse: prdItems },
  ];
  for (const src of sources.filter((s) => files.includes(s.path))) {
    const before = new Map(src.parse(show(base, src.path)).map((i) => [i.name, i.text]));
    for (const item of src.parse(show(head, src.path))) {
      const isNew = !before.has(item.name);
      if (!isNew && before.get(item.name) === item.text) continue;
      const title = `${src.label} · ${item.name}`;
      const description = `${item.text}\n\n**Fuente:** [${src.path}](${REPO_URL}${src.path})${prRef ? `, integrado en ${prRef}` : ''}.`;
      const issue = await findByTitle(title);
      if (issue) {
        if (issue.description !== description) await updateIssue(issue, { description }, 'descripción actualizada');
      } else if (isNew) {
        const labels = [src.label, ...(item.blocked ? ['bloqueado'] : [])];
        await createIssue({ title, description, projectId: await projectId(src.project), stateId: stateId('Backlog'),
          labelIds: await Promise.all(labels.map(labelId)) });
      }
    }
  }
}

// ---------- Referencias en el PR ----------
async function referencedIssues(text) {
  const found = [];
  for (const id of new Set(text.match(new RegExp(`\\b${TEAM_KEY}-\\d+\\b`, 'g')) || [])) {
    const d = await gql(`query($id:String!){ issue(id:$id){ ${ISSUE} } }`, { id }).catch(() => null);
    if (d?.issue) found.push(d.issue);
  }
  for (const id of new Set(text.match(/\b(?:CU|T)-1\.\d{2}\.\d{2}\b/g) || [])) {
    found.push(...(await findByTitlePrefix(`${id} `)));
  }
  return found;
}

async function movePr({ base, head, text, prNumber }, stateName) {
  const files = git('diff', '--name-only', base, head).split('\n').filter(Boolean);
  const why = prNumber ? `PR #${prNumber}` : 'PR';
  for (const [name, tasks] of Object.entries(checkedTasks(base, head, files))) {
    log(`OpenSpec · ${name}: ${tasks.length} tarea(s) marcada(s) [x] (${tasks.map((t) => t.key).join(', ')})`);
    const parent = await findByTitle(`OpenSpec · ${name}`);
    if (!parent) { log(`OpenSpec · ${name}: no está en Linear todavía.`); continue; }
    const kids = await children(parent.id);
    for (const task of tasks) {
      const issue = kids.find((i) => taskMatches(i, task));
      if (issue) await moveIssue(issue, stateName, why);
    }
    await refreshParent(parent, kids);
  }
  for (const issue of await referencedIssues(text)) await moveIssue(issue, stateName, why);
  return files;
}

// ---------- main ----------
async function main() {
  if (!KEY) { log('LINEAR_API_KEY no está definida: no se sincroniza con Linear.'); return; }
  if (!['pr-opened', 'pr-merged', 'openspec'].includes(command)) {
    console.error('Uso: sync.mjs pr-opened|pr-merged [--base <ref>] [--head <ref>] [--text "..."] [--dry] | openspec <cambio>... [--dry]');
    process.exit(2);
  }
  await loadTeam();
  if (command === 'openspec') {
    const names = args.slice(1).filter((a) => !a.startsWith('--'));
    for (const name of names) await syncChange(name, 'HEAD', { moveDone: true });
    return;
  }
  const range = resolveRange();
  log(`Rango ${range.base}..${range.head}${range.prNumber ? ` (PR #${range.prNumber})` : ''}`);
  if (command === 'pr-opened') { await movePr(range, 'In Review'); return; }
  const files = git('diff', '--name-only', range.base, range.head).split('\n').filter(Boolean);
  for (const name of new Set(files.map(changeName).filter(Boolean))) await syncChange(name, range.head, { moveDone: false });
  await syncDocs(range.base, range.head, files, range.prNumber ? `#${range.prNumber}` : '');
  await movePr(range, 'Done');
}

main().catch((e) => { console.error(e.message); process.exitCode = 1; });
