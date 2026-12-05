// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Link, MenuItem, Paper, Stack, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { characterRolesText } from '../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../Characters/Roster/Roles/roleOptions';
import { CardTable } from '../../Design/CardTable';
import { completenessLabel, formatCopper, formatRelative } from '../../Design/format';
import { QueryState } from '../../Design/QueryState';
import { panelPadding } from '../../Design/responsive';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { parseGoldToCopper } from '../../Farming/money';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { committedGoldAnchor } from './Committed/committedGoldText';
import { GoldDistributionInWorkspace, type CharacterGoldDistribution, type GoldDistributionOverview } from './Distribution/Distribution';
import { goldDistributionText } from './Distribution/goldDistributionText';
import { SetCharacterGoldReserve } from './Reserving/Reserving';

const ReserveForm = ({ workspaceId, character }: { workspaceId: Guid; character: CharacterGoldDistribution }) => {
    const text = useTranslation(goldDistributionText);
    const [command, setValues] = SetCharacterGoldReserve.use();
    const { run, busy, succeeded, errors } = useCommandRunner(text.failed);
    const [draft, setDraft] = useState<string>();
    const stored = character.reserveCopper ?? undefined;
    const value = draft ?? (stored === undefined ? '' : String(stored / 10000));
    const next = parseGoldToCopper(value.replace(',', '.'));
    const invalid = value.trim() !== '' && next === undefined;

    const save = async () => {
        const saved = await run(async () => {
            setValues({ workspaceId, characterId: character.id, reserveCopper: next });
            return { isSuccess: (await command.execute()).isSuccess };
        });
        if (saved) setDraft(undefined);
    };

    return <Stack spacing={1}>
        <TextField label={text.amount} size='small' value={value} error={invalid} disabled={busy}
            onChange={event => setDraft(event.target.value)} helperText={text.inputHint} slotProps={{ htmlInput: { inputMode: 'decimal' } }} />
        <Button variant='contained' onClick={() => void save()} disabled={busy || invalid || next === stored} sx={{ alignSelf: 'start' }}>{text.save}</Button>
        {succeeded && draft === undefined && <Alert severity='success'>{text.saved}</Alert>}
        {errors.length > 0 && <Alert severity='error'>{text.failed}</Alert>}
    </Stack>;
};

const ObservedGold = ({ row }: { row: CharacterGoldDistribution }) => {
    const text = useTranslation(goldDistributionText);
    const format = useMessageFormat();
    if (row.observedCopper == null) return <>{text.unknownGold}</>;
    const at = row.observedAt;
    return <Box>
        <Typography variant='body2'>{formatCopper(row.observedCopper, format.locale)}</Typography>
        <Typography variant='caption' color='text.secondary' title={at ? format.instant(at) : undefined}>
            {format.fill(text.evidence, {
                age: at ? formatRelative(at, undefined, format.locale) : text.undated,
                completeness: completenessLabel(row.completeness, format.locale),
            })}
        </Typography>
    </Box>;
};

const DistributionCharacter = ({ label, hasKnownRealm }: { label: string; hasKnownRealm: boolean }) => {
    const { unknownRealm } = useTranslation(goldDistributionText);
    return <TableCell component='th' scope='row'>
        {label}
        {!hasKnownRealm && <Typography variant='caption' color='text.secondary' sx={{ display: 'block' }}>{unknownRealm}</Typography>}
    </TableCell>;
};

const DistributionRow = ({ row, label }: { row: CharacterGoldDistribution; label: string }) => {
    const text = useTranslation(goldDistributionText);
    const rolesText = useTranslation(characterRolesText);
    const format = useMessageFormat();
    const money = (copper: number) => formatCopper(copper, format.locale);
    const roles = roleOptions.filter(option => row.roles.includes(option.value)).map(option => rolesText[option.label]);
    const difference = row.differenceCopper;
    const comparison = difference == null ? text.noComparison : difference === 0 ? text.atReserve
        : format.fill(difference > 0 ? text.spare : text.short, { amount: money(Math.abs(difference)) });

    return <TableRow>
        <DistributionCharacter label={label} hasKnownRealm={row.hasKnownRealm} />
        <TableCell>{roles.join(', ') || text.none}</TableCell>
        <TableCell><ObservedGold row={row} /></TableCell>
        <TableCell>{row.reserveCopper == null ? text.noReserve : money(row.reserveCopper)}</TableCell>
        <TableCell>{comparison}</TableCell>
        <TableCell>
            {row.goalNeeds.length === 0 ? text.none : row.goalNeeds.map(goal => (
                <Typography key={goal.id.toString()} variant='body2'>
                    {format.fill(goal.remainingCopper == null ? text.goalUnknown : text.goal, {
                        name: goal.name, target: money(goal.targetCopper), remaining: goal.remainingCopper == null ? '' : money(goal.remainingCopper),
                    })}
                </Typography>
            ))}
        </TableCell>
    </TableRow>;
};

const DistributionView = ({ overview }: { overview: GoldDistributionOverview }) => {
    const text = useTranslation(goldDistributionText);
    const format = useMessageFormat();
    const [selection, setSelection] = useState('');
    const selected = overview.characters.find(row => row.id.toString() === selection);
    const nameCounts = new Map<string, number>();
    for (const row of overview.characters) nameCounts.set(row.name, (nameCounts.get(row.name) ?? 0) + 1);
    const labels = new Map(overview.characters.map(row => {
        const id = row.id.toString();
        const name = (nameCounts.get(row.name) ?? 0) > 1 ? `${row.name} · ${id.slice(0, 8)}` : row.name;
        return [id, row.isDemo ? format.fill(text.demo, { name }) : name] as const;
    }));

    return <>
        <TableContainer>
            <CardTable size='small' aria-label={text.title}>
                <TableHead>
                    <TableRow>{[text.character, text.roles, text.observed, text.reserve, text.difference, text.needs].map(heading => (
                        <TableCell key={heading}>{heading}</TableCell>
                    ))}</TableRow>
                </TableHead>
                <TableBody>{overview.characters.map(row => (
                    <DistributionRow key={row.id.toString()} row={row} label={labels.get(row.id.toString()) ?? row.name} />
                ))}</TableBody>
            </CardTable>
        </TableContainer>
        <Stack spacing={1} sx={{ maxWidth: 420 }}>
            <Typography component='h3' variant='subtitle1'>{text.reserveTitle}</Typography>
            <TextField select size='small' label={text.character} value={selected ? selection : ''} onChange={event => setSelection(event.target.value)}>
                {overview.characters.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>{labels.get(row.id.toString())}</MenuItem>)}
            </TextField>
            {selected && <ReserveForm key={selection} workspaceId={overview.workspaceId} character={selected} />}
        </Stack>
        <Typography component='h3' variant='subtitle1'>{text.transfers}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.transferNote}</Typography>
        {overview.suggestions.length === 0 ? <Typography variant='body2'>{text.noTransfers}</Typography> : (
            <Box component='ul' sx={{ my: 0, pl: 3 }}>
                {overview.suggestions.map(transfer => (
                    <Typography component='li' variant='body2' key={`${transfer.from}:${transfer.to}`}>
                        {format.fill(text.transfer, {
                            from: labels.get(transfer.from.toString()) ?? transfer.from.toString(),
                            to: labels.get(transfer.to.toString()) ?? transfer.to.toString(),
                            gold: formatCopper(transfer.copper, format.locale),
                        })}
                    </Typography>
                ))}
            </Box>
        )}
    </>;
};

export const GoldDistributionPanel = ({ workspaceId }: { workspaceId: string }) => {
    const text = useTranslation(goldDistributionText);
    const [result] = GoldDistributionInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const overview = result.data[0];
    return <Paper variant='outlined' component='section' aria-labelledby='gold-distribution-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
        <Typography id='gold-distribution-title' variant='h2' component='h2'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <Link component={RouterLink} to={`/goals?${new URLSearchParams({ workspace: workspaceId })}#${committedGoldAnchor}`} sx={{ alignSelf: 'flex-start' }}>
            {text.committedGold}
        </Link>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={!overview?.characters.length} emptyMessage={text.empty}>
            {overview && <DistributionView overview={overview} />}
        </QueryState>
    </Paper>;
};
