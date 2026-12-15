// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useState } from 'react';
import { ArcContext } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { ItemEvidence } from './ItemEvidence';
import { readHoldingEvidence } from './readHoldingEvidence';

type HoldingResult = { status: 'success'; rows: ItemEvidence[] } | { status: 'unauthorized' } | { status: 'failed' };

export const useHoldingEvidence = (workspaceId: Guid, revision: string) => {
    const { clientFactory } = useContext(ArcContext);
    const [result, setResult] = useState<{ revision: string; value: HoldingResult }>();
    useEffect(() => {
        const request = new AbortController();
        const complete = (value: HoldingResult) => {
            if (!request.signal.aborted) setResult({ revision, value });
        };
        if (!clientFactory) return;
        void readHoldingEvidence(clientFactory, workspaceId, request.signal).then(
            rows => complete(rows ? { status: 'success', rows } : { status: 'unauthorized' }),
            () => complete({ status: 'failed' }),
        );
        return () => request.abort();
    }, [clientFactory, workspaceId, revision]);
    return result?.revision === revision ? result.value : undefined;
};
