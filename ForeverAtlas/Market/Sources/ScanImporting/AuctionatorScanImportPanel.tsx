// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useState } from 'react';
import { Alert, Box, Button, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { AuctionatorMarketPreview, AuctionatorScanPreview, PreviewAuctionatorScan } from '../ScanPreviewing/ScanPreviewing';
import { AuctionatorMarketMapping, ImportAuctionatorScan } from './ScanImporting';
import { formatDateTime } from '../../marketFormat';

const maxFileBytes = 16 * 1024 * 1024;

interface ScopeDraft {
    region: string;
    ruleset: string;
    house: string;
}

interface ChosenFile {
    name: string;
    content: string;
    modifiedAt: Date;
}

interface Message {
    severity: 'success' | 'warning' | 'error';
    text: string;
}

const emptyDraft: ScopeDraft = { region: '', ruleset: '', house: '' };

const isComplete = (draft: ScopeDraft | undefined): draft is ScopeDraft =>
    !!draft && !!draft.region.trim() && !!draft.ruleset.trim() && !!draft.house.trim();

const isStarted = (draft: ScopeDraft | undefined) => !!draft && (!!draft.region.trim() || !!draft.ruleset.trim() || !!draft.house.trim());

const refusal = (outcome: { isAuthorized: boolean; isValid: boolean; validationResults: { message?: string }[] }, fallback: string) => {
    if (!outcome.isAuthorized) return 'You are not authorized to import market data.';
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

const datingText = (market: AuctionatorMarketPreview, determinable: boolean) => {
    if (!determinable || market.itemsDatedByScanDay === 0) return 'File time only. The scans may be older, so these prices are never shown as fresh.';
    const range = `${formatDateTime(market.oldestObservedAt)} to ${formatDateTime(market.newestObservedAt)}`;
    const undated = market.pricedItems - market.itemsDatedByScanDay;
    return undated > 0 ? `${range} by scan day (day precision); ${undated} item(s) by file time only.` : `${range} by scan day (day precision).`;
};

/**
 * Manual import of the player's own Auctionator scan: choose the file, review what was recognized, map each realm and faction key
 * to a market by hand, then import. No market scope is suggested from the addon's key.
 */
export const AuctionatorScanImportPanel = () => {
    const [previewCommand] = PreviewAuctionatorScan.use();
    const [importCommand] = ImportAuctionatorScan.use();
    const [file, setFile] = useState<ChosenFile>();
    const [preview, setPreview] = useState<AuctionatorScanPreview>();
    const [drafts, setDrafts] = useState<Record<string, ScopeDraft>>({});
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState<Message>();

    const reset = () => {
        setFile(undefined);
        setPreview(undefined);
        setDrafts({});
    };

    const onFile = async (event: ChangeEvent<HTMLInputElement>) => {
        const chosen = event.target.files?.[0];
        event.target.value = '';
        if (!chosen) return;
        reset();
        if (chosen.size > maxFileBytes) {
            setMessage({ severity: 'error', text: 'Choose a file no larger than 16 MiB.' });
            return;
        }
        setBusy(true);
        setMessage(undefined);
        try {
            const content = new TextDecoder('utf-8', { fatal: true }).decode(await chosen.arrayBuffer());
            const modifiedAt = new Date(chosen.lastModified);
            previewCommand.content = content;
            previewCommand.fileModifiedAt = modifiedAt;
            const outcome = await previewCommand.execute();
            if (outcome.isSuccess && outcome.response) {
                setFile({ name: chosen.name, content, modifiedAt });
                setPreview(outcome.response);
            } else {
                setMessage({ severity: 'error', text: refusal(outcome, 'The file could not be read.') });
            }
        } catch {
            setMessage({ severity: 'error', text: 'The file could not be read.' });
        } finally {
            setBusy(false);
        }
    };

    const setPart = (key: string, part: keyof ScopeDraft, value: string) =>
        setDrafts(current => ({ ...current, [key]: { ...(current[key] ?? emptyDraft), [part]: value } }));

    const readable = preview?.markets.filter(market => market.isReadable) ?? [];
    const mapped = readable.filter(market => isComplete(drafts[market.providerMarketKey]));
    const halfMapped = readable.some(market => isStarted(drafts[market.providerMarketKey]) && !isComplete(drafts[market.providerMarketKey]));

    const importScan = async () => {
        if (!file || mapped.length === 0) return;
        setBusy(true);
        setMessage(undefined);
        try {
            importCommand.content = file.content;
            importCommand.fileModifiedAt = file.modifiedAt;
            importCommand.mappings = mapped.map(market => {
                const draft = drafts[market.providerMarketKey];
                const mapping = new AuctionatorMarketMapping();
                mapping.providerMarketKey = market.providerMarketKey;
                mapping.region = draft.region.trim();
                mapping.ruleset = draft.ruleset.trim();
                mapping.house = draft.house.trim();
                return mapping;
            });
            const result = await importCommand.execute();
            const outcome = result.response;
            if (!result.isSuccess || !outcome) {
                setMessage({ severity: 'error', text: refusal(result, 'The scan could not be imported.') });
                return;
            }
            const parts = [
                `Stored minimum buyouts for ${outcome.items} item(s) in ${outcome.markets} market(s).`,
                outcome.itemsDatedByFileTime > 0 ? `${outcome.itemsDatedByFileTime} dated by file time only.` : '',
                outcome.rejectedRows > 0 ? `${outcome.rejectedRows} unusable row(s) were rejected.` : '',
                outcome.skippedItemKeys > 0 ? `${outcome.skippedItemKeys} item key(s) that are not plain item ids were skipped.` : '',
                outcome.unmappedMarkets > 0 ? `${outcome.unmappedMarkets} key(s) were left unmapped and not imported.` : '',
            ];
            setMessage({ severity: outcome.items > 0 ? 'success' : 'warning', text: parts.filter(Boolean).join(' ') });
            reset();
        } catch {
            setMessage({ severity: 'error', text: 'The scan could not be imported.' });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, alignItems: 'flex-start', width: '100%' }}>
            <Typography variant='body2' color='text.secondary'>
                Choose Auctionator.lua from your account&apos;s SavedVariables folder after scanning in game and logging out. The file is read once and not kept.
                Only minimum buyouts (asks) are imported, never sales.
            </Typography>
            <Button variant='outlined' component='label' disabled={busy}>
                {busy ? 'Working…' : 'Choose Auctionator.lua'}
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
            {file && preview && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, width: '100%' }}>
                    <Typography variant='body2'>
                        <strong>{file.name}</strong> · {preview.label} · schema {preview.schemaVersion} · file time {formatDateTime(file.modifiedAt)}
                    </Typography>
                    {preview.warnings.map(warning => <Alert key={warning} severity='info'>{warning}</Alert>)}
                    <Alert severity='warning'>
                        Enter the region, ruleset and house for each key you want to import. Nothing is derived from the key&apos;s text; a key left blank is not imported.
                    </Alert>
                    <TableContainer>
                        <Table size='small' aria-label='Realm and faction keys in the file'>
                            <TableHead>
                                <TableRow>
                                    <TableCell>Key in the file</TableCell>
                                    <TableCell>Priced items</TableCell>
                                    <TableCell>Observed</TableCell>
                                    <TableCell>Market it belongs to</TableCell>
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {preview.markets.map(market => (
                                    <TableRow key={market.providerMarketKey}>
                                        <TableCell>{market.providerMarketKey || '(blank key)'}</TableCell>
                                        {market.isReadable ? (
                                            <>
                                                <TableCell>
                                                    {market.pricedItems}
                                                    {market.invalidRows + market.skippedItemKeys > 0 && (
                                                        <Typography variant='caption' color='text.secondary' component='div'>
                                                            {market.invalidRows} unusable, {market.skippedItemKeys} not plain item ids
                                                        </Typography>
                                                    )}
                                                </TableCell>
                                                <TableCell>{datingText(market, preview.scanDaysDeterminable)}</TableCell>
                                                <TableCell>
                                                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                                                        {(['region', 'ruleset', 'house'] as const).map(part => (
                                                            <TextField
                                                                key={part}
                                                                size='small'
                                                                label={part.charAt(0).toUpperCase() + part.slice(1)}
                                                                value={drafts[market.providerMarketKey]?.[part] ?? ''}
                                                                onChange={event => setPart(market.providerMarketKey, part, event.target.value)}
                                                                slotProps={{ htmlInput: { maxLength: 40, 'aria-label': `${part} for ${market.providerMarketKey}` } }}
                                                                disabled={busy}
                                                            />
                                                        ))}
                                                    </Box>
                                                </TableCell>
                                            </>
                                        ) : (
                                            <TableCell colSpan={3}>Not readable: {market.unreadableReason}</TableCell>
                                        )}
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                    {halfMapped && <Typography variant='body2' color='warning.main'>A key with only part of its market filled in will not be imported.</Typography>}
                    <Box sx={{ display: 'flex', gap: 1 }}>
                        <Button variant='contained' onClick={importScan} disabled={busy || mapped.length === 0}>
                            {busy ? 'Importing…' : `Import ${mapped.length} mapped key(s)`}
                        </Button>
                        <Button onClick={reset} disabled={busy}>Discard</Button>
                    </Box>
                </Box>
            )}
        </Box>
    );
};
