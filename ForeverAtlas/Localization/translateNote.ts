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

/** The page's wording of one raw value, or nothing when the value cannot be shown. */
export type ValueFormats = Readonly<Record<string, (value: string) => string | undefined>>;

const isNumber = (value: string) => value.trim() !== '' && Number.isFinite(Number(value));

/** Tells apart raw values a formatter would throw on or show as invalid. */
const readable: Readonly<Record<string, (value: string) => boolean>> = {
    copper: value => /^-?\d+$/.test(value),
    time: value => !Number.isNaN(Date.parse(value)),
    number: isNumber,
    score: isNumber,
    points: isNumber,
};

/**
 * The note with its raw values (times, copper) worded by the page's formatters, to be translated next.
 * A value that cannot be shown drops the key, so the server's English text is shown instead of a broken sentence.
 */
export const formatNoteValues = (note: ServerNote, kinds: ValueKinds, formats: ValueFormats): ServerNote => {
    const values = note.values.map((value, position) => {
        const kind = kinds[note.key]?.[position];
        if (!kind || !formats[kind]) return value;
        return readable[kind]?.(value) === false ? undefined : formats[kind](value);
    });
    return values.every(value => value !== undefined) ? { ...note, values } : { ...note, key: '' };
};
