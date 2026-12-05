// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { DataQualityContext } from './DataQualityContext';
import { useDataQualityInbox } from './useDataQualityInbox';

/** Mount one set of live subscriptions for the selected, non-demo workspace without remounting routed pages. */
export const DataQualityProvider = ({ children }: { children: ReactNode }) => {
    const inbox = useDataQualityInbox();
    return (
        <DataQualityContext.Provider value={inbox}>
            {children}
        </DataQualityContext.Provider>
    );
};
