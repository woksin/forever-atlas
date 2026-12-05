// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Fields, field } from '@cratis/fundamentals';
import { ExportedSections } from './AccountExport';
import type { SectionCompleteness } from './SectionCompleteness';

export class ExportedCollectionIds {
    @field(Number)
    completeness!: SectionCompleteness;
    @field(Date)
    observedAt!: Date;
    @field(Number, true)
    ids!: number[];
}

// Until AccountExport.ts is regenerated, retain the collection fields through preview and confirmation.
export const registerCollectionExportFields = () => {
    const fields = Fields.getFieldsForType(ExportedSections);
    for (const name of ['companions', 'titles', 'toys']) {
        if (!fields.some(field => field.name === name)) {
            Fields.addFieldToType(ExportedSections, name, ExportedCollectionIds, false, [], []);
        }
    }
};
