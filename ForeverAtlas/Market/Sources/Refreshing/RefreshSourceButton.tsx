// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button } from '@mui/material';
import { useBrowserOnline } from '../../../Design/useBrowserOnline';
import { RefreshMarketData } from './Refreshing';
import { useSourcesLabels } from '../useSourcesLabels';

export interface RefreshSourceButtonProps {
    providerId: string;
    label: string;
    busyLabel?: string;
    disabled?: boolean;
    local?: boolean;
    variant?: 'contained' | 'outlined' | 'text';
}

const failureKeys: Record<string, 'disabled' | 'unknownProvider' | 'notSupported' | 'unavailable' | 'rateLimited' | 'cooldown' | 'unauthorized' | 'schemaChanged' | 'noData'> = {
    'disabled': 'disabled',
    'unknown-provider': 'unknownProvider',
    'not-supported': 'notSupported',
    'unavailable': 'unavailable',
    'rate-limited': 'rateLimited',
    'refresh-cooldown': 'cooldown',
    'unauthorized': 'unauthorized',
    'schema-changed': 'schemaChanged',
    'no-data': 'noData',
};

/** Loads or refreshes market data from one registered source and says what was stored. */
export const RefreshSourceButton = ({ providerId, label, busyLabel, disabled = false, local = false, variant = 'outlined' }: RefreshSourceButtonProps) => {
    const { text: sources, format } = useSourcesLabels();
    const text = sources.refresh;
    const online = useBrowserOnline();
    const [command] = RefreshMarketData.use();
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState<{ severity: 'success' | 'warning' | 'error'; text: string }>();

    const refresh = async () => {
        setBusy(true);
        setMessage(undefined);
        try {
            command.providerId = providerId;
            const result = await command.execute();
            const outcome = result.response;
            if (!result.isSuccess || !outcome) {
                setMessage({ severity: 'error', text: text.failed });
            } else if (!outcome.succeeded) {
                const failureKey = failureKeys[outcome.failureClass ?? ''];
                const reason = failureKey ? text.failure[failureKey] : text.failure.other;
                setMessage({ severity: outcome.markets > 0 ? 'warning' : 'error', text: outcome.markets > 0 ? format.fill(text.stillStored, { reason, markets: outcome.markets }) : reason });
            } else {
                const rejected = outcome.rejectedRows > 0 ? format.fill(text.rejected, { count: outcome.rejectedRows }) : '';
                setMessage({ severity: 'success', text: format.fill(text.stored, { snapshots: outcome.snapshots.toLocaleString(format.locale ?? 'en-US'), items: outcome.items, markets: outcome.markets }) + rejected });
            }
        } catch {
            setMessage({ severity: 'error', text: text.failed });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1, alignItems: 'flex-start' }}>
            <Button variant={variant} onClick={refresh} disabled={disabled || busy || (!online && !local)}>{busy ? (busyLabel ?? text.loading) : label}</Button>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
        </Box>
    );
};
