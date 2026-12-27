// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface RoleNeed {
    label: string;
    confirmed: number;
    wanted: number | null;
}

/** What is missing per role, such as "1 × healer, 4 × damage". Somebody who is only asked is still missing. */
export const missingRoles = (needs: readonly RoleNeed[]): string => needs
    .map(({ label, confirmed, wanted }) => ({ label, missing: Math.max(0, (wanted ?? 0) - confirmed) }))
    .filter(({ missing }) => missing > 0)
    .map(({ label, missing }) => `${missing} × ${label.toLowerCase()}`)
    .join(', ');
