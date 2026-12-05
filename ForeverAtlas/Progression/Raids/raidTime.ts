// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Display the same instant in the planning zone, or in the browser zone when none was saved. */
export const formatRaidTime = (value: Date | string, timeZone?: string | null, locale?: string, showSeconds = false): string => {
    const date = new Date(value);
    try {
        return new Intl.DateTimeFormat(locale, {
            year: 'numeric', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit',
            ...(showSeconds ? { second: '2-digit' } : {}), timeZone: timeZone ?? undefined, timeZoneName: 'short',
        }).format(date);
    } catch {
        return date.toISOString();
    }
};
