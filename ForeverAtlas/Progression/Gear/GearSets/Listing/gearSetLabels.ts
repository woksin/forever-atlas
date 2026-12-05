// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Indexed by the GearSetAddon enum. */
export const gearSetAddons = ['ItemRack', 'Outfitter'];

/** Indexed by the GearSetItemPlace enum. */
const places = ['Set leaves this slot empty', 'Equipped', 'In bags', 'In bank', 'In mail', 'Not found in observed bags/bank'];

export const notFoundPlace = 5;

export const placeLabel = (place: unknown): string => places[Number(place)] ?? 'Unknown';
