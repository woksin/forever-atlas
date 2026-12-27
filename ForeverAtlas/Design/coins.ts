// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/**
 * Whole copper as the game writes money: `12g 34s 56c`, without the units that are zero, so 500 copper is `5s`.
 * Nothing at all is `0c`. Exact for any size when given a bigint.
 */
export const coins = (copper: number | bigint, locale: string | undefined): string => {
    const value = BigInt(copper);
    const magnitude = value < 0n ? -value : value;
    const parts = [[magnitude / 10000n, 'g'], [magnitude / 100n % 100n, 's'], [magnitude % 100n, 'c']] as const;
    const shown = parts.filter(([amount]) => amount > 0n).map(([amount, unit]) => `${amount.toLocaleString(locale ?? 'en-US')}${unit}`);
    return `${value < 0n ? '−' : ''}${shown.join(' ') || '0c'}`;
};
