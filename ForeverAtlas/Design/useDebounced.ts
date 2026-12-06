// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';

export const useDebounced = (value: string, milliseconds: number) => {
    const [debounced, setDebounced] = useState(value);
    useEffect(() => {
        const timer = window.setTimeout(() => setDebounced(value), milliseconds);
        return () => window.clearTimeout(timer);
    }, [value, milliseconds]);
    return debounced;
};
