import { mkdirSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';
import {
    ApiUnavailable, ProbeError, loopback, queryRows, serverError, requireProof, resultsDir, verifyBridgedDiagnostics, verifyVolume, workbench
} from './stack.mjs';

const diagnostics = '/api/diagnostics/health';
// Arc answers a one-shot GET on an observable query with 202 unless it is asked to wait for the first result.
const firstResult = { waitForFirstResult: 'true', waitForFirstResultTimeout: '10' };
const workspaceList = `/api/workspaces/workspace/listing/all-workspaces?${new URLSearchParams(firstResult)}`;
const observerId = 'workspace-source-index';
const convergenceSeconds = 120;
const createEvent = 'workspace-created';
const checks = {
    sharedVolume: 'Shared SQLite volume',
    diagnosticsLoopback: 'Diagnostics on app-container loopback',
    diagnosticsBridge: 'Diagnostics on published port',
    demo: 'Synthetic workspace and roster imported',
    observer: 'Erasure reactor registration and progress',
    deletion: 'Workspace deletion and removal from queries'
};
const results = Object.fromEntries(Object.keys(checks).map(key => [key, { status: 'UNPROVEN', detail: 'Not reached.' }]));

function report() {
    mkdirSync(resultsDir, { recursive: true });
    writeFileSync(join(resultsDir, 'results.json'), `${JSON.stringify(results, null, 2)}\n`);
    const rows = Object.entries(results).map(([key, { status, detail }]) => `| ${checks[key]} | ${status} | ${detail} |`);
    writeFileSync(join(resultsDir, 'RESULTS.md'), [
        '# Disposable runtime proof', '',
        'Topology: app loopback and published port 8080; Chronicle TLS on the project bridge, store `ForeverAtlas`, namespace `Default`.', '',
        '| Check | Result | Evidence |', '| --- | --- | --- |', ...rows, '',
        'Scope: demo data only. This is not D6b old/new subscription and schema parity, persisted erasure-index selection, or irreversible erasure evidence.', ''
    ].join('\n'));
}

async function check(key, run) {
    try {
        results[key] = { status: 'PASS', detail: await run() };
    } catch (error) {
        results[key] = {
            status: error instanceof ApiUnavailable ? 'UNPROVEN' : 'FAIL',
            detail: error instanceof ProbeError ? error.message : 'Unexpected probe error (details withheld).'
        };
    }
    report();
    return results[key].status === 'PASS';
}

async function waitForProjection(read, message) {
    // Poll successful snapshots for asynchronous convergence; do not retry a failed HTTP/query response.
    const deadline = Date.now() + convergenceSeconds * 1000;
    do {
        const value = await read();
        if (value) return value;
        if (Date.now() < deadline) await sleep(1000);
    } while (Date.now() < deadline);
    throw new ProbeError(message);
}

async function proveObserver(workspaceId) {
    // Routes/fields from Chronicle v19.208.0's generated Workbench queries. No database file reads.
    const get = await workbench();
    const eventSequenceId = 'event-log';
    const events = await get('sequences/for-event-source-id-and-event-types', {
        eventSequenceId, eventSourceId: workspaceId, eventTypeIds: createEvent
    });
    const creation = events.find(({ context }) => context?.eventType?.id === createEvent && context.eventSourceId === workspaceId);
    const sequence = creation?.context.sequenceNumber;
    requireProof(Number.isSafeInteger(sequence) && sequence >= 0, 'Chronicle did not return the demo creation event and sequence.');

    await waitForProjection(async () => {
        const observers = await get('observation/all-observers');
        const reactor = observers.find(({ id }) => id === observerId);
        if (!reactor) return false;
        requireProof((reactor.type === 1 || reactor.type === 'reactor') && reactor.eventSequenceId === eventSequenceId &&
            reactor.eventTypes?.some(event => event.id === createEvent && event.generation === 1),
            'Erasure reactor registration did not include workspace-created generation 1.');
        return reactor.isSubscribed === true && reactor.handledEventCount > 0 && Number.isSafeInteger(reactor.lastHandledEventSequenceNumber) &&
            reactor.lastHandledEventSequenceNumber >= sequence;
    }, `Erasure reactor missing or did not handle events through the demo creation sequence within ${convergenceSeconds} seconds.`);

    const failures = await get('observation/all-failed-partition-groups', { observerId });
    requireProof(failures.length === 0, 'Chronicle reported failed partitions for the erasure reactor.');
    return 'Workbench listed the reactor and workspace-created subscription; handled progress reached the demo creation sequence with no failed partitions.';
}

async function prove() {
    if (!await check('sharedVolume', () => {
        verifyVolume();
        return 'App and Chronicle mount the same project-owned atlas-data named volume at /data.';
    })) return;

    await check('diagnosticsLoopback', () => {
        const health = loopback(diagnostics);
        requireProof(health?.app?.architecture === 'X64' && health.chronicle?.status === 'Healthy',
            'Loopback Diagnostics did not report an x64 app and Healthy Chronicle.');
        return 'Direct loopback returned HTTP 200 and Healthy Chronicle.';
    });
    await check('diagnosticsBridge', async () => {
        await verifyBridgedDiagnostics(diagnostics);
        return 'Published port returned HTTP 404.';
    });

    let cookie;
    let workspaceId;
    let characterList;
    const workspaces = () => queryRows(loopback(workspaceList, { cookie }));
    const characters = () => queryRows(loopback(characterList, { cookie }));
    if (!await check('demo', async () => {
        cookie = loopback('/api/local-session', { status: 204 });
        const created = loopback('/api/accounts/import/demo', { cookie, body: {} });
        requireProof(created?.isSuccess === true && typeof created.response === 'string' &&
            /^[a-f\d]{8}(-[a-f\d]{4}){3}-[a-f\d]{12}$/i.test(created.response),
        'Demo import command did not return success and a workspace ID.');
        workspaceId = created.response;
        characterList = `/api/characters/roster/directory/characters-in-workspace?${new URLSearchParams({ workspaceId, ...firstResult })}`;
        await waitForProjection(
            () => workspaces()?.some(({ id }) => id === workspaceId) === true && characters()?.length > 0,
            `Demo workspace and roster did not both appear within ${convergenceSeconds} seconds.`);
        return 'Import returned HTTP 200/success; the new workspace and nonempty roster were visible.';
    })) return;

    await check('observer', () => proveObserver(workspaceId));
    await check('deletion', async () => {
        const deleted = loopback('/api/workspaces/workspace/deletion', { cookie, body: { workspaceId, confirmation: 'DELETE' } });
        requireProof(deleted?.isSuccess === true, 'Deletion command returned HTTP 200 without success.');
        // Deletion appends one removal per workspace stream, so the kernel can be briefly busy. Count server errors as
        // evidence instead of hiding them, and still require both queries to converge with HTTP 200.
        let serverErrors = 0;
        const rows = path => {
            const body = loopback(path, { cookie, tolerateServerError: true });
            if (body === serverError) { serverErrors++; return null; }
            return queryRows(body);
        };
        await waitForProjection(
            () => {
                const listed = rows(workspaceList);
                const roster = rows(characterList);
                return listed !== null && roster !== null && !listed.some(({ id }) => id === workspaceId) && roster.length === 0;
            },
            `Workspace and roster were not both absent from successful queries within ${convergenceSeconds} seconds (${serverErrors} HTTP 5xx responses).`);
        return `Deletion returned HTTP 200/success; the workspace disappeared from the listing and its roster became empty (${serverErrors} transient HTTP 5xx query responses before convergence).`;
    });
}

// Evidence only: observer ids, failure kinds, attempt counts and top code frames; never partition keys, messages or data.
async function recordFailedPartitions() {
    const lines = ['Unresolved failed partitions reported by Chronicle Workbench (all observers).'];
    try {
        const get = await workbench();
        const groups = await get('observation/all-failed-partition-groups');
        lines.push(`Groups: ${groups.length}`);
        for (const { observerId, kind, partitionCount, quarantinedCount } of groups.slice(0, 40)) {
            const id = /^[\w.:`+-]{1,120}$/.test(observerId ?? '') ? observerId : '(unlisted id)';
            lines.push(`${id} kind=${kind} partitions=${partitionCount} quarantined=${quarantinedCount}`);
        }
    } catch (error) {
        lines.push(error instanceof ProbeError ? `Unavailable: ${error.message}` : 'Unavailable (details withheld).');
    }
    mkdirSync(resultsDir, { recursive: true });
    writeFileSync(join(resultsDir, 'failed-partitions.txt'), `${lines.join('\n')}\n`);
}

report();
if (!process.argv.includes('--initialize')) {
    await prove();
    await recordFailedPartitions();
    process.exitCode = Object.values(results).some(({ status }) => status !== 'PASS') ? 1 : 0;
}
