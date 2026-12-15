// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CoverageProfession } from './CoverageProfession.ts';

export interface CoverageCharacter {
    id: string;
    name: string;
    isAlt: boolean;
    lastPlayedAt?: Date;
    professions: readonly CoverageProfession[];
}
