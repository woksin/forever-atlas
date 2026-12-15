// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { MarkdownExportEntry } from './MarkdownExportEntry';

interface MarkdownExportOptions {
    includedPrivateIds: ReadonlySet<string>;
    dateNotRecorded: string;
    nextSteps: string;
}

export interface MarkdownFile {
    fileName: string;
    content: string;
}

const compare = (left: string, right: string) => left < right ? -1 : left > right ? 1 : 0;
const inline = (text: string) => text.replace(/\s+/g, ' ').trim().replace(/[\\`*_[\]<>#&~]/g, '\\$&');

// Keep notes as literal text, including line breaks and any Markdown/HTML the player typed.
const literalBlock = (text: string) => {
    const longest = (text.match(/`+/g) ?? []).reduce((length, run) => Math.max(length, run.length), 2);
    const fence = '`'.repeat(longest + 1);
    const body = text.replace(/\r\n?/g, '\n');
    return `${fence}\n${body}${body.endsWith('\n') ? '' : '\n'}${fence}`;
};

const fileStem = (title: string) => [...title.normalize('NFC').toLowerCase().replace(/[^\p{L}\p{N}]+/gu, '-').replace(/^-|-$/g, '')]
    .slice(0, 60).join('');

const formatEntry = (entry: MarkdownExportEntry, options: MarkdownExportOptions) => [
    `## ${inline(entry.title)}`,
    [entry.date ?? options.dateNotRecorded, ...(entry.details ?? [])].map(line => `- ${inline(line)}`).join('\n'),
    ...(entry.body ? [literalBlock(entry.body)] : []),
    ...(entry.steps?.length ? [`### ${inline(options.nextSteps)}\n\n${entry.steps.map(step => `- ${inline(step)}`).join('\n')}`] : []),
].join('\n\n');

export const formatMarkdownExport = (entries: readonly MarkdownExportEntry[], options: MarkdownExportOptions): MarkdownFile[] => {
    const groups = new Map<string, MarkdownExportEntry[]>();
    for (const entry of entries) {
        if (entry.isPrivate && !options.includedPrivateIds.has(entry.id)) continue;
        const group = groups.get(entry.group.id);
        if (group) group.push(entry);
        else groups.set(entry.group.id, [entry]);
    }

    const stems = new Map<string, number>();
    return [...groups].sort(([left], [right]) => compare(left, right)).map(([, group]) => {
        group.sort((left, right) => compare(left.id, right.id));
        const { title } = group[0].group;
        const stem = `atlas-${fileStem(title) || 'notes'}`;
        const count = (stems.get(stem) ?? 0) + 1;
        stems.set(stem, count);
        const sections = group.map(entry => formatEntry(entry, options));
        return {
            fileName: `${stem}${count === 1 ? '' : `--${count}`}.md`,
            content: [`# ${inline(title)}`, ...sections].join('\n\n') + '\n',
        };
    });
};
