// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useAdapterDriftCheck } from '../../../Accounts/Import/AdapterDrift/AdapterDriftNotice';
import { ImportDriftNotices } from '../../../Accounts/Import/ImportDriftNotices';
import { ChangeEvent, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Checkbox, FormControlLabel, MenuItem, TextField, Typography } from '@mui/material';
import { stackedFormSx } from '../../../Design/responsive';
import { useSourcesLabels } from '../useSourcesLabels';
import { PreviewSavedPrices, SavedPricesPreview } from '../SavedPricePreviewing/SavedPricePreviewing';
import { ImportSavedPrices } from './SavedPriceImporting';
import { formatRange } from '../../../Design/evidence';
import { useTranslation } from '@cratis/arc.react';
import { onboardingText } from '../../../Onboarding/onboardingText';

interface SavedPriceImportPanelProps {
    sourceId: 'ahdb-scan' | 'auctioneer-classic-era-scan';
    workspaceId?: Guid;
}

interface ChosenFile {
    name: string;
    content: string;
    preview: SavedPricesPreview;
}

const maxFileBytes = 16 * 1024 * 1024;
const maxItems = 25000;
const validScopePart = /^[a-z0-9][a-z0-9 -]{0,39}$/i;
const validationMessage = (outcome: { isAuthorized: boolean; isValid: boolean; validationResults: { message?: string }[] }, fallback: string, notAuthorized: string) =>
    !outcome.isAuthorized ? notAuthorized
        : !outcome.isValid ? outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback : fallback;

export const SavedPriceImportPanel = ({ sourceId, workspaceId }: SavedPriceImportPanelProps) => {
    const { text: sources, format, dateTime: formatDateTime } = useSourcesLabels();
    const text = sources.savedImport;
    const { mapping: { rulesetLabels } } = useTranslation(onboardingText);
    const drift = useAdapterDriftCheck();
    const [previewCommand] = PreviewSavedPrices.use();
    const [importCommand] = ImportSavedPrices.use();
    const [file, setFile] = useState<ChosenFile>();
    const [boardKey, setBoardKey] = useState('');
    const [region, setRegion] = useState('');
    const [ruleset, setRuleset] = useState('');
    const [house, setHouse] = useState('');
    const [confirmed, setConfirmed] = useState(false);
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState<{ severity: 'success' | 'error'; text: string }>();

    if (!workspaceId) return <Typography color='text.secondary'>{sources.selectWorkspaceToImport}</Typography>;

    const classicEra = sourceId === 'auctioneer-classic-era-scan';
    const fileName = classicEra ? 'Auc-ScanData.lua' : 'AuctionDB.lua';
    const board = file?.preview.boards.find(candidate => candidate.key === boardKey);
    const canImport = !busy && confirmed && !!board && board.items <= maxItems
        && [region, ruleset, house].every(part => validScopePart.test(part.trim()));

    const reset = () => {
        setFile(undefined);
        setBoardKey('');
        setRegion('');
        setRuleset('');
        setHouse('');
        setConfirmed(false);
    };

    const chooseFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const chosen = event.target.files?.[0];
        event.target.value = '';
        if (!chosen) return;
        reset();
        setMessage(undefined);
        drift.clear();
        if (chosen.size > maxFileBytes) {
            setMessage({ severity: 'error', text: text.tooLarge });
            return;
        }
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await chosen.arrayBuffer());
            if (await drift.refuses(workspaceId, classicEra ? 'auctioneer' : 'auction-house-database', [content])) return;
            previewCommand.sourceId = sourceId;
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setFile({ name: chosen.name, content, preview: outcome.response });
            } else {
                setMessage({ severity: 'error', text: validationMessage(outcome, text.readFailed, text.notAuthorized) });
            }
        } catch {
            setMessage({ severity: 'error', text: text.readFailed });
        } finally {
            previewCommand.content = '';
            setBusy(false);
        }
    };

    const importPrices = async () => {
        if (!file || !canImport) return;
        setBusy(true);
        setMessage(undefined);
        try {
            importCommand.workspaceId = workspaceId;
            importCommand.sourceId = sourceId;
            importCommand.content = file.content;
            importCommand.boardKey = boardKey;
            importCommand.region = region.trim();
            importCommand.ruleset = ruleset.trim();
            importCommand.house = house.trim();
            importCommand.confirmed = confirmed;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setMessage({ severity: 'success', text: format.fill(text.imported, { items: outcome.response.items, skipped: outcome.response.skippedRows }) });
                reset();
            } else {
                setMessage({ severity: 'error', text: validationMessage(outcome, text.importFailed, text.notAuthorized) });
            }
        } catch {
            setMessage({ severity: 'error', text: text.importFailed });
        } finally {
            importCommand.content = '';
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <ImportDriftNotices finding={drift.finding} workspaceId={workspaceId} />
            <Typography color='text.secondary'>
                {classicEra ? text.classicOnly : text.foreverOnly}
                {text.instructions}
                {!classicEra && text.noShared}
            </Typography>
            <Box>
                <Button component='label' variant='outlined' disabled={busy}>
                    {format.fill(text.choose, { file: fileName })}
                    <input hidden type='file' accept='.lua' disabled={busy} onChange={event => void chooseFile(event)} />
                </Button>
            </Box>
            {message && <Alert severity={message.severity}>{message.text}</Alert>}
            {file && <>
                <Typography variant='body2'>{file.name} · {file.preview.label} · {file.preview.schema}</Typography>
                <TextField select label={text.key} value={boardKey} disabled={busy}
                    onChange={event => { setBoardKey(event.target.value); setConfirmed(false); }}>
                    <MenuItem value=''>{text.chooseKey}</MenuItem>
                    {file.preview.boards.map(candidate => <MenuItem key={candidate.key} value={candidate.key}>{candidate.key}</MenuItem>)}
                </TextField>
                {board && <>
                    <Typography variant='body2'>
                        {format.fill(text.summary, { items: board.items, range: formatRange(formatDateTime(board.oldestObservedAt), formatDateTime(board.newestObservedAt), format.locale), skipped: board.skippedRows })}
                    </Typography>
                    {board.items > maxItems && <Alert severity='warning'>{text.overLimit}</Alert>}
                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', ...stackedFormSx }}>
                        <TextField label={text.region} value={region} disabled={busy} onChange={event => { setRegion(event.target.value); setConfirmed(false); }} />
                        <TextField label={text.ruleset} value={ruleset} disabled={busy} onChange={event => { setRuleset(event.target.value); setConfirmed(false); }}
                            select={!classicEra} helperText={classicEra ? text.rulesetClassic : text.rulesetForever}>
                            {!classicEra && Object.entries(rulesetLabels).map(([code, label]) => <MenuItem key={code} value={code}>{label}</MenuItem>)}
                        </TextField>
                        <TextField label={text.house} value={house} disabled={busy} onChange={event => { setHouse(event.target.value); setConfirmed(false); }} />
                    </Box>
                    <FormControlLabel label={text.confirm}
                        control={<Checkbox checked={confirmed} disabled={busy} onChange={event => setConfirmed(event.target.checked)} />} />
                    <Box><Button variant='contained' disabled={!canImport} onClick={() => void importPrices()}>{text.import}</Button></Box>
                </>}
            </>}
        </Box>
    );
};
