// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface NotificationCandidate {
    /** Stable per occurrence within a workspace and category. */
    key: string;
    /** When set, announce only if this subject was not active in the previous snapshot. */
    subjectKey?: string;
    title: string;
    body: string;
    openPath?: string;
    characterId?: string;
    validUntil?: number;
    opportunity?: { marketKey: string; itemId: number };
}
