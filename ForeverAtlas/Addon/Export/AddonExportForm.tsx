// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../Exporting/ExportNotice';
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { addonText } from '../addonText';
import { setAddonExportLocale } from './downloadAddonExport';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';

interface AddonExportFormProps {
    workspaceId: Guid;
    initialCharacterId?: string;
    characterIds?: readonly string[];
    title: string;
    description: string;
    downloadLabel: string;
    failureMessage: string;
    options?: (busy: boolean) => ReactNode;
    download: (characterId: string, characterKey: string, signal: AbortSignal) => Promise<string[]>;
}

export const AddonExportForm = ({ workspaceId, initialCharacterId = '', characterIds, title, description, downloadLabel, failureMessage, options, download }: AddonExportFormProps) => {
    const { form: text } = useTranslation(addonText);
    const format = useMessageFormat();
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const [character, setCharacter] = useState(initialCharacterId);
    const [characterKey, setCharacterKey] = useState('');
    const [errors, setErrors] = useState<string[]>([]);
    const [busy, setBusy] = useState(false);
    const request = useRef<AbortController | null>(null);
    const characters = roster.data.filter(entry => !entry.isDemo && (!characterIds || characterIds.includes(entry.id.toString())));
    const characterId = characters.some(entry => entry.id.toString() === character) ? character : '';

    useEffect(() => () => request.current?.abort(), []);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!characterId || !characterKey || request.current) return;
        const controller = new AbortController();
        request.current = controller;
        setBusy(true);
        setErrors([]);
        try {
            setAddonExportLocale(format.locale);
            const refusals = await download(characterId, characterKey, controller.signal);
            if (!controller.signal.aborted) setErrors(refusals);
        } catch {
            if (!controller.signal.aborted) setErrors([failureMessage]);
        } finally {
            request.current = null;
            if (!controller.signal.aborted) setBusy(false);
        }
    };

    return (
        <Panel title={title}>
            <QueryState {...roster} isEmpty={characters.length === 0} emptyMessage={text.importFirst}>
                <Typography variant='body2' color='text.secondary'>{description}</Typography>
                <ExportNotice audience={ExportAudience.Private} />
                <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, alignItems: 'flex-start', mt: 1.5 }}>
                    <TextField select required size='small' label={text.character} value={characterId} disabled={busy}
                        onChange={event => { setCharacter(event.target.value); setCharacterKey(''); setErrors([]); }} sx={{ minWidth: 220 }}>
                        {characters.map(entry => <MenuItem key={entry.id.toString()} value={entry.id.toString()}>{entry.name.toString()}</MenuItem>)}
                    </TextField>
                    <TextField required size='small' label={text.characterKey} value={characterKey} disabled={busy} autoComplete='off'
                        slotProps={{ htmlInput: { spellCheck: false } }}
                        onChange={event => { setCharacterKey(event.target.value); setErrors([]); }} fullWidth
                        helperText={text.characterKeyHelp} />
                    {options?.(busy)}
                    <Button type='submit' variant='outlined' disabled={busy || !characterId || !characterKey}>
                        {busy ? text.preparing : downloadLabel}
                    </Button>
                    {errors.length > 0 && <Alert severity='error'>{errors.join(' ')}</Alert>}
                </Box>
            </QueryState>
        </Panel>
    );
};
