import { spawnSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { closeSync, createReadStream, openSync, statSync, unlinkSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { backupFiles, readBackupManifest, requiredDatabases, validateArchive, withVerifiedBackup } from './local-backup.mjs';

const root = fileURLToPath(new URL('../', import.meta.url));
const [action, input, ...extra] = process.argv.slice(2);
const packageRids = ['win-x64', 'osx-arm64', 'linux-x64'];
const archive = input && resolve(input);
const manifest = archive && `${archive}.json`;
const dataTool = ['run', '--rm', '-T', '--no-deps', 'data-tool', 'sh', '-ec'];
const requireDatabases = requiredDatabases.map(name => `test -s ${name}`).join(' && ');

function requireFrontend(directory) {
    const index = statSync(resolve(directory, 'wwwroot/index.html'), { throwIfNoEntry: false });
    if (!index?.isFile() || !index.size) {
        throw new Error(`Missing built frontend in ${directory}/wwwroot. Build the Vite site before packaging.`);
    }
}

function publishLocal(rid) {
    requireFrontend(resolve(root, 'ForeverAtlas'));
    for (const target of rid ? [rid] : packageRids) {
        const output = resolve(root, 'artifacts/publish', target);
        const result = spawnSync('dotnet', [
            'publish', 'ForeverAtlas/ForeverAtlas.csproj', '-c', 'Release', '-r', target, '--self-contained',
            '-p:CratisProxiesSkip=true', '-o', output,
        ], { cwd: root, stdio: 'inherit' });
        if (result.error) throw result.error;
        if (result.status !== 0) throw new Error(`Publish failed for ${target} (${result.status ?? result.signal}).`);
        requireFrontend(output);
    }
}

function docker(args, stdio = 'inherit') {
    const result = spawnSync('docker', args, { cwd: root, stdio, encoding: 'utf8' });
    if (result.error) throw result.error;
    if (result.status !== 0) throw new Error(`Docker failed (${result.status ?? result.signal}). See the preceding diagnostics.`);
    return result.stdout?.trim();
}

function compose(args, stdio) {
    return docker(['compose', ...args], stdio);
}

function version() {
    const images = compose(['config', '--images'], ['ignore', 'pipe', 'inherit']);
    const match = /^forever-atlas\/app:(\d+\.\d+\.\d+(?:-[A-Za-z0-9.-]+)?)$/m.exec(images);
    if (!match) throw new Error('Set FA_VERSION in .env to the version in the alpha bundle filename.');
    return match[1];
}

function requireStopped() {
    const capture = ['ignore', 'pipe', 'inherit'];
    const writers = compose(['ps', '--all', '--quiet', 'app', 'chronicle'], capture).split(/\s+/).filter(Boolean);
    if (!writers.length) return;
    const states = docker(['container', 'inspect', '--format', '{{.State.Status}}', ...writers], capture).split(/\s+/);
    if (states.some(state => !['created', 'exited', 'dead'].includes(state))) {
        throw new Error('Both app and Chronicle must be stopped. Stop them before proceeding.');
    }
}

async function sha256(path) {
    const hash = createHash('sha256');
    for await (const chunk of createReadStream(path)) hash.update(chunk);
    return hash.digest('hex');
}

// ExportAudience: Private. This is the owner’s offline workspace backup.
async function backup() {
    const release = version();
    const fd = openSync(archive, 'wx', 0o600);
    try {
        try {
            compose(['stop', 'app']);
            compose(['stop', 'chronicle']);
            requireStopped();
            // Archive only the allowlisted SQLite files, never the sibling device registry or Players Met history.
            compose([...dataTool, `
                cd /data/state
                ${requireDatabases} || exit 1
                set --
                for entry in ${backupFiles.join(' ')}; do
                    [ -e "$entry" ] || [ -L "$entry" ] || continue
                    [ -f "$entry" ] && [ ! -L "$entry" ] || { echo 'Unexpected backup input type.' >&2; exit 1; }
                    set -- "$@" "$entry"
                done
                tar -czf - "$@"
            `], ['ignore', fd, 'inherit']);
        } finally {
            closeSync(fd);
        }
        await validateArchive(archive);
        writeFileSync(manifest, `${JSON.stringify({ format: 1, release, sha256: await sha256(archive) })}\n`, { flag: 'wx', mode: 0o600 });
    } catch (error) {
        unlinkSync(archive);
        throw error;
    }
    console.log('Backup written with its .json manifest. Both services are stopped; start them when ready.');
    console.log('Private backup. Contains personal data. Keep it for your own use.');
}

async function restore() {
    const metadata = await readBackupManifest(manifest);
    if (metadata?.format !== 1 || metadata.release !== version()) {
        throw new Error('Backup format or version does not match. Restore using the exact original release first.');
    }
    if (typeof metadata.sha256 !== 'string' || !/^[0-9a-f]{64}$/.test(metadata.sha256)) throw new Error('Backup checksum does not match.');
    await withVerifiedBackup(archive, metadata.sha256, copy => {
        requireStopped();
        compose(['run', '--rm', '-T', '--no-deps', 'storage-init']);
        const fd = openSync(copy, 'r');
        try {
            compose([...dataTool, `
                state=/data/state
                if [ -n "$(ls -A "$state")" ]; then
                    echo 'Restore requires a new, empty Compose project. Existing data was not changed.' >&2
                    exit 1
                fi
                stage=$(mktemp -d /data/.restore.XXXXXXXX)
                trap 'rm -rf "$stage"' EXIT
                cd "$stage"
                tar -xzf -
                ${requireDatabases} || exit 1
                cd /data
                mv -T "$stage" "$state"
            `], [fd, 'inherit', 'inherit']);
        } finally {
            closeSync(fd);
        }
    });
    console.log('Restore staged in the new project. Start it and verify data before returning to use.');
}

try {
    if (action === 'start' && !input && !extra.length) {
        const release = version();
        docker(['load', '--input', `forever-atlas-images-${release}.tar.gz`]);
        compose(['up', '-d', '--no-build', '--wait', '--wait-timeout', '240']);
    } else if (action === 'package' && (!input || packageRids.includes(input)) && !extra.length) {
        publishLocal(input);
    } else if (action === 'erasure-code' && !input && !extra.length) {
        compose(['exec', '-T', 'app', '/bin/busybox', 'cat', '/data/erasure/owner-code']);
    } else if (action === 'backup' && archive && !extra.length) {
        await backup();
    } else if (action === 'restore' && archive && !extra.length) {
        await restore();
    } else {
        throw new Error('Usage: node scripts/local.mjs start | package [win-x64|osx-arm64|linux-x64] | erasure-code | backup <archive.tar.gz> | restore <archive.tar.gz>');
    }
} catch (error) {
    console.error(error.message);
    process.exitCode = 1;
}
