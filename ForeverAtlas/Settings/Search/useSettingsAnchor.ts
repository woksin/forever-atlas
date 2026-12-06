// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { useLocation } from 'react-router-dom';

export const settingsAnchorSx = { scrollMarginTop: { xs: '72px', md: '80px' } };

/** Move keyboard focus as well as the viewport when following a Settings section link. */
export const useSettingsAnchor = (workspaceId?: string) => {
    const { hash, key } = useLocation();
    useEffect(() => {
        if (!hash) return;
        const section = document.getElementById(hash.slice(1));
        section?.scrollIntoView();
        if (section?.tabIndex === -1) section.focus({ preventScroll: true });
    }, [hash, key, workspaceId]);
};
