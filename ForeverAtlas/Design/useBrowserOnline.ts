// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSyncExternalStore } from 'react';

const subscribe = (changed: () => void) => {
    window.addEventListener('online', changed);
    window.addEventListener('offline', changed);
    return () => {
        window.removeEventListener('online', changed);
        window.removeEventListener('offline', changed);
    };
};
const browserOnline = () => navigator.onLine;

/** Browser connectivity is a hint, not a probe of the local server or of any provider. */
export const useBrowserOnline = () => useSyncExternalStore(subscribe, browserOnline, () => true);
