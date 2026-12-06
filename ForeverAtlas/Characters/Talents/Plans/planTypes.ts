// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { TalentPlansForCharacter } from './Plans';

export type TalentBuild = ReturnType<typeof TalentPlansForCharacter.use>[0]['data'][number]['builds'][number];
export type PlannedTalent = TalentBuild['talents'][number];
