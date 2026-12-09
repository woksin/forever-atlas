// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Parses a coordinate typed by the player: `undefined` when empty, `NaN` when not a number from 0 to 100. */
export const parseCoordinate = (text: string) => {
    const trimmed = text.trim();
    if (!trimmed) return undefined;
    if (!/^(?:\d+(?:[.,]\d+)?|[.,]\d+)(?:e[+-]?\d+)?$/i.test(trimmed)) return NaN;
    const value = Number(trimmed.replace(',', '.'));
    return value <= 100 ? value : NaN;
};

/** Whether a zone name is safe to carry into a waypoint command: bounded, no control or separator characters, no command words. */
export const isValidZone = (zone: string) => {
    const trimmed = zone.trim();
    return !!trimmed && new TextEncoder().encode(trimmed).length <= 160 && !/[\p{Cc}\p{Cf}\p{Zl}\p{Zp}|;/]/u.test(zone)
        && !/^(#|(reset|list|arrow|local)(\s|$))/i.test(trimmed);
};
