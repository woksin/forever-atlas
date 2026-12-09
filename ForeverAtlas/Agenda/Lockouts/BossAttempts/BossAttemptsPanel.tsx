// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { useId, useState } from 'react';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import type { CharacterOption } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useNow } from '../../useNow';
import { BossAttemptsForCharacter } from './BossAttempts';
import type { BossAttemptSnapshot } from './BossAttempts';
import { bossAttemptsText } from './bossAttemptsText';
import '../../agenda.css';

const SourceStats = ({ addon, snapshot, now }: { addon: string; snapshot?: BossAttemptSnapshot | null; now: Date }) => {
    const text = useTranslation(bossAttemptsText);
    const format = useMessageFormat();
    const metric = (value?: number | null) => value == null ? text.notObserved : format.number(value);
    const time = (value?: number | null) => value == null ? text.notObserved : format.fill(text.seconds, { value: format.number(value, 2) });
    const labelId = useId();
    return <section aria-labelledby={labelId}>
        <h3 id={labelId} className='agenda-heading agenda-heading--sub'>{addon}</h3>
        {snapshot && <p className='agenda-text agenda-text--small agenda-secondary'>
            {format.fill(text.fileAge, { when: format.instant(snapshot.fileModifiedAt), age: formatRelative(snapshot.fileModifiedAt, now, format.locale) })}
        </p>}
        {snapshot?.rows.length ? <NativeCardTable aria-labelledby={labelId}>
            <thead><tr>
                {addon === 'BigWigs' && <th scope='col'>{text.instance}</th>}
                <th scope='col'>{text.boss}</th><th scope='col'>{text.difficulty}</th>
                <th scope='col'>{text.kills}</th><th scope='col'>{text.wipes}</th>
                <th scope='col'>{text.best}</th><th scope='col'>{text.last}</th>
            </tr></thead>
            <tbody>{snapshot.rows.map(row => <tr key={`${row.instance ?? ''}/${row.boss}/${row.difficulty}`}>
                {addon === 'BigWigs' && <td>{row.instance}</td>}
                <th scope='row'>{row.boss}</th><td>{row.difficulty}</td>
                <td>{metric(row.kills)}</td><td>{metric(row.wipes)}</td>
                <td>{time(row.bestSeconds)}</td><td>{time(row.lastSeconds)}</td>
            </tr>)}</tbody>
        </NativeCardTable> : <p className='agenda-text agenda-text--small agenda-secondary'>{text.notObserved}</p>}
    </section>;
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
    return <Surface as='section' aria-labelledby={titleId} className='agenda-panel'>
        <h2 id={titleId} className='agenda-heading'>{text.title}</h2>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.note}</p>
        {characters && characters.length > 1 && !characterId && <LabeledDropdown className='agenda-start' label={text.character} value={owner ?? ''} width='200px'
            onChange={setSelected} options={characters.map(character => ({ value: character.id, label: character.name }))} />}
        {owner ? <QueryState {...result} hasData={result.hasData}>
            <SourceStats addon='DBM' snapshot={record?.dbm} now={now} />
            <SourceStats addon='BigWigs' snapshot={record?.bigWigs} now={now} />
        </QueryState> : <p className='agenda-text agenda-secondary'>{text.notObserved}</p>}
    </Surface>;
};
