// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Fills named `{placeholder}` slots of a catalog message. Values are inserted as plain text; unknown names stay untouched. */
export const fillTemplate = (template: string, values: Record<string, string | number>): string =>
    template.replace(/\{(\w+)\}/g, (whole, name: string) => name in values ? String(values[name]) : whole);
