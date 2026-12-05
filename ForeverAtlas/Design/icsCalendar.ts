// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const encoder = new TextEncoder();

/** An iCalendar UTC date-time such as 20260101T080000Z. */
export const utcDateTime = (value: Date | string): string =>
    new Date(value).toISOString().slice(0, 19).replace(/[-:]/g, '') + 'Z';

/** Escapes a TEXT value and drops control characters. */
export const escapeText = (value: string): string => {
    const escaped = value.replace(/\\/g, '\\\\').replace(/\r\n?|[\n\u0085\u2028\u2029]/g, '\\n').replace(/[;,]/g, '\\$&');
    return Array.from(escaped).filter(character => {
        const code = character.charCodeAt(0);
        return code === 9 || (code >= 32 && (code < 127 || code >= 160));
    }).join('');
};

/** Folds a content line at 75 octets without splitting a UTF-8 character. */
export const foldContentLine = (line: string): string => {
    let folded = '';
    let bytes = 0;
    // Count the continuation space and keep each UTF-8 character intact.
    for (const character of line) {
        const length = encoder.encode(character).length;
        if (bytes + length > 75) {
            folded += '\r\n ';
            bytes = 1;
        }
        folded += character;
        bytes += length;
    }
    return folded;
};

/** Folds the lines into a calendar file and downloads it as a local snapshot. */
export const downloadCalendarLines = (lines: readonly string[], fileName: string): void => {
    const calendar = lines.map(foldContentLine).join('\r\n') + '\r\n';
    const file = new Blob([calendar], { type: 'text/calendar;charset=utf-8' });
    const link = document.createElement('a');
    const url = URL.createObjectURL(file);
    link.href = url;
    link.download = fileName;
    try {
        document.body.append(link);
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
