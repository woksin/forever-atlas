// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fields, field } from '@cratis/fundamentals';
import { ExportedSections } from './AccountExport';
import type { SectionCompleteness } from './SectionCompleteness';

class ObservedItemSetPiece {
    @field(Number) itemId!: number;
    @field(String) name!: string;
    @field(Number) equippedSlot?: number;
    @field(String) equipType?: string;
}

class ObservedItemSet {
    @field(String) name!: string;
    @field(Number) equipped!: number;
    @field(Number) total!: number;
    @field(Date) observedAt!: Date;
    @field(String, true) members!: string[];
    @field(String, true) bonuses!: string[];
    @field(ObservedItemSetPiece, true) pieces!: ObservedItemSetPiece[];
}

class ExportedItemSetProgress {
    @field(Number) version!: number;
    @field(Number) completeness!: SectionCompleteness;
    @field(Date) observedAt!: Date;
    @field(ObservedItemSet, true) sets!: ObservedItemSet[];
}

// Preserve evidence through preview and confirmation until the AccountExport proxy is regenerated.
export function registerItemSetProgressExportField() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'itemSetProgress')) {
        Fields.addFieldToType(ExportedSections, 'itemSetProgress', ExportedItemSetProgress, false, [], []);
    }
}
