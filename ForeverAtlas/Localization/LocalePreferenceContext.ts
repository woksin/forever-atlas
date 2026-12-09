// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createContext, useContext } from 'react';
import { LocalePreference } from './LocalePreference';

export const LocalePreferenceContext = createContext<{
    preference: LocalePreference;
    select: (preference: LocalePreference) => void;
}>({
    preference: LocalePreference.English,
    select: () => undefined,
});

export const useLocalePreference = () => useContext(LocalePreferenceContext);
