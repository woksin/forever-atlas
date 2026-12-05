// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { stackedFormSx } from '../../../Design/responsive';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MarketRetentionOption, MarketRetentionOptions, SetMarketRetention } from '../Retention/Retention';
import { PreviewMarketPrune, PruneMarketAnalytics, type PruneAgeCount } from './Pruning';
import { retentionText } from './retentionText';

const minimumRawDays = 7;
const maximumDays = 3650;
const confirmationWord = 'PRUNE';
const rowLayout = { display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx };

interface Draft { providerId: string; raw: string; hourly: string; daily: string }

const whole = (value: string) => /^\d+$/.test(value.trim()) ? Number(value) : NaN;

const validDraft = (draft: Draft) => {
    const raw = whole(draft.raw);
    const hourly = whole(draft.hourly);
    const daily = draft.daily.trim() === '' ? null : whole(draft.daily);
    return raw >= minimumRawDays && raw <= maximumDays && hourly >= raw && hourly <= maximumDays &&
        (daily === null || (daily >= hourly && daily <= maximumDays));
};

const RetentionForm = ({ options, onSaved }: { options: MarketRetentionOption[]; onSaved: () => void }) => {
    const text = useTranslation(retentionText);
    const { fill } = useMessageFormat();
    const [drafts, setDrafts] = useState<Draft[]>(() => options.map(option => ({
        providerId: option.providerId,
        raw: String(option.rule.rawDays),
        hourly: String(option.rule.hourlyDays),
        daily: option.rule.dailyDays == null ? '' : String(option.rule.dailyDays),
    })));
    const [command] = SetMarketRetention.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.saveFailed);
    const custom = options.some(option => !option.isDefault);
    const change = (providerId: string, field: 'raw' | 'hourly' | 'daily', value: string) =>
        setDrafts(current => current.map(draft => draft.providerId === providerId ? { ...draft, [field]: value } : draft));
    const save = async (useDefault: boolean) => {
        const saved = await run(() => {
            command.useDefault = useDefault;
            command.sources = useDefault ? [] : drafts.map(draft => ({
                providerId: draft.providerId,
                rawDays: whole(draft.raw),
                hourlyDays: whole(draft.hourly),
                dailyDays: draft.daily.trim() === '' ? undefined : whole(draft.daily),
            }));
            return command.execute();
        });
        if (saved) onSaved();
    };

    return (
        <Box sx={{ display: 'grid', gap: 1 }}>
            <Typography role='status'>{custom ? text.custom : text.usingDefault}</Typography>
            <Box component='ul' sx={{ my: 0, pl: 0, listStyle: 'none' }}>
                {drafts.map(draft => {
                    const option = options.find(candidate => candidate.providerId === draft.providerId);
                    const name = `${option?.name ?? draft.providerId}${option?.isFixture ? text.synthetic : ''}`;
                    return (
                        <Box component='li' key={draft.providerId} sx={{ mb: 1 }}>
                            <Box sx={rowLayout}>
                                <Typography sx={{ minWidth: { sm: 200 } }}>{name}</Typography>
                                <TextField type='number' size='small' label={fill(text.rawDays, { name })} value={draft.raw} disabled={busy}
                                    error={!validDraft(draft)} onChange={event => change(draft.providerId, 'raw', event.target.value)} />
                                <TextField type='number' size='small' label={fill(text.hourlyDays, { name })} value={draft.hourly} disabled={busy}
                                    error={!validDraft(draft)} onChange={event => change(draft.providerId, 'hourly', event.target.value)} />
                                <TextField type='number' size='small' label={fill(text.dailyDays, { name })} value={draft.daily} disabled={busy}
                                    error={!validDraft(draft)} helperText={text.dailyKept} onChange={event => change(draft.providerId, 'daily', event.target.value)} />
                            </Box>
                        </Box>
                    );
                })}
            </Box>
            <Typography variant='body2' color='text.secondary'>{fill(text.limits, { minimum: minimumRawDays, maximum: maximumDays })}</Typography>
            <Box sx={rowLayout}>
                <Button variant='contained' disabled={busy || drafts.length === 0 || !drafts.every(validDraft)} onClick={() => save(false)}>{text.save}</Button>
                <Button disabled={busy || !custom} onClick={() => save(true)}>{text.restoreDefault}</Button>
            </Box>
            {succeeded && <Typography variant='body2' role='status'>{text.saved}</Typography>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Box>
    );
};

const AgeCells = ({ count, number, date }: { count: PruneAgeCount; number: Intl.NumberFormat; date: (value: Date) => string }) => {
    const text = useTranslation(retentionText);
    const { fill } = useMessageFormat();
    return (
        <TableCell align='right'>
            {number.format(count.rows)}
            <Typography variant='body2' color='text.secondary'>
                {count.before == null ? text.kept : fill(text.pastRetention, { rows: number.format(count.pastRetention), date: date(count.before) })}
            </Typography>
        </TableCell>
    );
};

const PrunePreview = ({ revision }: { revision: number }) => {
    const text = useTranslation(retentionText);
    const { fill, locale } = useMessageFormat();
    const number = new Intl.NumberFormat(locale);
    const date = (value: Date) => new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(value));
    const [result, perform] = PreviewMarketPrune.use();
    const [command] = PruneMarketAnalytics.use();
    const [confirmation, setConfirmation] = useState('');
    const { busy, errors, succeeded, run } = useCommandRunner(text.pruneFailed);
    const preview = result.data;

    // Saved retention changes what a prune would remove, so the dry run is read again.
    useRefreshOn(String(revision), () => void perform());

    const prune = async () => {
        if (!preview) return;
        await run(() => {
            command.confirmation = confirmation;
            command.expectedRows = preview.rowsToRemove;
            return command.execute();
        });
        setConfirmation('');
        await perform();
    };

    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!preview || !preview.isAvailable} emptyMessage={text.storeUnavailable}>
            {preview && <Box sx={{ display: 'grid', gap: 1 }}>
                <Typography color='text.secondary'>{text.previewNote}</Typography>
                {preview.sources.length === 0 ? <Typography role='status'>{text.nothingStored}</Typography> :
                    <CardTable size='small' aria-label={text.preview}>
                        <TableHead><TableRow>
                            <TableCell>{text.source}</TableCell>
                            <TableCell align='right'>{text.raw}</TableCell>
                            <TableCell align='right'>{text.hourly}</TableCell>
                            <TableCell align='right'>{text.daily}</TableCell>
                        </TableRow></TableHead>
                        <TableBody>{preview.sources.map(source => (
                            <TableRow key={source.providerId}>
                                <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>
                                    {source.name}{source.isFixture ? text.synthetic : ''}
                                    {source.raw.oldest != null && source.raw.newest != null && <Typography variant='body2' color='text.secondary'>
                                        {fill(text.rawRange, { oldest: date(source.raw.oldest), newest: date(source.raw.newest) })}
                                    </Typography>}
                                </TableCell>
                                <AgeCells count={source.raw} number={number} date={date} />
                                <AgeCells count={source.hourly} number={number} date={date} />
                                <AgeCells count={source.daily} number={number} date={date} />
                            </TableRow>
                        ))}</TableBody>
                    </CardTable>}
                <Typography role='status'>
                    {preview.rowsToRemove > 0 ? fill(text.wouldRemove, { rows: number.format(preview.rowsToRemove) }) : text.nothingToPrune}
                </Typography>
                <Box><Button disabled={busy || result.isPerforming} onClick={() => void perform()}>{text.refresh}</Button></Box>
                {preview.rowsToRemove > 0 && <>
                    <Alert severity='warning'>{text.pruneWarning}</Alert>
                    <Box sx={rowLayout}>
                        <TextField size='small' label={fill(text.confirmLabel, { word: confirmationWord })} value={confirmation} disabled={busy}
                            onChange={event => setConfirmation(event.target.value)} />
                        <Button color='error' variant='outlined' disabled={busy || confirmation !== confirmationWord} onClick={prune}>{text.prune}</Button>
                    </Box>
                </>}
                {succeeded && <Typography variant='body2' role='status'>{text.pruned}</Typography>}
                {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
            </Box>}
        </QueryState>
    );
};

/** Retention per source, the dry run of a prune, and the confirmed prune of the analytical market store. */
export const RetentionPanel = () => {
    const text = useTranslation(retentionText);
    const [options, reload] = MarketRetentionOptions.use();
    const [revision, setRevision] = useState(0);
    const saved = () => {
        setRevision(current => current + 1);
        void reload();
    };

    return (
        <Box sx={{ display: 'grid', gap: 2 }}>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <Box component='section' sx={{ display: 'grid', gap: 1 }}>
                <Typography variant='h3' component='h3' sx={{ fontSize: 16 }}>{text.settings}</Typography>
                <QueryState {...options} hasData={options.hasData} isEmpty={options.data.length === 0} emptyMessage={text.noSources}>
                    <RetentionForm key={JSON.stringify(options.data.map(option => option.rule))} options={options.data} onSaved={saved} />
                </QueryState>
            </Box>
            <Box component='section' sx={{ display: 'grid', gap: 1 }}>
                <Typography variant='h3' component='h3' sx={{ fontSize: 16 }}>{text.preview}</Typography>
                <PrunePreview revision={revision} />
            </Box>
        </Box>
    );
};
