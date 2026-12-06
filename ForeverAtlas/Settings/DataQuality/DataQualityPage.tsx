// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Paper, Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Link } from 'react-router-dom';
import { ImportConflictsInInbox } from '../../Accounts/Import/Conflicts/ImportConflictsPanel';
import { useDataQuality } from './DataQualityContext';
import { dataQualityText } from './dataQualityText';
import { ObserverErrorsInInbox } from '../Coverage/ObserverErrors/ObserverErrorLedger';

export const DataQualityPage = () => {
    const text = useTranslation(dataQualityText);
    const { issues, state } = useDataQuality();
    return (
        <Stack component='section' gap={2}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {state === 'unavailable' && <Alert severity='warning'>{text.unavailable}</Alert>}
            {state === 'ready' && issues.length === 0 && <Typography>{text.empty}</Typography>}
            <ObserverErrorsInInbox />
            <ImportConflictsInInbox />
            {(state === 'loading' || state === 'noWorkspace' || state === 'demo') &&
                <Typography role='status' color='text.secondary'>{text[state]}</Typography>}
            {issues.length > 0 && <Stack component='ul' gap={1} sx={{ listStyle: 'none', p: 0, m: 0 }}>
                {issues.map(issue => <Paper component='li' variant='outlined' key={issue.id} sx={{ p: 2 }}>
                    <Typography component='h2' fontWeight={700}>{issue.title}</Typography>
                    <Typography color='text.secondary' sx={{ overflowWrap: 'anywhere' }}>{issue.description}</Typography>
                    <Box sx={{ mt: 1 }}><Button size='small' component={Link} to={issue.path}>{issue.action}</Button></Box>
                </Paper>)}
            </Stack>}
        </Stack>
    );
};
