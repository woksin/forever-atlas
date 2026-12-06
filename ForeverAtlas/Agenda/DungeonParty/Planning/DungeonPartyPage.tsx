// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link, useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Chip, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { instanceCapText } from '../../Instances/instanceCapText';
import { maximumBlockTitle } from '../../Week/weekPlan';
import { dungeonPartyText } from './dungeonPartyText';
import { DungeonPartyForCharacters } from './Planning';
import { usePartyEvidence } from './usePartyEvidence';

export const dungeonPartyPath = '/agenda/dungeon-party';
const maximumDungeonLength = 96;
const maximumParty = 5;
const plainLine = (value: string) => value.replace(/\s+/gu, ' ').trim();
const validLevel = (value: string) => /^\d{1,4}$/.test(value) && Number(value) >= 1 && Number(value) <= 1000;

const PartyResults = ({ workspaceId, ids }: { workspaceId: Guid; ids: string[] }) => {
    const text = useTranslation(dungeonPartyText);
    const cap = useTranslation(instanceCapText);
    const format = useMessageFormat();
    const evidenceFor = usePartyEvidence();
    const workspace = workspaceId.toString();
    const [params, setParams] = useSearchParams();
    const [result] = DungeonPartyForCharacters.use({ workspaceId, characterIds: ids.join(',') });
    const byId = new Map(result.data.filter(row => row.workspaceId.toString() === workspace).map(row => [row.id.toString(), row]));
    const rows = ids.flatMap(id => byId.get(id) ?? []);
    const dungeonInput = (params.get('dungeon') ?? '').slice(0, maximumDungeonLength);
    const dungeon = dungeonInput.trim();
    const minInput = (params.get('minLevel') ?? '').slice(0, 4);
    const maxInput = (params.get('maxLevel') ?? '').slice(0, 4);
    const min = Number(minInput);
    const max = Number(maxInput);
    const validRange = validLevel(minInput) && validLevel(maxInput) && min <= max;
    const valid = !!dungeon && !/\p{Cc}/u.test(dungeon) && validRange;
    const names = [...new Map(rows.flatMap(row => row.instanceNames).map(name => [name.toUpperCase(), name])).values()]
        .sort((a, b) => a.localeCompare(b, format.locale));
    const update = (key: string, value: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        next.set('workspace', workspace);
        if (value) next.set(key, value); else next.delete(key);
        return next;
    }, { replace: true });
    const evidence = rows.map(row => ({ row, sections: evidenceFor(row, dungeon, validRange ? min : 0, validRange ? max : 0) }));
    const heading = format.fill(text.summary, { dungeon, min, max });
    const note = `${cap.verify} ${cap.separate} ${text.questNote}`;
    const summary = valid ? [heading, note, ...evidence.flatMap(({ row, sections }) => [
        '', row.isDemo ? `${row.name} (${text.demo})` : row.name,
        ...sections.flatMap(section => section.lines.map(line => `- ${section.label}: ${line}`)),
    ])].map(plainLine).join('\n') : '';
    const title = plainLine(`${heading}: ${rows.map(row => row.name).join(', ')}`);
    const blockTitle = title.length <= maximumBlockTitle ? title : `${title.slice(0, maximumBlockTitle - 1).trimEnd()}…`;

    return <QueryState {...result} isEmpty={rows.length !== ids.length} emptyMessage={text.unavailable}>
        <Stack spacing={1}>
            <Stack direction={{ xs: 'column', sm: 'row' }} flexWrap='wrap' gap={1}>
                <TextField size='small' label={text.dungeon} value={dungeonInput} onChange={event => update('dungeon', event.target.value)}
                    slotProps={{ htmlInput: { maxLength: maximumDungeonLength } }} />
                {names.length > 0 && <TextField size='small' select label={text.observedName} value=''
                    onChange={event => update('dungeon', event.target.value)} sx={{ minWidth: { sm: 220 } }}>
                    {names.map(name => <MenuItem key={name} value={name} sx={{ whiteSpace: 'normal' }}>{name}</MenuItem>)}
                </TextField>}
                <TextField size='small' label={text.min} value={minInput} onChange={event => update('minLevel', event.target.value)}
                    slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 4 } }} />
                <TextField size='small' label={text.max} value={maxInput} onChange={event => update('maxLevel', event.target.value)}
                    slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 4 } }} />
            </Stack>
            {!valid && <Typography role='status' color='text.secondary'>{text.invalid}</Typography>}
            <Typography variant='body2' color='text.secondary'>{note}</Typography>
        </Stack>
        <Stack gap={1.5} sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', md: 'repeat(2, minmax(0, 1fr))' } }}>
            {evidence.map(({ row, sections }) => <Paper component='section' key={row.id.toString()} variant='outlined' sx={{ p: 2, overflowWrap: 'anywhere' }}>
                <Typography component='h2' variant='h2'>{row.name}</Typography>
                {row.isDemo && <Chip size='small' label={text.demo} />}
                <Stack component='dl' gap={1} sx={{ mb: 0 }}>
                    {sections.map(({ label, lines }) => <Stack key={label}>
                        <Typography component='dt' variant='subtitle2'>{label}</Typography>
                        {lines.map((line, index) => <Typography key={index} component='dd' variant='body2' sx={{ m: 0 }}>{line}</Typography>)}
                    </Stack>)}
                </Stack>
            </Paper>)}
        </Stack>
        <PrintActions audience={ExportAudience.Private} text={summary} print={false} />
        {valid && <Stack alignItems='flex-start' spacing={0.5}>
            <Button component={Link} variant='contained' to={`/agenda/week?workspace=${workspace}#week-block-editor`}
                state={{ dungeonPartyBlock: { workspace, title: blockTitle } }}>{text.agenda}</Button>
            <Typography variant='caption' color='text.secondary'>{text.agendaNote}</Typography>
        </Stack>}
    </QueryState>;
};

const PartySelection = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(dungeonPartyText);
    const format = useMessageFormat();
    const workspace = workspaceId.toString();
    const [params, setParams] = useSearchParams();
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const options = directory.data.filter(row => row.workspaceId.toString() === workspace && !row.retiredAt && !row.archivedAt && !row.isLinkedAlias)
        .map(row => ({ id: row.id.toString(), label: [row.name.toString(), row.class, row.region.toString(), row.ruleset.toString(), row.isDemo && text.demo]
            .filter(Boolean).join(' · ') }));
    const requested = params.getAll('character').map(id => id.toLowerCase());
    const ids = [...new Set(requested.filter(id => options.some(row => row.id === id)))].slice(0, maximumParty);
    const select = (values: string[]) => {
        const next = new URLSearchParams(params);
        next.set('workspace', workspace);
        next.delete('character');
        values.forEach(id => next.append('character', id));
        setParams(next);
    };
    return <QueryState {...directory} isEmpty={options.length < 2} emptyMessage={text.tooFew}>
        {requested.length !== ids.length && <Alert severity='warning'>{text.unavailable}</Alert>}
        {ids.length < Math.min(options.length, maximumParty) && <TextField size='small' select label={text.add} value=''
            onChange={event => select([...ids, event.target.value])} sx={{ width: { xs: '100%', sm: 320 } }}>
            {options.filter(row => !ids.includes(row.id)).map(row => <MenuItem key={row.id} value={row.id} sx={{ whiteSpace: 'normal' }}>{row.label}</MenuItem>)}
        </TextField>}
        <Stack direction='row' flexWrap='wrap' gap={1} role='group' aria-label={text.selection}>
            {ids.map(id => {
                const label = options.find(row => row.id === id)?.label ?? id;
                return <Chip key={id} label={label} aria-label={format.fill(text.remove, { name: label })} sx={{ maxWidth: '100%' }}
                    onDelete={() => select(ids.filter(value => value !== id))} />;
            })}
        </Stack>
        {ids.length === maximumParty && <Typography role='status' color='text.secondary'>{text.limit}</Typography>}
        {ids.length >= 2 ? <PartyResults key={ids.join(',')} workspaceId={workspaceId} ids={ids} />
            : <Typography role='status' color='text.secondary'>{text.pick}</Typography>}
    </QueryState>;
};

export const DungeonPartyPage = () => {
    const text = useTranslation(dungeonPartyText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const back = selected ? `/agenda?workspace=${selected.id.toString()}` : '/agenda';
    return <Stack component='section' spacing={2} sx={{ minWidth: 0 }}>
        <Button component={Link} to={back} sx={{ alignSelf: 'flex-start' }}>{text.back}</Button>
        <Typography component='h1' variant='h1'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <QueryState isPerforming={isLoading} hasData={!!selected} isAuthorized isSuccess={!isFailed} isEmpty={!selected} emptyMessage={text.workspace}>
            {selected && <PartySelection key={selected.id.toString()} workspaceId={selected.id} />}
        </QueryState>
    </Stack>;
};
