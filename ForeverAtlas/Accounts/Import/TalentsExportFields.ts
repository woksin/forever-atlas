// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fields, field } from '@cratis/fundamentals';
import { ExportedSections } from './AccountExport';
import type { SectionCompleteness } from './SectionCompleteness';

export class TalentRankObservation {
    @field(Number)
    index!: number;
    @field(String)
    name!: string;
    @field(Number)
    tier!: number;
    @field(Number)
    column!: number;
    @field(Number)
    rank!: number;
    @field(Number)
    maxRank!: number;
}

export class TalentTabObservation {
    @field(Number)
    index!: number;
    @field(String)
    name?: string;
    @field(Number)
    pointsSpent?: number;
    @field(String)
    icon?: string;
    @field(String)
    background?: string;
    @field(TalentRankObservation, true)
    talents!: TalentRankObservation[];
}

class TalentsExportFields {
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt?: Date;
    @field(TalentTabObservation, true)
    tabs!: TalentTabObservation[];
    @field(Number)
    unspentPoints?: number;
}

// Until AccountExport.ts is regenerated, preserve talents through preview deserialization and confirmation.
export function registerTalentsExportField() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'talents')) {
        Fields.addFieldToType(ExportedSections, 'talents', TalentsExportFields, false, [], []);
    }
}
