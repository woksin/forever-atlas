// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Chip, Paper, Stack, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Answer, Evidence } from '../../advisorApi';
import { advisorText } from '../../advisorText';

export const AnswerCard = ({ question, result, onEvidence }: { question: string; result: Answer; onEvidence: (item: Evidence) => void }) => {
    const { chat: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    return <Paper variant='outlined' sx={{ p: 2 }}>
    <Stack spacing={1}>
        <Typography sx={{ overflowWrap: 'anywhere' }} fontWeight='bold'>{question}</Typography>
        <Typography variant='caption' color='text.secondary'>{text.interpretation}</Typography>
        <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{result.answer}</Typography>
        {result.inputTokens != null && result.outputTokens != null && <Typography variant='caption' color='text.secondary'>
            {format.fill(text.usage, { input: result.inputTokens, output: result.outputTokens })}
        </Typography>}
        {result.unsupported && <Alert severity='warning'>{text.unsupported}
            {result.discardedCitations > 0 && format.fill(text.discarded, { count: result.discardedCitations })}</Alert>}
        {result.assumptions.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>{format.fill(text.assumptions, { items: result.assumptions.join(' · ') })}</Typography>}
        {result.uncertainties.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>{format.fill(text.uncertainties, { items: result.uncertainties.join(' · ') })}</Typography>}
        <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap'>
            {result.evidence.map(item => <Chip key={item.id} label={format.fill(text.evidenceChip, { id: item.id })} onClick={() => onEvidence(item)} />)}
        </Stack>
    </Stack>
</Paper>;
};
