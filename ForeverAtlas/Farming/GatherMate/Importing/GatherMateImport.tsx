// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Panel } from '../../../Design/Planning';
import { ImportGatherMateNodes } from './Importing';

const maxBytes = 16 * 1024 * 1024;

export const GatherMateImport = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const [command, , clearCommand] = ImportGatherMateNodes.use();
    const [file, setFile] = useState<File>();
    const [pending, setPending] = useState(false);
    const [message, setMessage] = useState<string>();
    const [error, setError] = useState<string>();
    const inputId = useId();

    const importFile = async () => {
        if (!file || pending) return;
        setMessage(undefined);
        setError(undefined);
        if (file.size > maxBytes) {
            setError('Choose a SavedVariables file no larger than 16 MiB.');
            return;
        }

        setPending(true);
        try {
            command.workspaceId = Guid.parse(workspaceId);
            command.content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            const outcome = await command.execute();
            if (!outcome.isSuccess) {
                setError(!outcome.isAuthorized
                    ? 'You are not authorized to import GatherMate2 nodes in this workspace.'
                    : outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || 'GatherMate2 nodes could not be imported.');
                return;
            }
            setMessage('Import accepted. An unchanged set of nodes is not added again.');
        } catch {
            setError('GatherMate2 nodes could not be imported. Check that the file is readable UTF-8 Lua.');
        } finally {
            clearCommand();
            setPending(false);
        }
    };

    return (
        <Box id='import-gathermate2'>
            <Panel title='Import GatherMate2 nodes'>
                <Typography variant='body2' color='text.secondary'>
                    After logging out of WoW, choose your account’s GatherMate2.lua SavedVariables file (up to 25,000 nodes).
                    Importing replaces this workspace’s previous GatherMate2 snapshot. Use only node data you have permission to import.
                </Typography>
                {isDemo
                    ? <Alert severity='info'>Choose a non-demo workspace to import nodes.</Alert>
                    : <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}>
                        <label htmlFor={inputId}>GatherMate2 SavedVariables</label>
                        <input id={inputId} type='file' accept='.lua' disabled={pending} onChange={event => {
                            setFile(event.currentTarget.files?.[0]);
                            setMessage(undefined);
                            setError(undefined);
                        }} />
                        <Button variant='outlined' disabled={!file || pending} onClick={() => { void importFile(); }}>
                            {pending ? 'Importing…' : 'Import and replace'}
                        </Button>
                    </Box>}
                {message && <Alert severity='success'>{message}</Alert>}
                {error && <Alert severity='error'>{error}</Alert>}
            </Panel>
        </Box>
    );
};
