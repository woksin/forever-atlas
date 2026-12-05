// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { noData, RecapBlock, unavailable } from './recapBlocks';
import { RecapPeriod } from './recapPeriod';

const guid = /\b(?:[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}|[0-9a-f]{32})\b/gi;

// Export only presentation text, never model IDs. Also guard against a GUID pasted into a free-text field.
const text = (value: string): string => value.replace(guid, '[redacted]').replace(/\s+/g, ' ').trim()
    .replace(/[\\`*_{}[\]()#+!<>|]/g, '\\$&');

export const recapMarkdown = (period: RecapPeriod, isDemo: boolean, blocks: RecapBlock[]): string => [
    '# Forever Atlas Recap',
    `${text(period.label)} · ${period.start} through ${period.end} · ${text(period.timeZone)}`,
    ...(isDemo ? ['Demo workspace — not live game data.'] : []),
    ...blocks.map(block => [
        `## ${text(block.title)}`,
        `Source: ${text(block.source)}`,
        ...(block.status === 'unavailable' ? [unavailable] : [
            ...(block.empty ? [noData] : []),
            ...(block.summary ? [text(block.summary)] : []),
            ...(block.rows?.length ? [block.rows.map(row => `- ${text(row)}`).join('\n')] : []),
        ]),
        ...(block.note ? [text(block.note)] : []),
    ].join('\n\n')),
].join('\n\n') + '\n';
