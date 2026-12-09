// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMarketFormat } from '../useMarketFormat';
import { sourcesText } from './sourcesText';

/** Price source catalog with locale-aware instant and number formatting. */
export const useSourcesLabels = () => {
    const text = useTranslation(sourcesText);
    const market = useMarketFormat();
    return { ...market, text };
};
