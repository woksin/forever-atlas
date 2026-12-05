// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatInstant } from '../../money';
import type { LootVendorMinimum } from './VendorFloors';

export const LootVendorMinimumNote = ({ minimum }: { minimum: LootVendorMinimum }) => <>
    Not realized. Uses observed item-catalog prices for recorded unsold loot only.
    {minimum.oldestObservationAt && <> Oldest price used: {formatInstant(minimum.oldestObservationAt)}.</>}
    {minimum.unpricedLines > 0 && <> {minimum.unpricedLines} unsold loot {minimum.unpricedLines === 1 ? 'line omitted' : 'lines omitted'} without a usable price.</>}
</>;
