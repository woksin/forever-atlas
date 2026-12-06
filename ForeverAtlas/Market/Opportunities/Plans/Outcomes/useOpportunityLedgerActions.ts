// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useState } from 'react';
import { LinkOpportunityLedgerEntry } from '../Linking/Linking';
import { UnlinkOpportunityLedgerEntry } from '../Unlinking/Unlinking';

export const useOpportunityLedgerActions = (workspaceId: Guid, planId: Guid, failure: string) => {
    const [link] = LinkOpportunityLedgerEntry.use({ workspaceId, planId });
    const [unlink] = UnlinkOpportunityLedgerEntry.use({ workspaceId, planId });
    const [error, setError] = useState<string>();
    const [busy, setBusy] = useState(false);

    const submit = async (command: typeof link | typeof unlink, id: string) => {
        setBusy(true);
        setError(undefined);
        try {
            command.ledgerEntryId = id;
            if (!(await command.execute()).isSuccess) setError(failure);
        } catch {
            setError(failure);
        } finally {
            setBusy(false);
        }
    };
    return { error, busy, link: (id: string) => submit(link, id), unlink: (id: string) => submit(unlink, id) };
};
