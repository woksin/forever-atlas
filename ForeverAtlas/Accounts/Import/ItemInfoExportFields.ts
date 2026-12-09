// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fields, field } from '@cratis/fundamentals';
import { AccountExport } from './AccountExport';

class ItemInfoExportFields {
    @field(Number)
    itemId!: number;
    @field(Date)
    observedAt!: Date;
    @field(String)
    name!: string;
    @field(Number)
    quality?: number;
    @field(Number)
    itemLevel?: number;
    @field(Number)
    requiredLevel?: number;
    @field(Number)
    classId?: number;
    @field(Number)
    subclassId?: number;
    @field(String)
    equipSlot?: string;
    @field(Number)
    stackSize?: number;
    @field(Number)
    vendorSellCopper?: number;
    @field(String)
    icon?: string;
}

// Until AccountExport.ts is regenerated, retain item observations when a preview is confirmed.
export function registerItemInfoExportField() {
    if (!Fields.getFieldsForType(AccountExport).some(field => field.name === 'items')) {
        Fields.addFieldToType(AccountExport, 'items', ItemInfoExportFields, true, [], []);
    }
}
