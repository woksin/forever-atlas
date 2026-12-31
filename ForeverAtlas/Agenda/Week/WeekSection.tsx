// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';

/**
 * A tool below the days of the week page. It starts closed, but its content stays mounted, so a draft survives
 * closing it. followAnchor opens it for a link to its id.
 */
export const WeekSection = ({ title, id, children }: { title: string; id?: string; children: ReactNode }) => (
    <details id={id} tabIndex={id ? -1 : undefined} className='agenda-section'>
        <summary className='agenda-section__summary'><h2 className='agenda-heading agenda-heading--sub agenda-section__title'>{title}</h2></summary>
        <div className='agenda-section__body'>{children}</div>
    </details>
);
