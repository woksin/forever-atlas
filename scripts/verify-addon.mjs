import { execFileSync } from 'node:child_process';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';

const [archive] = process.argv.slice(2);
if (!archive || process.argv.length !== 3) {
    throw new Error('Usage: node scripts/verify-addon.mjs <addon.zip>');
}

const source = new URL('../addon/', import.meta.url);
const toc = readFileSync(new URL('ForeverAtlas/ForeverAtlas.toc', source));
const files = toc.toString('utf8').split(/\r?\n/).filter(line => line && !line.startsWith('#'));
if (files.some(line => !/^([a-zA-Z]+\/)?[a-zA-Z][a-zA-Z0-9]*\.lua$/.test(line))) {
    throw new Error('Unsupported entry in the source addon TOC.');
}

const expected = new Set(['ForeverAtlas.toc', 'LICENSE', 'README.md', 'CHANGELOG.md', ...files]
    .map(file => `ForeverAtlas/${file}`));
if (expected.size !== files.length + 4) {
    throw new Error('Duplicate entry in the source addon TOC.');
}

const path = resolve(archive);
const env = { PATH: process.env.PATH, LC_ALL: 'C', TZ: 'UTC' };
const listing = (...args) => execFileSync('zipinfo', [...args, path], { env, encoding: 'utf8' })
    .replace(/\n$/, '').split('\n');
const entries = listing('-1');
const attributes = listing('-l', '-h', '-t').slice(2, -1);
if (entries.length !== expected.size || !entries.every(entry => expected.delete(entry)) ||
    attributes.length !== entries.length || !attributes.every(line => /^-rw-r--r--\s+\S+\s+unx\s+/.test(line))) {
    throw new Error('Addon ZIP must contain exactly the TOC files and public documentation as regular files.');
}

execFileSync('unzip', ['-tq', path], { env, stdio: 'inherit' });
const tooltipPrices = 'ForeverAtlas/Generated/TooltipPrices.lua';
const emptyTooltipPrices = 'ForeverAtlasTooltipPrices = { schema = 2 }\n';
const levelSplits = 'ForeverAtlas/Generated/LevelSplits.lua';
const emptyLevelSplits = 'ForeverAtlasLevelSplits = { schema = 1 }\n';
const farmPace = 'ForeverAtlas/Generated/FarmPace.lua';
const emptyFarmPace = 'ForeverAtlasFarmPace = { schema = 1 }\n';
const sessionPlan = 'ForeverAtlas/Generated/SessionPlan.lua';
const emptySessionPlan = 'ForeverAtlasSessionPlan = { schema = 1 }\n';
for (const entry of entries) {
    const archived = execFileSync('unzip', ['-p', path, entry], { env });
    if (entry === tooltipPrices && archived.toString('utf8') !== emptyTooltipPrices) {
        throw new Error('The packaged tooltip cache must be an empty schema-2 fallback.');
    }
    if (entry === levelSplits && archived.toString('utf8') !== emptyLevelSplits) {
        throw new Error('The packaged level splits cache must be an empty schema-1 fallback.');
    }
    if (entry === farmPace && archived.toString('utf8') !== emptyFarmPace) {
        throw new Error('The packaged farm pace cache must be an empty schema-1 fallback.');
    }
    if (entry === sessionPlan && archived.toString('utf8') !== emptySessionPlan) {
        throw new Error('The packaged session plan must be an empty schema-1 fallback.');
    }
    if (!readFileSync(new URL(entry, source)).equals(archived)) {
        throw new Error(`Addon ZIP entry differs from source: ${entry}`);
    }
}
