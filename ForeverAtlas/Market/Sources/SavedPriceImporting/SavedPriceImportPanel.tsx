// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useState } from 'react';
import { Alert, Box, Button, Checkbox, FormControlLabel, MenuItem, TextField, Typography } from '@mui/material';
import { formatDateTime } from '../../marketFormat';
import { PreviewSavedPrices, SavedPricesPreview } from '../SavedPricePreviewing/SavedPricePreviewing';
import { ImportSavedPrices } from './SavedPriceImporting';

interface SavedPriceImportPanelProps {
    sourceId: 'ahdb-scan' | 'auctioneer-classic-era-scan';
}

interface ChosenFile {
    name: string;
    content: string;
    preview: SavedPricesPreview;
}

const maxFileBytes = 16 * 1024 * 1024;
const maxItems = 25000;
const validScopePart = /^[a-z0-9][a-z0-9 -]{0,39}$/i;
const validationMessage = (outcome: { isAuthorized: boolean; isValid: boolean; validationResults: { message?: string }[] }, fallback: string) =>
    !outcome.isAuthorized ? 'You are not authorized to import market prices.'
        : !outcome.isValid ? outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback : fallback;

export const SavedPriceImportPanel = ({ sourceId }: SavedPriceImportPanelProps) => {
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
        if (chosen.size > maxFileBytes) {
            setMessage({ severity: 'error', text: 'Choose a SavedVariables file no larger than 16 MiB.' });
            return;
        }
        setBusy(true);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await chosen.arrayBuffer());
            previewCommand.sourceId = sourceId;
            previewCommand.content = content;
            const outcome = await previewCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setFile({ name: chosen.name, content, preview: outcome.response });
            } else {
                setMessage({ severity: 'error', text: validationMessage(outcome, 'The saved prices could not be read.') });
            }
        } catch {
            setMessage({ severity: 'error', text: 'The saved prices could not be read.' });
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
            importCommand.sourceId = sourceId;
            importCommand.content = file.content;
            importCommand.boardKey = boardKey;
            importCommand.region = region.trim();
            importCommand.ruleset = ruleset.trim();
            importCommand.house = house.trim();
            importCommand.confirmed = confirmed;
            const outcome = await importCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setMessage({ severity: 'success', text: `Imported ${outcome.response.items} dated item asks; ${outcome.response.skippedRows} rows skipped.` });
                reset();
            } else {
                setMessage({ severity: 'error', text: validationMessage(outcome, 'The saved prices could not be imported.') });
            }
        } catch {
            setMessage({ severity: 'error', text: 'The saved prices could not be imported.' });
        } finally {
            importCommand.content = '';
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography color='text.secondary'>
                {classicEra ? 'Classic Era 1.15.9 only, with the Auctioneer compatibility fork v1.15.9.2. Not for WoW Forever.' : 'WoW Forever only, with Auction House DataBase v2.8.3.'}
                {' Scan in game, log out or reload, then choose your own account-level SavedVariables file. Imported asks keep their scan time; they are not live prices or sales.'}
                {!classicEra && ' Do not use files containing prices shared by other players or imported from elsewhere.'}
            </Typography>
            <Box>
                <Button component='label' variant='outlined' disabled={busy}>
                    Choose {fileName}
                    <input hidden type='file' accept='.lua' disabled={busy} onChange={event => void chooseFile(event)} />
                </Button>
            </Box>
            {message && <Alert severity={message.severity}>{message.text}</Alert>}
            {file && <>
                <Typography variant='body2'>{file.name} · {file.preview.label} · {file.preview.schema}</Typography>
                <TextField select label='Auction-house key in the file' value={boardKey} disabled={busy}
                    onChange={event => { setBoardKey(event.target.value); setConfirmed(false); }}>
                    <MenuItem value=''>Choose one key</MenuItem>
                    {file.preview.boards.map(candidate => <MenuItem key={candidate.key} value={candidate.key}>{candidate.key}</MenuItem>)}
                </TextField>
                {board && <>
                    <Typography variant='body2'>
                        {board.items} item asks, observed {formatDateTime(board.oldestObservedAt)} to {formatDateTime(board.newestObservedAt)}. {board.skippedRows} rows skipped.
                    </Typography>
                    {board.items > maxItems && <Alert severity='warning'>This key exceeds the 25,000 item import limit. No partial import is made.</Alert>}
                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                        <TextField label='Market region' value={region} disabled={busy} onChange={event => { setRegion(event.target.value); setConfirmed(false); }} />
                        <TextField label='Market ruleset' value={ruleset} disabled={busy} onChange={event => { setRuleset(event.target.value); setConfirmed(false); }}
                            helperText={classicEra ? 'Use Classic Era followed by the realm name.' : 'Use the WoW Forever ruleset, such as PvE.'} />
                        <TextField label='Market house' value={house} disabled={busy} onChange={event => { setHouse(event.target.value); setConfirmed(false); }} />
                    </Box>
                    <FormControlLabel label='This is my in-game scan from the supported addon version, and this file key belongs to the market I entered.'
                        control={<Checkbox checked={confirmed} disabled={busy} onChange={event => setConfirmed(event.target.checked)} />} />
                    <Box><Button variant='contained' disabled={!canImport} onClick={() => void importPrices()}>Import dated asks</Button></Box>
                </>}
            </>}
        </Box>
    );
};
