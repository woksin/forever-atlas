import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { mkdtemp, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { test } from 'node:test';
import { gzipSync } from 'node:zlib';
import { withVerifiedBackup } from './local-backup.mjs';

function member(name) {
    const header = Buffer.alloc(512);
    header.write(name);
    header.write('0000600\0', 100);
    header.write('00000000001\0', 124);
    header.fill(32, 148, 156);
    header.write('0', 156);
    header.write('ustar\x0000', 257);
    const sum = header.reduce((total, byte) => total + byte, 0);
    header.write(sum.toString(8).padStart(6, '0') + '\0 ', 148);
    return Buffer.concat([header, Buffer.alloc(512, 1)]);
}

for (const path of ['../market.db', '/market.db']) {
    test(`restore rejects archive member ${path} before staging`, async () => {
        const directory = await mkdtemp(join(tmpdir(), 'forever-atlas-archive-spec-'));
        try {
            const archive = join(directory, 'backup.tar.gz');
            async function verify(name, stage) {
                const bytes = gzipSync(Buffer.concat([
                    member('chronicle.db'), member('chronicle+ForeverAtlas.db'), member(name), Buffer.alloc(1024),
                ]));
                await writeFile(archive, bytes);
                return withVerifiedBackup(archive, createHash('sha256').update(bytes).digest('hex'), stage);
            }

            // Establish that the same fixture with an allowed member reaches staging.
            assert.equal(await verify('market.db', () => true), true);
            let staged = false;
            await assert.rejects(() => verify(path, () => { staged = true; }));
            assert.equal(staged, false);
        } finally {
            await rm(directory, { recursive: true, force: true });
        }
    });
}
