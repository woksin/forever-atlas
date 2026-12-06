// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Box, MenuItem, Paper, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useId, useState } from 'react';
import { CardTable } from '../../../Design/CardTable';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import type { CharacterOption } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useNow } from '../../useNow';
import { BossAttemptsForCharacter } from './BossAttempts';
import type { BossAttemptSnapshot } from './BossAttempts';
import { bossAttemptsText } from './bossAttemptsText';

const SourceStats = ({ addon, snapshot, now }: { addon: string; snapshot?: BossAttemptSnapshot | null; now: Date }) => {
    const text = useTranslation(bossAttemptsText);
    const format = useMessageFormat();
    const metric = (value?: number | null) => value == null ? text.notObserved : format.number(value);
    const time = (value?: number | null) => value == null ? text.notObserved : format.fill(text.seconds, { value: format.number(value, 2) });
    const labelId = useId();
    return <Box component='section' aria-labelledby={labelId}>
        <Typography id={labelId} component='h3' variant='subtitle1'>{addon}</Typography>
        {snapshot && <Typography variant='body2' color='text.secondary'>
            {format.fill(text.fileAge, { when: format.instant(snapshot.fileModifiedAt), age: formatRelative(snapshot.fileModifiedAt, now, format.locale) })}
        </Typography>}
        {snapshot?.rows.length ? <CardTable size='small' aria-labelledby={labelId}>
            <TableHead><TableRow>
                {addon === 'BigWigs' && <TableCell>{text.instance}</TableCell>}
                <TableCell>{text.boss}</TableCell><TableCell>{text.difficulty}</TableCell>
                <TableCell>{text.kills}</TableCell><TableCell>{text.wipes}</TableCell>
                <TableCell>{text.best}</TableCell><TableCell>{text.last}</TableCell>
            </TableRow></TableHead>
            <TableBody>{snapshot.rows.map(row => <TableRow key={`${row.instance ?? ''}/${row.boss}/${row.difficulty}`}>
                {addon === 'BigWigs' && <TableCell>{row.instance}</TableCell>}
                <TableCell component='th' scope='row'>{row.boss}</TableCell><TableCell>{row.difficulty}</TableCell>
                <TableCell>{metric(row.kills)}</TableCell><TableCell>{metric(row.wipes)}</TableCell>
                <TableCell>{time(row.bestSeconds)}</TableCell><TableCell>{time(row.lastSeconds)}</TableCell>
            </TableRow>)}</TableBody>
        </CardTable> : <Typography variant='body2' color='text.secondary'>{text.notObserved}</Typography>}
    </Box>;
};

export const BossAttemptsPanel = ({ workspaceId, characterId, characters }: {
    workspaceId: Guid;
    characterId?: string;
    characters?: readonly CharacterOption[];
}) => {
    const text = useTranslation(bossAttemptsText);
    const titleId = useId();
    const now = useNow();
    const [selected, setSelected] = useState('');
    const owner = characterId ?? characters?.find(character => character.id === selected)?.id ?? characters?.[0]?.id;
    const [result] = BossAttemptsForCharacter.when(!!owner).use(owner ? { workspaceId, characterId: Guid.parse(owner) } : undefined);
    const record = result.data.find(row => row.id.toString() === owner && row.workspaceId.toString() === workspaceId.toString());
    return <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: { xs: 1.5, sm: 2 }, display: 'grid', gap: 1 }}>
        <Typography id={titleId} component='h2' variant='h2'>{text.title}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        {characters && characters.length > 1 && !characterId && <TextField select size='small' label={text.character} value={owner ?? ''}
            onChange={event => setSelected(event.target.value)} sx={{ justifySelf: 'start', minWidth: 200 }}>
            {characters.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
        </TextField>}
        {owner ? <QueryState {...result}>
            <SourceStats addon='DBM' snapshot={record?.dbm} now={now} />
            <SourceStats addon='BigWigs' snapshot={record?.bigWigs} now={now} />
        </QueryState> : <Typography color='text.secondary'>{text.notObserved}</Typography>}
    </Paper>;
};
