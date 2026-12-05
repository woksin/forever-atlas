// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fields, field } from '@cratis/fundamentals';
import { ExportedSections } from '../AccountExport';

class ExportedAddonCost {
    @field(Date)
    observedAt!: Date;
    @field(Number)
    memoryKiB?: number;
    @field(Number)
    cpuMilliseconds?: number;
    @field(Number)
    savedVariablesEstimatedBytes?: number;
}

export function registerAddonCostExportField() {
    if (!Fields.getFieldsForType(ExportedSections).some(field => field.name === 'addonCost')) {
        Fields.addFieldToType(ExportedSections, 'addonCost', ExportedAddonCost, false, [], []);
    }
}
