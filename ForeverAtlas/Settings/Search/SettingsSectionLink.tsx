// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { Link } from '@mui/material';
import { Link as RouterLink, useLocation } from 'react-router-dom';

/** Preserve an explicitly selected workspace when opening a section on the same or another Settings page. */
export const SettingsSectionLink = ({ path, children }: { path: string; children: ReactNode }) => {
    const { search } = useLocation();
    const workspace = new URLSearchParams(search).get('workspace');
    const [pathname, fragment] = path.split('#');
    const target = {
        pathname,
        search: workspace ? `?${new URLSearchParams({ workspace })}` : '',
        hash: fragment ? `#${fragment}` : '',
    };
    return <Link component={RouterLink} to={target}>{children}</Link>;
};
