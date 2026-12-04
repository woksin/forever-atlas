// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Original geometric compass mark (no third-party artwork). Decorative: the brand text names it. */
export const AtlasMark = ({ size = 36 }: { size?: number }) => (
    <svg width={size} height={size} viewBox='0 0 36 36' fill='none' stroke='currentColor' strokeWidth='1.6' strokeLinejoin='round' aria-hidden='true' focusable='false'>
        <path d='M18 2.5 31 10v16L18 33.5 5 26V10z' />
        <circle cx='18' cy='18' r='7.5' />
        <path d='M18 6.5 21 15l8.5 3-8.5 3-3 8.5-3-8.5-8.5-3 8.5-3z' fill='currentColor' fillOpacity='0.22' />
    </svg>
);
