import { appendFile, readFile, writeFile } from 'node:fs/promises';
import { arch, cpus, platform, totalmem } from 'node:os';
import { join } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';

const fixtureDirectory = process.argv[2];
if (!fixtureDirectory) throw new Error('Usage: node scripts/measure-perf.mjs <fixture-directory>');

// Keep this origin fixed: this process sends the app's local session cookie and makes mutating requests.
const origin = 'http://127.0.0.1:5000';
const marketKey = 'synthetic/stress-fixture/synthetic';
const inventoryRoute = '/api/inventory/holdings/search/inventory-for-workspace';
const sampleCount = 20;
const warningRatio = 1.2;
const failureRatio = 2;
const report = {
  commit: process.env.GITHUB_SHA,
  measuredAt: new Date().toISOString(),
  machine: {
    class: process.env.PERF_MACHINE_CLASS ?? 'local',
    image: process.env.ImageVersion,
    os: platform(), architecture: arch(), cpu: cpus()[0]?.model, logicalCpus: cpus().length, memoryBytes: totalmem(),
  },
  warningRatio,
  failureRatio,
  measurements: [],
};
let cookie;

async function request(path, { method = 'GET', body, timeout = 45_000 } = {}) {
  const headers = { Origin: origin, 'Accept-Encoding': 'identity', 'X-Forever-Atlas-Request': '1' };
  if (cookie) headers.Cookie = cookie;
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const started = performance.now();
  const response = await fetch(origin + path, { method, headers, body, redirect: 'error', signal: AbortSignal.timeout(timeout) });
  if (!response.ok) {
    await response.body?.cancel();
    throw new Error(`${method} ${path.split('?')[0]} returned HTTP ${response.status}`);
  }
  const buffer = await response.arrayBuffer();
  const elapsed = performance.now() - started;
  let value = null;
  if (buffer.byteLength) {
    try {
      value = JSON.parse(Buffer.from(buffer).toString('utf8'));
    } catch {
      throw new Error(`${method} ${path.split('?')[0]} did not return JSON`);
    }
  }
  return { value, elapsed, bytes: buffer.byteLength, response };
}

async function command(path, payload) {
  const result = await request(path, { method: 'POST', body: JSON.stringify(payload), timeout: 90_000 });
  if (result.value?.isSuccess !== true) throw new Error(`${path}: command did not succeed`);
  return { data: result.value.response, elapsed: result.elapsed, bytes: result.bytes };
}

async function query(path, parameters) {
  const result = await request(`${path}?${new URLSearchParams(parameters)}`);
  if (result.value?.isReady === false) return { ...result, data: null };
  if (result.value?.isSuccess !== true) throw new Error(`${path}: query did not succeed`);
  return { ...result, data: result.value.data };
}

async function waitFor(label, probe, timeout, retryErrors = false) {
  const deadline = performance.now() + timeout;
  do {
    try {
      const result = await probe();
      if (result) return result;
    } catch (error) {
      if (!retryErrors) throw error;
    }
    await delay(1000);
  } while (performance.now() < deadline);
  throw new Error(`Timed out waiting for ${label}`);
}

function record(name, unit, samples, target = null) {
  const sorted = [...samples].sort((a, b) => a - b);
  const actual = sorted[Math.ceil(sorted.length * 0.95) - 1];
  const status = target === null ? 'report only' : actual > target * failureRatio ? 'fail'
    : actual > target * warningRatio ? 'warn' : actual > target ? 'over target' : 'met';
  report.measurements.push({ name, unit, actual, target, status, samples });
}

async function measureQuery(name, target, run, verify, sizeTarget) {
  // Warm the exact query shape once outside the sample window.
  const samples = [];
  for (let sample = 0; sample <= sampleCount; sample++) {
    const { data, elapsed, bytes } = await run();
    if (!verify(data)) throw new Error(`${name}: incomplete or unexpected query data`);
    if (sample > 0) samples.push({ elapsed, bytes });
  }
  record(name, 'ms', samples.map(sample => sample.elapsed), target);
  if (sizeTarget) record(`${name} response`, 'bytes', samples.map(sample => sample.bytes), sizeTarget);
}

function inventoryHasStacks(data, stacks) {
  return Array.isArray(data?.rows) && data.rows.reduce((count, row) => count + row.stacks, 0) === stacks;
}

async function measureScreens(workspaceId, fixture) {
  const workspace = { workspaceId };
  const today = () => query('/api/today/overview/summary-for-workspace', { ...workspace, waitForFirstResult: true });
  const prices = () => query('/api/market/prices/current/prices-in-market', { marketKey, waitForFirstResult: true });
  const inventory = () => query(inventoryRoute, workspace);
  const hasSummary = data => data?.characterCount === fixture.characters && data.isDemo === true;
  const hasPrices = data => Array.isArray(data) && data.length === 500;
  const hasInventory = data => data?.isDemo === true && inventoryHasStacks(data, fixture.stacks);

  await waitFor('full stress inventory', async () => hasInventory((await inventory()).data), 180_000);
  await waitFor('stress market', async () => hasPrices((await prices()).data), 180_000);
  await waitFor('stress account summary', async () => hasSummary((await today()).data), 180_000);
  await measureQuery('Today summary API', 1000, today, hasSummary);
  await measureQuery('Today advisor API', 2500,
    () => query('/api/today/advice/current/advice-for-workspace', { ...workspace, marketKey }), data => data?.hasCharacters && data.isDemo);
  await measureQuery('Inventory API', 1500, inventory, hasInventory, 5_000_000);
  await measureQuery('Market prices API', 1500, prices, hasPrices);
  for (const term of ['stress', '00042', '9700042', 'zz']) {
    await measureQuery(`Global search API: ${term}`, 300,
      () => query('/api/workspaces/search/finding/search-workspace', { ...workspace, term }),
      data => data?.isDemo && data.isSearched && data.term === term && (data.groups.length > 0) === (term !== 'zz'));
  }
}

async function measureImports(fixture) {
  const lua = await readFile(join(fixtureDirectory, 'synthetic-perf.lua'), 'utf8');
  const backup = await readFile(join(fixtureDirectory, 'synthetic-perf.workspace.json'), 'utf8');
  async function catchUp(workspaceId, label, started, target) {
    if (typeof workspaceId !== 'string' || !workspaceId) throw new Error(`${label}: missing workspace identity`);
    await waitFor(`${label} inventory observation`, async () => {
      const { data } = await query(inventoryRoute, { workspaceId });
      return inventoryHasStacks(data, fixture.stacks) &&
        data.locations.filter(location => ['bags', 'bank'].includes(location.location) &&
          Date.parse(location.observedAt) === Date.parse(fixture.observedAt)).length === fixture.characterCount * 2;
    }, 180_000);
    record(`${label}: Inventory observation visible`, 'ms', [performance.now() - started], target);
  }

  const { data: workspaceId } = await command('/api/workspaces/workspace/creation', { name: 'Synthetic perf SavedVariables (not real data)' });
  if (typeof workspaceId !== 'string' || !workspaceId) throw new Error('Workspace creation did not return an identity');
  const preview = await command('/api/accounts/import/upload', { workspaceId, content: lua });
  if (preview.data?.export?.characters?.length !== fixture.characterCount || preview.data.alreadyImported) {
    throw new Error('SavedVariables preview did not return the fresh 60-character fixture');
  }
  record('SavedVariables preview', 'ms', [preview.elapsed]);
  const started = performance.now();
  const confirmation = await command('/api/accounts/import/importing', { workspaceId, export: preview.data.export });
  record('SavedVariables confirmation (reduced fixture)', 'ms', [confirmation.elapsed], 10_000);
  await catchUp(workspaceId, 'SavedVariables (reduced fixture)', started, 60_000);

  const backupPreview = await command('/api/workspaces/workspace/import/previewing', { content: backup });
  if (!backupPreview.data?.workspaceId) throw new Error('Workspace backup preview did not return a destination');
  record('Workspace backup preview', 'ms', [backupPreview.elapsed]);
  const backupStarted = performance.now();
  const imported = await command('/api/workspaces/workspace/import/importing', { content: backup, name: 'Synthetic perf workspace backup (not real data)' });
  if (imported.data !== backupPreview.data.workspaceId) throw new Error('Workspace backup did not reach the previewed destination');
  record('Workspace backup confirmation', 'ms', [imported.elapsed]);
  await catchUp(imported.data, 'Workspace backup', backupStarted, null);
}

async function run() {
  report.importFixture = JSON.parse(await readFile(join(fixtureDirectory, 'manifest.json'), 'utf8'));
  await waitFor('the app', async () => {
    const response = await fetch(`${origin}/health`, { redirect: 'error', signal: AbortSignal.timeout(5000) });
    await response.body?.cancel();
    return response.ok;
  }, 180_000, true);
  const local = await request('/api/local-session');
  cookie = local.response.headers.getSetCookie().find(value => value.startsWith('ForeverAtlas.LocalSession.'))?.split(';')[0];
  if (!cookie) throw new Error('Local session bootstrap did not issue a cookie');
  // /health only proves the web process is up; Chronicle connects in the background. Seed only after a read-model
  // query answers, so the single stress POST never races the event store connection.
  await waitFor('backend reads', async () => (await query('/api/workspaces/workspace/listing/all-workspaces', {})).data !== null, 180_000, true);
  const full = await request('/api/dev/stress-workspace?profile=full', { method: 'POST', timeout: 900_000 });
  if (full.value?.synthetic !== true || full.value.characters !== 60 || full.value.stacks !== 300_000 || full.value.priceObservations !== 365_000) {
    throw new Error('Stress endpoint did not generate the full synthetic profile');
  }
  report.stressFixture = full.value;
  report.stressGenerationMs = full.elapsed;
  await measureScreens(full.value.workspaceId, full.value);
  await measureImports(report.importFixture);
}

function summary() {
  const { machine, importFixture, measurements } = report;
  const heading = [
    '## Synthetic API performance', '',
    `Commit: ${report.commit ?? 'local'} · ${report.measuredAt}`, '',
    `Machine: ${machine.class} (${machine.os}/${machine.architecture}, ${machine.logicalCpus} logical CPUs, ${machine.cpu}, image ${machine.image ?? 'unknown'})`, '',
    `Import fixture: ${importFixture?.characterCount ?? '?'} characters, ${importFixture?.stacks ?? '?'} stacks, seed ${importFixture?.seed ?? '?'}.`, '',
    '| Measurement | p95 / single sample | CI target | Outcome |',
    '| --- | ---: | ---: | --- |',
  ];
  for (const { name, actual, unit, target, status } of measurements) {
    heading.push(`| ${name} | ${actual.toFixed(1)} ${unit} | ${target === null ? '—' : `${target} ${unit}`} | ${status} |`);
  }
  if (report.error) heading.push('', `Measurement run incomplete: ${report.error}`);
  return heading.join('\n') + '\n';
}

try {
  await run();
} catch (error) {
  report.error = error.message;
  console.error(`Measurement run incomplete: ${error.message}`);
}

await writeFile(join(fixtureDirectory, 'measurements.json'), JSON.stringify(report, null, 2) + '\n');
if (process.env.GITHUB_STEP_SUMMARY) await appendFile(process.env.GITHUB_STEP_SUMMARY, summary());
for (const { name, actual, target, unit, status } of report.measurements) {
  if (status === 'warn' || status === 'fail') {
    console.log(`::${status === 'warn' ? 'warning' : 'error'}::${name}: ${actual.toFixed(1)} ${unit}, target ${target} ${unit}`);
  }
}
if (report.error) process.exitCode = 2;
else if (report.measurements.some(measurement => measurement.status === 'fail')) process.exitCode = 1;
