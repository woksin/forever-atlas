// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';

/** The current time, refreshed on an interval so due and ready labels move without a reload. */
export const useNow = (intervalMs = 30000): Date => {
    const [now, setNow] = useState(() => new Date());
    useEffect(() => {
        const handle = window.setInterval(() => setNow(new Date()), intervalMs);
        return () => window.clearInterval(handle);
    }, [intervalMs]);
    return now;
};
