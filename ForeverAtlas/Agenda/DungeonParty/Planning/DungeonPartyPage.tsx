// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Chip, Message, Tag } from '@cratis/components/Display';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { ExportAudience } from '../../../Exporting/ExportNotice';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { instanceCapText } from '../../Instances/instanceCapText';
import { maximumBlockTitle } from '../../Week/weekPlan';
import '../../agenda.css';
import { AgendaSectionNav } from '../../Navigation/AgendaSectionNav';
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

    return <QueryState {...result} hasData={result.hasData} isEmpty={rows.length !== ids.length} emptyMessage={text.unavailable}>
        <div className='agenda-stack agenda-stack--tight'>
            <div className='agenda-fields'>
                <LabeledTextInput label={text.dungeon} value={dungeonInput} onChange={next => update('dungeon', next)} maxLength={maximumDungeonLength} />
                {names.length > 0 && <LabeledDropdown label={text.observedName} value='' onChange={next => update('dungeon', next)}
                    options={names.map(name => ({ value: name, label: name }))} width='220px' />}
                <LabeledTextInput label={text.min} value={minInput} onChange={next => update('minLevel', next)} inputMode='numeric' maxLength={4} />
                <LabeledTextInput label={text.max} value={maxInput} onChange={next => update('maxLevel', next)} inputMode='numeric' maxLength={4} />
            </div>
            {!valid && <p role='status' className='agenda-text agenda-secondary'>{text.invalid}</p>}
            <p className='agenda-text agenda-text--small agenda-secondary'>{note}</p>
        </div>
        <div className='agenda-cards agenda-cards--roomy'>
            {evidence.map(({ row, sections }) => <Surface as='section' key={row.id.toString()} className='agenda-panel agenda-panel--card agenda-wrap'>
                <h2 className='agenda-heading'>{row.name}</h2>
                {row.isDemo && <Tag severity='secondary' value={text.demo} />}
                <dl className='agenda-definitions agenda-definitions--stacked'>
                    {sections.map(({ label, lines }) => <div key={label}>
                        <dt className='agenda-text agenda-strong'>{label}</dt>
                        {lines.map((line, index) => <dd key={index} className='agenda-text agenda-text--small'>{line}</dd>)}
                    </div>)}
                </dl>
            </Surface>)}
        </div>
        <PrintActions audience={ExportAudience.Private} text={summary} print={false} />
        {valid && <div className='agenda-stack agenda-stack--tight agenda-start'>
            <AtlasLinkButton variant='solid' to={`/agenda/week?workspace=${workspace}#week-block-editor`}
                state={{ dungeonPartyBlock: { workspace, title: blockTitle } }}>{text.agenda}</AtlasLinkButton>
            <span className='agenda-caption agenda-secondary'>{text.agendaNote}</span>
        </div>}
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
    return <QueryState {...directory} hasData={directory.hasData} isEmpty={options.length < 2} emptyMessage={text.tooFew}>
        {requested.length !== ids.length && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
        {ids.length < Math.min(options.length, maximumParty) && <LabeledDropdown label={text.add} value='' onChange={next => select([...ids, next])} width='320px'
            options={options.filter(row => !ids.includes(row.id)).map(row => ({ value: row.id, label: row.label }))} />}
        <div className='agenda-inline' role='group' aria-label={text.selection}>
            {ids.map(id => {
                const label = options.find(row => row.id === id)?.label ?? id;
                return <Chip key={id} label={label} removable removeAriaLabel={format.fill(text.remove, { name: label })}
                    onRemove={() => select(ids.filter(value => value !== id))} />;
            })}
        </div>
        {ids.length === maximumParty && <p role='status' className='agenda-text agenda-secondary'>{text.limit}</p>}
        {ids.length >= 2 ? <PartyResults key={ids.join(',')} workspaceId={workspaceId} ids={ids} />
            : <p role='status' className='agenda-text agenda-secondary'>{text.pick}</p>}
    </QueryState>;
};

export const DungeonPartyPage = () => {
    const text = useTranslation(dungeonPartyText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const back = selected ? `/agenda/events?workspace=${selected.id.toString()}` : '/agenda/events';
    return <section className='agenda-stack agenda-stack--loose'>
        <AtlasLinkButton to={back} variant='ghost' className='agenda-start'>{text.back}</AtlasLinkButton>
        <h1 className='agenda-title'>{text.title}</h1>
        <AgendaSectionNav active='events' />
        <p className='agenda-text agenda-secondary'>{text.intro}</p>
        <QueryState isReady isPerforming={isLoading} hasData={!!selected} isAuthorized isSuccess={!isFailed} isEmpty={!selected} emptyMessage={text.workspace}>
            {selected && <PartySelection key={selected.id.toString()} workspaceId={selected.id} />}
        </QueryState>
    </section>;
};
