// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatRange } from '../Design/evidence';
import { fillTemplate } from '../Localization/fillTemplate';
import { RecapBlock } from './recapBlocks';
import { RecapPeriod } from './recapPeriod';
import { RecapText } from './recapText';

const guid = /\b(?:[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}|[0-9a-f]{32})\b/gi;

// Export only presentation text, never model IDs. Also guard against a GUID pasted into a free-text field.
const escape = (value: string): string => value.replace(guid, '[redacted]').replace(/\s+/g, ' ').trim()
    .replace(/[\\`*_{}[\]()#+!<>|]/g, '\\$&');

export const recapMarkdown = (text: RecapText, period: RecapPeriod, isDemo: boolean, blocks: RecapBlock[], locale = 'en'): string => [
    `# ${text.markdown.heading}`,
    fillTemplate(text.page.range, { label: escape(period.label), range: formatRange(period.start, period.end, locale), timeZone: escape(period.timeZone) }),
    ...(isDemo ? [text.page.demo] : []),
    ...blocks.map(block => [
        `## ${escape(block.title)}`,
        fillTemplate(text.section.source, { source: escape(block.source) }),
        ...(block.status === 'unavailable' ? [text.section.unavailable] : [
            ...(block.empty ? [text.section.noData] : []),
            ...(block.summary ? [escape(block.summary)] : []),
            ...(block.rows?.length ? [block.rows.map(row => `- ${escape(row)}`).join('\n')] : []),
        ]),
        ...(block.note ? [escape(block.note)] : []),
    ].join('\n\n')),
].join('\n\n') + '\n';
