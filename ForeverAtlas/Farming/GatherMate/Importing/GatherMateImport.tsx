// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { useId, useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { ImportGatherMateNodes } from './Importing';
import { farmingText } from '../../farmingText';

const maxBytes = 16 * 1024 * 1024;

export const GatherMateImport = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const drift = useAdapterDriftCheck();
    const [command, , clearCommand] = ImportGatherMateNodes.use();
    const [file, setFile] = useState<File>();
    const [pending, setPending] = useState(false);
    const [message, setMessage] = useState<string>();
    const [error, setError] = useState<string>();
    const inputId = useId();
    const { gatherImport } = useTranslation(farmingText);

    const importFile = async () => {
        if (!file || pending) return;
        setMessage(undefined);
        setError(undefined);
        drift.clear();
        if (file.size > maxBytes) {
            setError(gatherImport.tooLarge);
            return;
        }

        setPending(true);
        try {
            command.workspaceId = Guid.parse(workspaceId);
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            if (await drift.refuses(workspaceId, 'gathermate2', [content])) return;
            command.content = content;
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                setError(!outcome.isAuthorized
                    ? gatherImport.unauthorized
                    : outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || gatherImport.failed);
                return;
            }
            setMessage(gatherImport.accepted);
        } catch {
            setError(gatherImport.unreadable);
        } finally {
            clearCommand();
            setPending(false);
        }
    };

    return (
        <Box id='import-gathermate2'>
            <Panel title={gatherImport.title}>
                <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
                <Typography variant='body2' color='text.secondary'>
                    {gatherImport.intro}
                </Typography>
                {isDemo
                    ? <Alert severity='info'>{gatherImport.demo}</Alert>
                    : <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}>
                        <label htmlFor={inputId}>{gatherImport.fileLabel}</label>
                        <input id={inputId} type='file' accept='.lua' disabled={pending} onChange={event => {
                            setFile(event.currentTarget.files?.[0]);
                            setMessage(undefined);
                            setError(undefined);
                        }} />
                        <Button variant='outlined' disabled={!file || pending} onClick={() => { void importFile(); }}>
                            {pending ? gatherImport.importing : gatherImport.importAction}
                        </Button>
                    </Box>}
                {message && <Alert severity='success'>{message}</Alert>}
                {error && <Alert severity='error'>{error}</Alert>}
            </Panel>
        </Box>
    );
};
