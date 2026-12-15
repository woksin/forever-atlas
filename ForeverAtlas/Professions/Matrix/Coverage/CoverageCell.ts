// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CoverageProfession } from './CoverageProfession';

export type CoverageCell = Omit<CoverageProfession, 'isSkillKnown' | 'skill'> & { skill?: number };
