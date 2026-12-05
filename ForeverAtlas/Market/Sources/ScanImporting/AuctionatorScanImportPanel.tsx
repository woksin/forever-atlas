// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ChangeEvent, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { scrollTableSx, stackedFormSx } from '../../../Design/responsive';
import { AuctionatorMarketPreview, AuctionatorScanPreview, PreviewAuctionatorScan } from '../ScanPreviewing/ScanPreviewing';
import { AuctionatorMarketMapping, ImportAuctionatorScan } from './ScanImporting';
import { useSourcesLabels } from '../useSourcesLabels';
import { formatRange } from '../../../Design/evidence';
import { useTranslation } from '@cratis/arc.react';
import { onboardingText } from '../../../Onboarding/onboardingText';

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

const refusal = (outcome: { isAuthorized: boolean; isValid: boolean; validationResults: { message?: string }[] }, fallback: string, notAuthorized: string) => {
    if (!outcome.isAuthorized) return notAuthorized;
    if (!outcome.isValid) return outcome.validationResults.map(result => result.message).filter(Boolean).join(' ') || fallback;
    return fallback;
};

/**
 * Manual import of the player's own Auctionator scan: choose the file, review what was recognized, map each realm and faction key
 * to a market by hand, then import. No market scope is suggested from the addon's key.
 */
export const AuctionatorScanImportPanel = ({ workspaceId }: { workspaceId?: Guid }) => {
    const { text: sources, format, dateTime: formatDateTime } = useSourcesLabels();
    const text = sources.scanImport;
    const { mapping: { rulesetLabels } } = useTranslation(onboardingText);
    const datingText = (market: AuctionatorMarketPreview, determinable: boolean) => {
        if (!determinable || market.itemsDatedByScanDay === 0) return text.fileTimeOnly;
        const range = formatRange(formatDateTime(market.oldestObservedAt), formatDateTime(market.newestObservedAt), format.locale);
        const undated = market.pricedItems - market.itemsDatedByScanDay;
        return undated > 0 ? format.fill(text.byScanDayWithUndated, { range, undated }) : format.fill(text.byScanDay, { range });
    };
    const [previewCommand] = PreviewAuctionatorScan.use();
    const [importCommand] = ImportAuctionatorScan.use();
    const [file, setFile] = useState<ChosenFile>();
    const [preview, setPreview] = useState<AuctionatorScanPreview>();
    const [drafts, setDrafts] = useState<Record<string, ScopeDraft>>({});
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState<Message>();

    if (!workspaceId) return <Typography color='text.secondary'>{sources.selectWorkspaceToImport}</Typography>;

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
            setMessage({ severity: 'error', text: text.tooLarge });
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
                setMessage({ severity: 'error', text: refusal(outcome, text.readFailed, text.notAuthorized) });
            }
        } catch {
            setMessage({ severity: 'error', text: text.readFailed });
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
            importCommand.workspaceId = workspaceId;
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
                setMessage({ severity: 'error', text: refusal(result, text.importFailed, text.notAuthorized) });
                return;
            }
            const parts = [
                format.fill(text.stored, { items: outcome.items, markets: outcome.markets }),
                outcome.itemsDatedByFileTime > 0 ? format.fill(text.datedByFile, { count: outcome.itemsDatedByFileTime }) : '',
                outcome.rejectedRows > 0 ? format.fill(text.rejected, { count: outcome.rejectedRows }) : '',
                outcome.skippedItemKeys > 0 ? format.fill(text.skippedKeys, { count: outcome.skippedItemKeys }) : '',
                outcome.unmappedMarkets > 0 ? format.fill(text.unmapped, { count: outcome.unmappedMarkets }) : '',
            ];
            setMessage({ severity: outcome.items > 0 ? 'success' : 'warning', text: parts.filter(Boolean).join(' ') });
            reset();
        } catch {
            setMessage({ severity: 'error', text: text.importFailed });
        } finally {
            setBusy(false);
        }
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, alignItems: 'flex-start', width: '100%' }}>
            <Typography variant='body2' color='text.secondary'>{text.instructions}            </Typography>
            <Button variant='outlined' component='label' disabled={busy}>
                {busy ? text.working : text.choose}
                <input type='file' accept='.lua' hidden onChange={onFile} />
            </Button>
            {message && <Alert severity={message.severity} role='status'>{message.text}</Alert>}
            {file && preview && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, width: '100%' }}>
                    <Typography variant='body2'>
                        <strong>{file.name}</strong> · {preview.label} · {format.fill(text.fileLine, { schema: preview.schemaVersion, time: formatDateTime(file.modifiedAt) })}
                    </Typography>
                    {preview.warnings.map(warning => <Alert key={warning} severity='info'>{warning}</Alert>)}
                    <Alert severity='warning'>{text.enterScope}                    </Alert>
                    <TableContainer>
                        <Table size='small' aria-label={text.tableLabel} sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    <TableCell>{text.keyInFile}</TableCell>
                                    <TableCell>{text.pricedItems}</TableCell>
                                    <TableCell>{text.observed}</TableCell>
                                    <TableCell>{text.belongsTo}</TableCell>
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {preview.markets.map(market => (
                                    <TableRow key={market.providerMarketKey}>
                                        <TableCell component='th' scope='row'>{market.providerMarketKey || text.blankKey}</TableCell>
                                        {market.isReadable ? (
                                            <>
                                                <TableCell>
                                                    {market.pricedItems}
                                                    {market.invalidRows + market.skippedItemKeys > 0 && (
                                                        <Typography variant='caption' color='text.secondary' component='div'>
                                                            {format.fill(text.unusable, { invalid: market.invalidRows, skipped: market.skippedItemKeys })}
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
                                                                label={text[part]}
                                                                value={drafts[market.providerMarketKey]?.[part] ?? ''}
                                                                onChange={event => setPart(market.providerMarketKey, part, event.target.value)}
                                                                select={part === 'ruleset'}
                                                                slotProps={part === 'ruleset'
                                                                    ? { select: { SelectDisplayProps: { 'aria-label': format.fill(text.partLabel, { part: text[part], key: market.providerMarketKey }) } } }
                                                                    : { htmlInput: { maxLength: 40, 'aria-label': format.fill(text.partLabel, { part: text[part], key: market.providerMarketKey }) } }}
                                                                disabled={busy}>
                                                                {part === 'ruleset' && Object.entries(rulesetLabels).map(([code, label]) => <MenuItem key={code} value={code}>{label}</MenuItem>)}
                                                            </TextField>
                                                        ))}
                                                    </Box>
                                                </TableCell>
                                            </>
                                        ) : (
                                            <TableCell colSpan={3}>{format.fill(text.notReadable, { reason: market.unreadableReason })}</TableCell>
                                        )}
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                    {halfMapped && <Typography variant='body2' color='warning.main'>{text.halfMapped}</Typography>}
                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', ...stackedFormSx }}>
                        <Button variant='contained' onClick={importScan} disabled={busy || mapped.length === 0}>
                            {busy ? text.importing : format.fill(text.importMapped, { count: mapped.length })}
                        </Button>
                        <Button onClick={reset} disabled={busy}>{text.discard}</Button>
                    </Box>
                </Box>
            )}
        </Box>
    );
};
