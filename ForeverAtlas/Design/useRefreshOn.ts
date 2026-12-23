// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';

/**
 * Reruns a computed query when a live observation changes. Missing signatures are ignored.
 * Opt in to refreshing on the first signature, including one already cached on mount.
 */
export const useRefreshOn = (signature: string | undefined, refresh: () => void, refreshOnFirst = false) => {
    const latest = useRef(refresh);
    const previous = useRef(refreshOnFirst ? undefined : signature);

    useEffect(() => { latest.current = refresh; });

    useEffect(() => {
        if (signature === undefined || previous.current === signature) return;
        previous.current = signature;
        latest.current();
    }, [signature]);
};
