// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { formatPawnScaleTag } from './pawnScaleTag';

type CopyResult = { tag: string; copied: boolean };

export const PawnScaleExport = ({ name, weights }: { name: string; weights: readonly { token: string; weight: number }[] }) => {
    const [result, setResult] = useState<CopyResult>();
    const tag = formatPawnScaleTag(name, weights);
    const copy = async () => {
        if (!tag) return;
        try {
            await navigator.clipboard.writeText(tag);
            setResult({ tag, copied: true });
        } catch {
            setResult({ tag, copied: false });
        }
    };

    return (
        <Stack spacing={1} alignItems='flex-start'>
            <Button disabled={!tag} onClick={() => void copy()}>Copy as Pawn tag</Button>
            <Typography variant='body2' color='text.secondary'>
                {tag ? 'Uses only saved weights with a Pawn mapping.' : 'A Pawn tag needs at least one mapped stat and a scale name without double quotes.'}
            </Typography>
            {tag && result?.tag === tag && (result.copied
                ? <Typography role='status' variant='body2'>Pawn tag copied.</Typography>
                : <>
                    <Alert severity='warning'>Clipboard access is unavailable. Copy the tag below.</Alert>
                    <TextField label='Pawn tag to copy' value={tag} fullWidth multiline slotProps={{ input: { readOnly: true } }} />
                </>)}
        </Stack>
    );
};
