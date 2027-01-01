// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const activeSellFilters = (character: string, decision: string, location: string, item: string) =>
    [character, decision, location, item.trim()].filter(Boolean).length;
