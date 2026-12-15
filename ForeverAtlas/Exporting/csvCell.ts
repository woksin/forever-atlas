// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const csvCell = (value: string | number | null | undefined): string => {
    if (value == null) return '';
    if (typeof value === 'number') return String(value);
    // Imported text is untrusted. Quoting alone does not stop spreadsheet formulas.
    const safe = /^\s*[=+\-@＝＋－＠\t\r\n]/.test(value) ? `'${value}` : value;
    return /[",\r\n]/.test(safe) ? `"${safe.replace(/"/g, '""')}"` : safe;
};
