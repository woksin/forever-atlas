import { mkdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';

const output = process.argv[2];
const seed = Number(process.argv[3] ?? '390404');
if (!output || !Number.isInteger(seed) || seed < 0 || seed > 0xffffffff) {
  throw new Error('Usage: node scripts/generate-perf-fixture.mjs <output-directory> [uint32-seed]');
}

const characterCount = 60;
// Each Lua row costs four parser entries (table element and three fields). Leave room under the 500,000-entry cap.
const stacksPerSection = 1000;
const observedAt = '2025-12-04T12:05:00Z';
const unixTime = Date.parse(observedAt) / 1000;
const deviceId = `synthetic-perf-device-${seed}`;
const accountAlias = 'synthetic-perf-account';
let state = seed;

function quantity() {
  state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
  return 1 + (state >>> 16) % 20;
}

function character(index) {
  const number = String(index + 1).padStart(3, '0');
  const section = (kind, offset) => ({
    completeness: 'complete',
    observedAt,
    items: Array.from({ length: stacksPerSection }, (_, slot) => ({
      itemId: 9700001 + (index * 31 + offset + slot) % 2000,
      location: `${kind}:${slot + 1}`,
      quantity: quantity(),
    })),
  });
  return {
    sourceCharacterKey: `synthetic-perf-${number}`,
    name: `Synthetic Perf ${number}`,
    observedAt,
    sections: { bags: section('bag', 0), bank: section('bank', 1000) },
  };
}

function luaCharacter({ sourceCharacterKey, name, sections }) {
  const luaSections = Object.entries(sections).map(([kind, { items }]) => {
    const rows = items.map(({ itemId, location, quantity }) =>
      `{itemId=${itemId},location="${location}",quantity=${quantity}}`).join(',\n');
    return `${kind}={completeness="complete",observedAt=${unixTime},items={\n${rows}\n}}`;
  });
  return `["${sourceCharacterKey}"]={name="${name}",observedAt=${unixTime},sections={\n${luaSections.join(',\n')}\n}}`;
}

const characters = Array.from({ length: characterCount }, (_, index) => character(index));
const lua = `-- Synthetic performance fixture; not real data. Seed: ${seed}.
ForeverAtlasDB={schema=1,addonVersion="0.1.0",accountToken="${accountAlias}",deviceId="${deviceId}",
exportGeneration=1,gameBuild="Synthetic fixture",exportedAt=${unixTime},characters={
${characters.map(luaCharacter).join(',\n')}
}}
`;

// The backup importer refuses demo workspaces. The identifiers and destination name still label this as synthetic.
const workspace = {
  schemaVersion: 2,
  isDemo: false,
  accountExports: [{
    schemaVersion: 1,
    batchId: `synthetic-perf:${seed}`,
    deviceId,
    accountAlias,
    source: { id: 'workspace-export', version: '1', exportGeneration: 1 },
    game: { flavor: 'Forever', region: 'Unknown', ruleset: 'Unknown', build: 'Synthetic fixture' },
    exportedAt: observedAt,
    characters,
  }],
};
const manifest = { synthetic: true, seed, characterCount, stacksPerSection, stacks: characterCount * 2 * stacksPerSection, observedAt };
await mkdir(output, { recursive: true });
await Promise.all([
  writeFile(join(output, 'synthetic-perf.lua'), lua),
  writeFile(join(output, 'synthetic-perf.workspace.json'), JSON.stringify(workspace) + '\n'),
  writeFile(join(output, 'manifest.json'), JSON.stringify(manifest, null, 2) + '\n'),
]);
