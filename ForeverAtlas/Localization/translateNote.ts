// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from './fillTemplate.ts';

/** The shape of a server `EvidenceNote`: a stable key, the English sentence and the values inserted in it. */
export type ServerNote = { key: string; text: string; values: string[] };

/** The catalog sentence for a note, or the server's English text when the key or a value it needs is missing. */
export const translateNote = (note: ServerNote, catalog: Readonly<Record<string, string>>): string => {
    if (!Object.prototype.hasOwnProperty.call(catalog, note.key)) return note.text;
    const template = catalog[note.key];
    const values = Object.fromEntries(note.values.map((value, position) => [String(position), value]));
    const complete = [...template.matchAll(/\{(\w+)\}/g)].every(([, position]) => position in values);
    return complete ? fillTemplate(template, values) : note.text;
};

/** Per note key, what each value position holds. Positions not listed are inserted as sent. */
export type ValueKinds = Readonly<Record<string, readonly (string | undefined)[]>>;

/** The note with its raw values (times, copper) worded by the page's formatters, to be translated next. */
export const formatNoteValues = (note: ServerNote, kinds: ValueKinds, formats: Readonly<Record<string, (value: string) => string>>): ServerNote => ({
    ...note,
    values: note.values.map((value, position) => {
        const kind = kinds[note.key]?.[position];
        return kind && formats[kind] ? formats[kind](value) : value;
    }),
});
