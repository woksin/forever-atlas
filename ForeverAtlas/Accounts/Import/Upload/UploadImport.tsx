// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useState } from 'react';
import { Alert, Box, Button, Chip, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { outgoingMailText } from '../../../Inventory/OutgoingMail/outgoingMailText';
import { ImportPreview, PreviewSavedVariables } from './Upload';
import { PreviewPortableExport } from '../Portable/Portable';
import { AccountExport } from '../AccountExport';
import { registerTalentsExportField } from '../TalentsExportFields';
import { registerItemInfoExportField } from '../ItemInfoExportFields';
import { ImportAccountExport } from '../Importing/Importing';
import { CompletenessChip } from '../../../Design/CompletenessChip';

registerTalentsExportField();
registerItemInfoExportField();

type Phase = 'idle' | 'previewing' | 'previewed' | 'importing' | 'done' | 'failed';
type ImportSource = 'atlas' | 'alts' | 'portable' | 'auto';
const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

const portableExports = (text: string): AccountExport[] => {
    const parsed = JSON.parse(text);
    if (parsed?.isDemo === true) throw new Error('Demo exports are not imported as real observations.');
    const wrapped = Array.isArray(parsed?.accountExports);
    if (wrapped && parsed.schemaVersion !== 1 && parsed.schemaVersion !== 2) throw new Error('Invalid portable account export.');
    const snapshots: AccountExport[] = wrapped ? parsed.accountExports : [parsed];
    if (snapshots.length < 1 || snapshots.length > 64 || snapshots.some(snapshot => snapshot?.schemaVersion !== 1)) {
        throw new Error('Invalid portable account export.');
    }
    return snapshots;
};

export const UploadImport = ({ workspaceId, source = 'auto' }: { workspaceId?: string; source?: ImportSource }) => {
    const outgoingMail = useTranslation(outgoingMailText);
    const [preview] = PreviewSavedVariables.use();
    const [previewPortable] = PreviewPortableExport.use();
    const [importExport] = ImportAccountExport.use();
    const [phase, setPhase] = useState<Phase>('idle');
    const [result, setResult] = useState<ImportPreview>();
    const [remaining, setRemaining] = useState<AccountExport[]>([]);
    const [message, setMessage] = useState<string>();
    const [accountToken, setAccountToken] = useState('');
    const itemCount = result && 'items' in result.export && Array.isArray(result.export.items) ? result.export.items.length : 0;
    const isPortable = source === 'portable';
    const busy = phase === 'previewing' || phase === 'importing';

    const fail = (text: string) => { setMessage(text); setPhase('failed'); };

    const reviewNext = async (exports: AccountExport[], id: Guid) => {
        previewPortable.workspaceId = id;
        previewPortable.export = exports[0];
        const outcome = await previewPortable.execute();
        if (!outcome.isSuccess || !outcome.response) {
            fail('The canonical JSON account export could not be previewed.');
            return;
        }
        setRemaining(exports.slice(1));
        setResult(outcome.response as ImportPreview);
        setPhase('previewed');
    };

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.target.files?.[0];
        event.target.value = '';
        if (!file || !workspaceId) return;
        if (file.size > 16 * 1024 * 1024) {
            fail('Choose a file no larger than 16 MiB.');
            return;
        }
        setPhase('previewing');
        setMessage(undefined);
        setRemaining([]);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await file.arrayBuffer());
            const id = Guid.parse(workspaceId);
            if (isPortable) {
                await reviewNext(portableExports(content), id);
                return;
            }
            preview.content = content;
            preview.workspaceId = id;
            preview.accountToken = Guid.parse(uuid.test(accountToken) ? accountToken : '00000000-0000-0000-0000-000000000000');
            const outcome = await preview.execute();
            if (outcome.isSuccess && outcome.response) {
                setResult(outcome.response as ImportPreview);
                setPhase('previewed');
            } else {
                fail(outcome.isValid ? 'The file could not be previewed.' : 'The file is not a valid SavedVariables export, or needs an account token for Alts Forever, AltStable, Nova Instance Tracker or NovaWorldBuffs.');
            }
        } catch {
            fail(isPortable ? 'The file could not be read as canonical account JSON. Use the demo option for sample data.' : 'The file could not be read.');
        }
    };

    const confirm = async () => {
        if (!result || !workspaceId) return;
        setPhase('importing');
        try {
            const id = Guid.parse(workspaceId);
            importExport.export = result.export;
            importExport.workspaceId = id;
            const outcome = await importExport.execute();
            if (!outcome.isSuccess) fail('The import failed.');
            else if (remaining.length) await reviewNext(remaining, id);
            else setPhase('done');
        } catch {
            fail('The import failed.');
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            {(source === 'auto' || source === 'alts') && (
                <Box sx={{ display: 'flex', gap: 1, alignItems: 'start', flexWrap: 'wrap' }}>
                    <TextField label={source === 'alts' ? 'Alts Forever account token' : 'Third-party account token'} value={accountToken} onChange={e => setAccountToken(e.target.value.trim())}
                        disabled={busy} error={accountToken.length > 0 && !uuid.test(accountToken)} size='small'
                        helperText={source === 'alts'
                            ? 'Reuse the same UUID for this account in uploads and the connector. It is not your account name.'
                            : 'Reuse the same UUID for later files from this account. It is not your account name.'} />
                    <Button disabled={busy} onClick={() => setAccountToken(crypto.randomUUID())}>Generate token</Button>
                </Box>
            )}
            <Button variant='outlined' component='label' disabled={!workspaceId || busy || (source === 'alts' && !uuid.test(accountToken))} sx={{ alignSelf: 'flex-start' }}>
                {isPortable ? 'Choose canonical JSON' : source === 'atlas' ? 'Choose ForeverAtlas.lua' : source === 'alts' ? 'Choose AltsForever.lua' : 'Choose SavedVariables Lua'}
                <input type='file' accept={isPortable ? '.json' : '.lua'} hidden onChange={onFile} />
            </Button>
            {!workspaceId && <Typography color='text.secondary'>Waiting for a workspace…</Typography>}
            {phase === 'previewing' && <Typography color='text.secondary'>Reading preview…</Typography>}
            {phase === 'failed' && <Alert severity='error'>{message}</Alert>}
            {phase === 'done' && <Alert severity='success'>Import recorded.</Alert>}
            {(phase === 'previewed' || phase === 'importing') && result && (
                <Paper variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                    <Typography variant='subtitle1'>Detected format: {result.format}</Typography>
                    {remaining.length > 0 && <Typography color='text.secondary'>{remaining.length} more account snapshot(s) to review after this one.</Typography>}
                    {result.alreadyImported && <Alert severity='info'>Already imported — nothing new will be recorded</Alert>}
                    {result.warnings.map(w => <Alert key={w} severity='warning'>{w}</Alert>)}
                    {itemCount > 0 && <Typography color='text.secondary'>Item catalog observations: {itemCount}</Typography>}
                    {!!result.export.lootLog?.windows.length && <Typography variant='body2' color='text.secondary'>
                        This export contains {result.export.lootLog.windows.length.toLocaleString()} personal loot windows. Previously imported windows are kept without duplicates.
                    </Typography>}
                    {result.characters.length === 0 && itemCount === 0 && <Typography color='text.secondary'>This export contains no characters.</Typography>}
                    {result.characters.map((c, index) => (
                        <Box key={result.export.characters[index]?.sourceCharacterKey ?? index}>
                            <Typography sx={{ fontWeight: 700 }}>{c.name} {c.level != null && `· level ${c.level}`} {!c.isKnown && <Chip size='small' label='New' sx={{ ml: 1 }} />}</Typography>
                            <Typography variant='body2' color='text.secondary'>Observed {new Date(c.observedAt).toLocaleString()}</Typography>
                            {c.hasNameConflict && <Alert severity='warning'>Another character has this name. They will stay separate; do not confirm if you chose the wrong account token.</Alert>}
                            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mt: 0.5 }}>
                                {c.sections.map(s => <Box key={s.name} sx={{ display: 'flex', gap: 0.5, alignItems: 'center' }}><Typography variant='body2'>{s.name === 'outgoingMail' ? outgoingMail.title : s.name}</Typography><CompletenessChip completeness={s.completeness} /></Box>)}
                            </Box>
                        </Box>
                    ))}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={confirm} disabled={phase === 'importing'}>{phase === 'importing' ? 'Importing…' : 'Confirm import'}</Button>
                        <Button onClick={() => { setPhase('idle'); setResult(undefined); }} disabled={phase === 'importing'}>Cancel</Button>
                    </Box>
                </Paper>
            )}
        </Box>
    );
};
