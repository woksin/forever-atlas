// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button } from '@mui/material';
import { RefreshMarketData } from './Refreshing';

export interface RefreshSourceButtonProps {
    providerId: string;
    label: string;
    busyLabel?: string;
    variant?: 'contained' | 'outlined' | 'text';
}

const failureText: Record<string, string> = {
    'disabled': 'This source is disabled. Its terms must be reviewed before it can be used.',
    'unknown-provider': 'This source is not registered.',
    'not-supported': 'This source cannot deliver market snapshots.',
    'unavailable': 'The source could not be reached.',
    'rate-limited': 'The source asked us to slow down. Try again later.',
    'unauthorized': 'The source refused the request.',
    'schema-changed': 'The source answered in a shape this version does not understand. Nothing was stored.',
    'no-data': 'The source returned no market data.',
};

/** Loads or refreshes market data from one registered source and says what was stored. */
export const RefreshSourceButton = ({ providerId, label, busyLabel, variant = 'outlined' }: RefreshSourceButtonProps) => {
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
                setMessage({ severity: 'error', text: 'The market data could not be loaded.' });
            } else if (!outcome.succeeded) {
                const reason = failureText[outcome.failureClass ?? ''] ?? 'The source did not deliver usable data.';
                setMessage({ severity: outcome.markets > 0 ? 'warning' : 'error', text: outcome.markets > 0 ? `${reason} ${outcome.markets} market(s) were still stored.` : reason });
            } else {
                const rejected = outcome.rejectedRows > 0 ? ` ${outcome.rejectedRows} implausible row(s) were rejected.` : '';
                setMessage({ severity: 'success', text: `Stored ${outcome.snapshots.toLocaleString('en-US')} snapshots for ${outcome.items} item listings in ${outcome.markets} market(s).${rejected}` });
            }
        } catch {
            setMessage({ severity: 'error', text: 'The market data could not be loaded.' });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1, alignItems: 'flex-start' }}>
            <Button variant={variant} onClick={refresh} disabled={busy}>{busy ? (busyLabel ?? 'Loading…') : label}</Button>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
        </Box>
    );
};
