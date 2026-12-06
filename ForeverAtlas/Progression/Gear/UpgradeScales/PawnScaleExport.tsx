// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { formatPawnScaleTag } from './pawnScaleTag';
import { gearText } from '../gearText';

type CopyResult = { tag: string; copied: boolean };

export const PawnScaleExport = ({ name, weights }: { name: string; weights: readonly { token: string; weight: number }[] }) => {
    const { pawn } = useTranslation(gearText);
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
            <ExportNotice audience={ExportAudience.Private} />
            <Button disabled={!tag} onClick={() => void copy()}>{pawn.copy}</Button>
            <Typography variant='body2' color='text.secondary'>
                {tag ? pawn.usesSaved : pawn.needsStat}
            </Typography>
            {tag && result?.tag === tag && (result.copied
                ? <Typography role='status' variant='body2'>{pawn.copied}</Typography>
                : <>
                    <Alert severity='warning'>{pawn.clipboard}</Alert>
                    <TextField label={pawn.tagToCopy} value={tag} fullWidth multiline slotProps={{ input: { readOnly: true } }} />
                </>)}
        </Stack>
    );
};
