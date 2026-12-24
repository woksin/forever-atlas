// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';
import { followAnchor } from './followAnchor';

/** Goes to the section the address points at. Pass an id to follow links to that section only. */
export const useScrollToAnchor = (id?: string) => {
    const { hash, key } = useLocation();
    useEffect(() => {
        const target = hash.slice(1);
        if (target && (!id || id === target)) return followAnchor(target);
    }, [hash, key, id]);
};
