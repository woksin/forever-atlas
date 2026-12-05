// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Evidence labels explained by the glossary, in display order. */
export const glossaryTermKeys = [
    'observed', 'inferred', 'range', 'estimate', 'unknown', 'fresh', 'stale',
    'complete', 'partial', 'confidence', 'fixture', 'demo',
] as const;

export type GlossaryTermKey = typeof glossaryTermKeys[number];
