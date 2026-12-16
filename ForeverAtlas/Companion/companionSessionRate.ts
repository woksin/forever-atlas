// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const activeSessionSeconds = (startedAt: Date, pausedAt: Date | undefined, inactiveSeconds: number, now: Date): number =>
    Math.max(0, Math.floor((new Date(pausedAt ?? now).getTime() - new Date(startedAt).getTime()) / 1000) - inactiveSeconds);

export const sessionCopperPerHour = (gainedCopper: number | null | undefined, seconds: number, minimumSeconds: number): number | undefined => {
    if (gainedCopper == null || seconds < minimumSeconds) return undefined;
    const rate = gainedCopper * 3600 / seconds;
    const lower = Math.floor(rate);
    // Match the journal's rounding to nearest copper, with ties to even.
    return rate - lower === 0.5 && lower % 2 === 0 ? lower : Math.round(rate);
};
