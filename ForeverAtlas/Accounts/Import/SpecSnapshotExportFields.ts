// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fields, field } from '@cratis/fundamentals';
import { ExportedSections } from './AccountExport';
import type { SectionCompleteness } from './SectionCompleteness';

class SpecTreePoints {
    @field(Number)
    index!: number;
    @field(Number)
    points?: number;
}

export class ExportedSpecSnapshot {
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt!: Date;
    @field(String)
    name?: string;
    @field(SpecTreePoints, true)
    pointsByTree!: SpecTreePoints[];
    @field(Boolean)
    unverified!: boolean;
}

// Until AccountExport.ts is generated, preserve the section through preview and confirmation.
export function registerSpecSnapshotExportField() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'specSnapshot')) {
        Fields.addFieldToType(ExportedSections, 'specSnapshot', ExportedSpecSnapshot, false, [], []);
    }
}
