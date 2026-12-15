// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface CoverageProfession {
    key: string;
    reportedKey: string;
    skill: number;
    isSkillKnown: boolean;
    recordedAt?: Date;
    source: string;
    listedRecipes: number;
}
