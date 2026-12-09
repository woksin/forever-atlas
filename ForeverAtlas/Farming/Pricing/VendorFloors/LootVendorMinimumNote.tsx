// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { formatInstant } from '../../money';
import type { LootVendorMinimum } from './VendorFloors';

export const LootVendorMinimumNote = ({ minimum }: { minimum: LootVendorMinimum }) => {
    const { vendorNote } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    return <>
        {vendorNote.base}
        {minimum.oldestObservationAt && fillTemplate(vendorNote.oldest, { when: formatInstant(minimum.oldestObservationAt, undefined, locale) })}
        {minimum.unpricedLines > 0 && fillTemplate(minimum.unpricedLines === 1 ? vendorNote.omittedOne : vendorNote.omittedMany, { count: minimum.unpricedLines })}
    </>;
};
