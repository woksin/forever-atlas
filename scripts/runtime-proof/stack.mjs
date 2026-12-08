import { spawnSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { request } from 'node:https';
import { isIPv4 } from 'node:net';

export const resultsDir = process.env.PROOF_RESULTS;
const project = process.env.COMPOSE_PROJECT_NAME;
const origin = 'http://127.0.0.1:8080';
const appHeaders = { Origin: origin, 'X-Forever-Atlas-Request': '1', Accept: 'application/json' };
const maxResponseBytes = 1024 * 1024;

// Only construct errors from fixed labels and status codes, never subprocess output or response bodies.
export class ProbeError extends Error {}
export class ApiUnavailable extends ProbeError {}

export function requireProof(condition, message) {
    if (!condition) throw new ProbeError(message);
}

function docker(args, maxBuffer = maxResponseBytes) {
    const result = spawnSync('docker', args, { encoding: 'utf8', timeout: 20_000, maxBuffer });
    requireProof(!result.error, 'Docker probe exceeded its bounds or could not start.');
    return result;
}

export function compose(args, maxBuffer) {
    requireProof(/^runtime-proof-[0-9]+-[0-9]+$/.test(project), 'Expected a disposable runtime-proof Compose project.');
    return docker(['compose', '-p', project, '-f', 'docker-compose.yml', ...args], maxBuffer);
}

function container(service) {
    const result = compose(['ps', '-q', service]);
    const id = result.stdout.trim();
    requireProof(result.status === 0 && /^[a-f0-9]{64}$/.test(id), `Expected one Compose ${service} container.`);
    return id;
}

function inspect(id, format) {
    const result = docker(['inspect', '--format', format, id]);
    requireProof(result.status === 0, 'Container metadata lookup failed.');
    return result.stdout.trim();
}

export function verifyVolume() {
    const dataMount = '{{range .Mounts}}{{if eq .Destination "/data"}}{{.Type}}:{{.Name}}{{end}}{{end}}';
    for (const service of ['app', 'chronicle']) {
        requireProof(inspect(container(service), dataMount) === `volume:${project}_atlas-data`,
            `Compose ${service} does not mount the disposable named volume at /data.`);
    }
}

export function json(text) {
    try {
        return JSON.parse(text);
    } catch {
        throw new ProbeError('Expected a JSON response.');
    }
}

// Returns null while an observable query has not produced its first value (Arc answers HTTP 202 NotReady).
export function queryRows(body) {
    if (body === notReady) return null;
    requireProof(body?.isSuccess === true && Array.isArray(body.data), 'Query did not return a successful collection.');
    return body.data;
}

const notReady = Symbol('notReady');
export const serverError = Symbol('serverError');

// Boolean Arc result flags only; never messages or data from the body.
function resultFlags(text) {
    let body;
    try { body = JSON.parse(text); } catch { return ''; }
    const flags = ['isSuccess', 'isAuthorized', 'isValid', 'hasExceptions'].filter(name => typeof body?.[name] === 'boolean')
        .map(name => `${name}=${body[name]}`);
    return flags.length ? ` (${flags.join(', ')})` : '';
}

export function loopback(path, { status = 200, body, cookie, tolerateServerError = false } = {}) {
    const headers = Object.entries(appHeaders).map(([name, value]) => `${name}: ${value}`);
    if (cookie) headers.push(`Cookie: ${cookie}`);
    if (body) headers.push('Content-Type: application/json');
    const args = headers.flatMap(header => ['--header', header]);
    if (body) args.push('--post-data', JSON.stringify(body));
    const result = compose(['exec', '-T', 'app', '/bin/busybox', 'wget', '-S', '-O', '-', '-T', '15', ...args, `${origin}${path}`]);
    const statuses = [...result.stderr.matchAll(/^\s*HTTP\/\d\.\d (\d{3})\b/gm)].map(match => Number(match[1]));
    if (!body && status === 200 && statuses.length === 1 && statuses[0] === 202) return notReady;
    if (tolerateServerError && statuses.length === 1 && statuses[0] >= 500) return serverError;
    requireProof(statuses.length === 1 && statuses[0] === status,
        `Loopback ${path.split('?')[0]}: expected HTTP ${status}; got ${statuses.join(', ') || 'no status'}${resultFlags(result.stdout)}.`);
    if (status === 204) {
        const cookies = [...result.stderr.matchAll(/^\s*set-cookie:\s*([^;\r\n]+)/gim)].map(match => match[1]);
        requireProof(cookies.length > 0 && /^\s*x-forever-atlas-loopback:\s*1\s*$/im.test(result.stderr),
            'Bootstrap did not issue a direct-loopback session.');
        return cookies.join('; ');
    }
    requireProof(result.status === 0, 'Loopback HTTP response could not be read.');
    return json(result.stdout);
}

export async function verifyBridgedDiagnostics(path) {
    // Use the published host port, not a second request within the container.
    const result = await fetch(`${origin}${path}`, { headers: appHeaders, redirect: 'manual', signal: AbortSignal.timeout(15_000) });
    await result.body?.cancel();
    requireProof(result.status === 404, `Published Diagnostics: expected HTTP 404; got ${result.status}.`);
}

async function readResponse(response) {
    let size = 0;
    const chunks = [];
    for await (const chunk of response) {
        size += chunk.length;
        requireProof(size <= maxResponseBytes, 'Chronicle response exceeded its byte limit.');
        chunks.push(chunk);
    }
    return Buffer.concat(chunks).toString('utf8');
}

function readChronicle({ ip, ca }, path, headers, body) {
    return new Promise((resolve, reject) => {
        const req = request({
            hostname: ip, port: 35000, servername: 'chronicle', ca, path,
            method: body ? 'POST' : 'GET', headers: { Host: 'chronicle:35000', Accept: 'application/json', ...headers },
            signal: AbortSignal.timeout(15_000)
        }, response => {
            readResponse(response).then(text => resolve({ status: response.statusCode, type: response.headers['content-type'], text }), reject);
        });
        req.on('error', () => reject(new ProbeError('Chronicle TLS/HTTP request failed.')));
        req.end(body);
    });
}

function chronicleJson({ status, type, text }) {
    const routeMissing = status === 404 || status === 405;
    const fallbackPage = status === 200 && type?.startsWith('text/html');
    if (routeMissing || fallbackPage) {
        throw new ApiUnavailable('Pinned kernel did not expose the expected Workbench HTTP API.');
    }
    requireProof(status === 200, `Chronicle API returned HTTP ${status}.`);
    return json(text);
}

export async function workbench() {
    // Resolve only this project's internal bridge IP. Keep kernel ports unpublished and verify its TLS identity.
    const ip = inspect(container('chronicle'), `{{(index .NetworkSettings.Networks "${project}_default").IPAddress}}`);
    requireProof(isIPv4(ip), 'Chronicle is not on the expected Compose bridge.');
    const connection = { ip, ca: readFileSync('certs/ca.pem') };
    const clientSecret = process.env.FA_CLIENT_SECRET;
    requireProof(clientSecret, 'Missing the disposable Chronicle client credential.');
    const form = new URLSearchParams({ grant_type: 'client_credentials', client_id: 'forever-atlas', client_secret: clientSecret }).toString();
    const token = chronicleJson(await readChronicle(connection, '/connect/token', {
        'Content-Type': 'application/x-www-form-urlencoded', 'Content-Length': Buffer.byteLength(form)
    }, form)).access_token;
    requireProof(typeof token === 'string' && token.length > 0, 'Chronicle did not issue a client token.');
    return async (path, parameters = {}) => {
        // Workbench queries are Arc queries too: observable ones answer 202 unless asked to wait for the first result.
        const query = new URLSearchParams({
            ...parameters, eventStore: 'ForeverAtlas', namespace: 'Default', waitForFirstResult: 'true', waitForFirstResultTimeout: '10'
        });
        const result = await readChronicle(connection, `/api/${path}?${query}`, { Authorization: `Bearer ${token}` });
        return queryRows(chronicleJson(result));
    };
}
