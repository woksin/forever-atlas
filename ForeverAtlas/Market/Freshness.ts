// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** How old a market observation is, judged when it is shown. */
export enum Freshness {
    Fresh = 'fresh',
    Aging = 'aging',
    Stale = 'stale',
    Unknown = 'unknown',
}
