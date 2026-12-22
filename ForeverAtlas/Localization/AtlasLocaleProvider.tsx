// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { createLocale } from '@cratis/arc/localization';
import { Arc } from '@cratis/arc.react';
import { ReactNode, useCallback, useEffect, useMemo, useState } from 'react';
import { closeLiveConnectionsOnLeave } from '../LiveConnections/liveConnections';
import { defaultLocalePreference, LocalePreference } from './LocalePreference';
import { LocalePreferenceContext } from './LocalePreferenceContext';

const storageKey = 'forever-atlas.locale';
const localeOptions = {
    defaultLocale: defaultLocalePreference,
    supported: [LocalePreference.English, LocalePreference.NorwegianBokmal],
};

// Arc replaces Globals.eventSourceFactory with this property, so setting the global alone has no effect.
const eventSourceFactory = closeLiveConnectionsOnLeave(window);

const readPreference = (): LocalePreference => {
    try {
        const stored = window.localStorage.getItem(storageKey);
        if (stored === LocalePreference.System || stored === LocalePreference.NorwegianBokmal) return stored;
    } catch {
        // Storage can be unavailable; English is the default.
    }
    return defaultLocalePreference;
};

const resolveLocale = (preference: LocalePreference): string => preference === LocalePreference.System
    ? createLocale({ ...localeOptions, detectBrowserLanguage: true }).getSnapshot().locale
    : preference;

/** Keeps the persisted System choice separate from the language Arc resolves for this browser. */
export const AtlasLocaleProvider = ({ children }: { children: ReactNode }) => {
    const [preference, setPreference] = useState(readPreference);
    const [locale] = useState(() => createLocale({ ...localeOptions, initialLocale: resolveLocale(preference) }));

    useEffect(() => {
        if (preference !== LocalePreference.System) return;
        const followSystem = () => locale.setLocale(resolveLocale(LocalePreference.System));
        window.addEventListener('languagechange', followSystem);
        return () => window.removeEventListener('languagechange', followSystem);
    }, [locale, preference]);

    const select = useCallback((next: LocalePreference) => {
        setPreference(next);
        locale.setLocale(resolveLocale(next));
        try {
            window.localStorage.setItem(storageKey, next);
        } catch {
            // As with theme mode, the choice still applies for this session.
        }
    }, [locale]);

    const value = useMemo(() => ({ preference, select }), [preference, select]);
    return (
        <LocalePreferenceContext.Provider value={value}>
            <Arc locale={locale} eventSourceFactory={eventSourceFactory}>{children}</Arc>
        </LocalePreferenceContext.Provider>
    );
};
