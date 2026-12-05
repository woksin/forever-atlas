// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Indexed by the GearSetAddon enum. */
export const gearSetAddons = ['ItemRack', 'Outfitter'];

/** Indexed by the GearSetItemPlace enum: the localized labels in wire order. */
export const placeLabels = (places: Record<string, string>): string[] => Object.values(places);

export const notFoundPlace = 5;

export const placeLabel = (places: Record<string, string>, place: unknown, unknown: string): string => placeLabels(places)[Number(place)] ?? unknown;
