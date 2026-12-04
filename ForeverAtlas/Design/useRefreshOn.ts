// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';

/**
 * Reruns a computed query when a live observation changes. The signature is a string built from the observed
 * data; the refresh runs only when it differs from the previous one, never on mount.
 */
export const useRefreshOn = (signature: string, refresh: () => void) => {
    const latest = useRef(refresh);
    const previous = useRef(signature);

    useEffect(() => { latest.current = refresh; });

    useEffect(() => {
        if (previous.current === signature) return;
        previous.current = signature;
        latest.current();
    }, [signature]);
};
