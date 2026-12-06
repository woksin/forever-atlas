// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Autocomplete, Checkbox, FormControlLabel, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useId, useMemo, useState } from 'react';
import { panelPadding } from '../../../Design/responsive';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import type { CollectionProgress } from './Progress';
import { collectionProgressText } from './collectionProgressText';

const kinds = ['mounts', 'companions', 'appearances'] as const;
type Kind = (typeof kinds)[number];

const optionsFor = (rows: CollectionProgress[], kind: Kind) => {
    const names = new Map<number, string>();
    for (const row of rows) {
        for (const evidence of (row.collectibleEvidence ?? [])) {
            if (evidence.kind !== kind) continue;
            for (const id of evidence.ids) if (!names.has(id)) names.set(id, `#${id}`);
        }
        for (const item of (row.knownCollectibles ?? [])) {
            if (item.kind === kind) names.set(item.id, `${item.name} (#${item.id})`);
        }
    }
    return [...names].sort(([left], [right]) => left - right).map(([id, label]) => ({ id, label }));
};

export const WhoStillNeedsIt = ({ rows }: { rows: CollectionProgress[] }) => {
    const { needs, unknown } = useTranslation(collectionProgressText);
    const { format, dateTime, relative } = useMarketFormat();
    const titleId = useId();
    const [assumeMissing, setAssumeMissing] = useState(false);
    const [kind, setKind] = useState<Kind>('mounts');
    const [item, setItem] = useState<number | null>(null);
    const rulesets = useMemo(() => [...new Set(rows.flatMap(row => row.ruleset ? [row.ruleset] : []))].sort(), [rows]);
    const [ruleset, setRuleset] = useState('');
    const activeRuleset = rulesets.includes(ruleset) ? ruleset : rulesets[0];
    const scoped = useMemo(() => rows.filter(row => !row.characterId || row.ruleset === activeRuleset), [rows, activeRuleset]);
    const options = useMemo(() => optionsFor(scoped, kind), [scoped, kind]);
    const selected = options.find(option => option.id === item) ?? null;
    return <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: panelPadding }}>
        <Stack spacing={1}>
            <Typography id={titleId} component='h3' variant='h3'>{needs.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{needs.coverage}</Typography>
            {rulesets.length > 1 && <TextField select size='small' label={needs.ruleset} value={activeRuleset}
                onChange={event => { setRuleset(event.target.value); setItem(null); }}>
                {rulesets.map(key => <MenuItem key={key} value={key}>{key}</MenuItem>)}
            </TextField>}
            <TextField select size='small' label={needs.kind} value={kind} onChange={event => { setKind(event.target.value as Kind); setItem(null); }}>
                {kinds.map(key => <MenuItem key={key} value={key}>{needs.kinds[key]}</MenuItem>)}
            </TextField>
            <Autocomplete size='small' options={options} value={selected} noOptionsText={needs.empty}
                onChange={(_, option) => setItem(option?.id ?? null)} renderInput={params => <TextField {...params} label={needs.item} />} />
            {selected && <FormControlLabel label={needs.assumeMissing} control={<Checkbox checked={assumeMissing}
                onChange={(_, checked) => setAssumeMissing(checked)} />} />}
            {selected && <Stack component='ul' spacing={0.5} sx={{ pl: 2.5, my: 0 }}>
                {scoped.filter(row => row.characterId).map(row => {
                    const evidence = row.collectibleEvidence?.find(section => section.kind === kind);
                    const state = evidence?.ids.includes(selected.id) ? needs.observed
                        : !evidence?.observedAt ? needs.unknown
                        : evidence.isComplete ? needs.missing
                        : assumeMissing ? needs.assumedMissing : needs.partial;
                    return <Typography component='li' key={row.characterId!.toString()}>
                        {format.fill(needs.character, { name: row.character ?? unknown, account: row.accountAlias ?? unknown, ruleset: row.ruleset ?? unknown })}
                        {' · '}{evidence?.observedAt ? format.fill(needs.withEvidence, {
                            state, source: needs.sources[kind], time: dateTime(evidence.observedAt),
                            age: relative(evidence.observedAt),
                        }) : state}
                    </Typography>;
                })}
            </Stack>}
        </Stack>
    </Paper>;
};
