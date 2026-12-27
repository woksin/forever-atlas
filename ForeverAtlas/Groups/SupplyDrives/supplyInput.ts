// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The limits the commands enforce, repeated here only to disable a button before a certain refusal. */
export const maxAmount = 100_000;
export const maxNameLength = 80;

const isWhole = (value: string, max: number) => /^\d+$/.test(value.trim()) && Number(value) >= 1 && Number(value) <= max;

export const isAmount = (value: string) => isWhole(value, maxAmount);
export const isItemId = (value: string) => isWhole(value, 2147483647);
