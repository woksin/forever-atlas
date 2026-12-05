import { createHash } from 'node:crypto';
import { constants, createReadStream, createWriteStream } from 'node:fs';
import { mkdtemp, open, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pipeline } from 'node:stream/promises';
import { createGunzip } from 'node:zlib';

export const requiredDatabases = ['chronicle.db', 'chronicle+ForeverAtlas.db'];
export const backupFiles = [...requiredDatabases, 'market.db']
    .flatMap(database => ['', '-journal', '-wal', '-shm'].map(suffix => database + suffix));
const allowedFiles = new Set(backupFiles);
const blockBytes = 512;
const maxEntries = 12;
const maxFileBytes = 4 * 1024 ** 3;
const maxTotalBytes = 8 * 1024 ** 3;
const maxCompressedBytes = maxTotalBytes + 16 * 1024 ** 2;
const maxEndBlocks = 20;
const maxManifestBytes = 4096;

async function withBackupInput(path, use) {
    const file = await open(path, constants.O_RDONLY | (constants.O_NONBLOCK ?? 0));
    try {
        if (!(await file.stat()).isFile()) throw new Error('Backup input must be an ordinary file.');
        return await use(file);
    } finally {
        await file.close();
    }
}

export async function readBackupManifest(path) {
    return withBackupInput(path, async file => {
        const chunks = [];
        const stream = file.createReadStream({ autoClose: false, start: 0, end: maxManifestBytes });
        for await (const chunk of stream) chunks.push(chunk);
        const content = Buffer.concat(chunks);
        if (content.length > maxManifestBytes) throw new Error('Backup manifest exceeds the size limit.');
        return JSON.parse(content.toString('utf8'));
    });
}

export async function withVerifiedBackup(archive, expectedHash, use) {
    const directory = await mkdtemp(join(tmpdir(), 'forever-atlas-restore-'));
    try {
        // Check and restore the same private snapshot, not two opens of the caller's archive.
        const copy = join(directory, 'backup.tar.gz');
        const hash = createHash('sha256');
        let bytes = 0;
        await withBackupInput(archive, file => pipeline(
            file.createReadStream({ autoClose: false }),
            async function* (source) {
                for await (const chunk of source) {
                    bytes += chunk.length;
                    if (bytes > maxCompressedBytes) throw new Error('Compressed backup exceeds the size limit.');
                    hash.update(chunk);
                    yield chunk;
                }
            },
            createWriteStream(copy, { flags: 'wx', mode: 0o600 }),
        ));
        if (hash.digest('hex') !== expectedHash) throw new Error('Backup checksum does not match.');
        await validateArchive(copy);
        return await use(copy);
    } finally {
        await rm(directory, { recursive: true, force: true });
    }
}

export async function validateArchive(archive) {
    await pipeline(createReadStream(archive), createGunzip(), async source => {
        const tar = new TarInput(source);
        const seen = new Map();
        let total = 0;
        for await (const { name, size } of members(tar)) {
            if (seen.size === maxEntries) throw new Error('Backup archive exceeds the entry limit.');
            if (seen.has(name)) throw new Error('Backup archive contains a duplicate member.');
            total += size;
            if (size > maxFileBytes || total > maxTotalBytes) throw new Error('Backup archive exceeds the uncompressed size limits.');
            seen.set(name, size);
            await tar.skip(Math.ceil(size / blockBytes) * blockBytes);
        }
        if (requiredDatabases.some(name => !seen.get(name))) throw new Error('Backup archive is missing a required database.');
    });
}

async function* members(tar) {
    while (true) {
        const header = await tar.block();
        if (!header) throw new Error('Backup archive is missing its end marker.');
        if (allZero(header)) break;
        verifyHeader(header);
        yield { name: readName(header.subarray(0, 100)), size: readOctal(header.subarray(124, 136)) };
    }
    await verifyEnd(tar);
}

function verifyHeader(header) {
    const magic = header.toString('latin1', 257, 265);
    // Only flat USTAR files (including BusyBox's GNU magic), not prefix paths, links,
    // sparse files or PAX/GNU extensions that override the name, type or size.
    if (![0, 48].includes(header[156]) || !['ustar\x0000', 'ustar  \0'].includes(magic)) {
        throw new Error('Backup archive contains an unsupported member type or header.');
    }
    if (!allZero(header.subarray(157, 257)) || !allZero(header.subarray(345))) {
        throw new Error('Backup archive contains unsupported member metadata.');
    }
    let checksum = 0;
    for (let i = 0; i < header.length; i++) checksum += i >= 148 && i < 156 ? 32 : header[i];
    if (checksum !== readOctal(header.subarray(148, 156))) throw new Error('Backup archive member checksum does not match.');
}

function readName(path) {
    const end = path.indexOf(0);
    if (end === -1 || !allZero(path.subarray(end))) throw new Error('Backup archive contains an invalid member name.');
    const stored = path.toString('latin1', 0, end);
    const name = stored.startsWith('./') ? stored.slice(2) : stored;
    if (!allowedFiles.has(name)) throw new Error('Backup archive contains an unexpected member path.');
    return name;
}

function readOctal(bytes) {
    const match = /^ *([0-7]+)[\0 ]*(?![\s\S])/.exec(bytes.toString('latin1'));
    if (!match) throw new Error('Backup archive contains an invalid numeric field.');
    return Number.parseInt(match[1], 8);
}

function allZero(bytes) {
    return bytes.every(byte => byte === 0);
}

async function verifyEnd(tar) {
    const second = await tar.block();
    if (!second || !allZero(second)) throw new Error('Backup archive is missing its end marker.');
    for (let blocks = 2; ; blocks++) {
        const trailing = await tar.block();
        if (!trailing) return;
        if (blocks === maxEndBlocks || !allZero(trailing)) throw new Error('Backup archive contains trailing data.');
    }
}

class TarInput {
    #iterator;
    #chunk = Buffer.alloc(0);

    constructor(source) {
        this.#iterator = source[Symbol.asyncIterator]();
    }

    async block() {
        const buffer = Buffer.alloc(blockBytes);
        return await this.#consume(blockBytes, buffer) ? buffer : null;
    }

    async skip(bytes) {
        if (bytes && !await this.#consume(bytes)) throw new Error('Backup archive is truncated.');
    }

    async #consume(bytes, buffer) {
        let offset = 0;
        while (offset < bytes) {
            if (!this.#chunk.length && !await this.#advance()) {
                if (offset) throw new Error('Backup archive is truncated.');
                return false;
            }
            const count = Math.min(bytes - offset, this.#chunk.length);
            if (buffer) this.#chunk.copy(buffer, offset, 0, count);
            this.#chunk = this.#chunk.subarray(count);
            offset += count;
        }
        return true;
    }

    async #advance() {
        const next = await this.#iterator.next();
        if (next.done) return false;
        this.#chunk = next.value;
        return true;
    }
}
