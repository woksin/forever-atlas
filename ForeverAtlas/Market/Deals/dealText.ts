// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The deal kinds as the server names them. Flip candidates are reported as not computed. */
export const computedKinds = ['below-vendor', 'below-typical', 'craft-spread'];

export const kindLabels: Record<string, string> = {
    'below-vendor': 'Below vendor',
    'below-typical': 'Below typical',
    'craft-spread': 'Craft spread',
    'flip-candidate': 'Flip candidates',
};

export const kindLabel = (kind: string): string => kindLabels[kind] ?? kind;

/** What the cost of a deal is compared with, per kind. */
export const compareLabels: Record<string, string> = {
    'below-vendor': 'Observed vendor sell price',
    'below-typical': 'Typical ask in your scans',
    'craft-spread': 'Typical output value after the cut',
};
