// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import type { Guid } from '@cratis/fundamentals';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { ExportAudience } from '../../../Exporting/ExportNotice';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MacroCacheStatus } from '../MacroCacheStatus';
import { MacroLibrariesForWorkspace, type MacroSourceHistory } from './Viewing';
import { macroChanges, type MacroRow } from './macroChanges';
import { macroLibraryText } from './macroLibraryText';
import '../../../Agenda/agenda.css';

type Roster = readonly CharacterDirectoryEntry[];
const useMacroText = () => useTranslation(macroLibraryText);
type MacroText = ReturnType<typeof useMacroText>;

export const MacroLibrarySection = ({ workspaceId, roster }: { workspaceId?: Guid; roster: Roster }) =>
    workspaceId ? <MacroLibraryPanel key={workspaceId.toString()} workspaceId={workspaceId} roster={roster} /> : null;

const MacroLibraryPanel = ({ workspaceId, roster }: { workspaceId: Guid; roster: Roster }) => {
    const text = useMacroText();
    const [query] = MacroLibrariesForWorkspace.use({ workspaceId });
    const rosterNames = new Map(roster.filter(character => character.workspaceId.toString() === workspaceId.toString())
        .map(character => [character.id.toString(), character.name]));
    const sources = query.data[0]?.sources ?? [];

    return <section>
        <h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3>
        <p>{text.caveat}</p>
        <QueryState isPerforming={query.isPerforming} isReady={query.isReady} hasData={query.hasData}
            isAuthorized={query.isAuthorized} isSuccess={query.isSuccess} isEmpty={sources.length === 0} emptyMessage={text.unscanned}>
            {[...sources].sort((left, right) => Number(right.source.isAccount) - Number(left.source.isAccount) ||
                left.source.id.toString().localeCompare(right.source.id.toString())).map(history => {
                const id = history.source.id.toString();
                const name = history.source.isAccount ? text.account.replace('{id}', id)
                    : rosterNames.get(id) ?? text.character.replace('{id}', id);
                return <MacroSource key={`${history.source.isAccount}:${id}`} history={history} name={name} text={text} />;
            })}
        </QueryState>
    </section>;
};

const MacroSource = ({ history, name, text }: { history: MacroSourceHistory; name: string; text: MacroText }) => {
    const { locale, instant } = useMessageFormat();
    const [latest, previous] = history.versions;
    if (latest?.status !== MacroCacheStatus.readable) return <section><h4>{name}</h4><p>{text.unreadable}</p></section>;

    const comparison = previous?.status === MacroCacheStatus.readable ? previous : undefined;
    const rows = macroChanges(latest.macros, comparison?.macros).sort((a, b) => a.macro.name.localeCompare(b.macro.name, locale));
    const date = comparison?.modifiedAt ? instant(comparison.modifiedAt) : undefined;

    return <section>
        <h4>{name}</h4>
        <MacroTable rows={rows} date={date} name={name} text={text} />
    </section>;
};

const MacroTable = ({ rows, date, name, text }: { rows: MacroRow[]; date?: string; name: string; text: MacroText }) => {
    const [selectedId, setSelectedId] = useState<number>();
    const selected = rows.find(({ macro }) => macro.id === selectedId);
    return <>
        <DataTableCore data={rows} dataKey='macro.id' emptyMessage={text.noMacros} pt={{ table: { 'aria-label': name } }}>
            <Column<MacroRow> field='macro.name' header={text.name} body={({ macro }) =>
                <Button size='small' variant='ghost' label={macro.name} onClick={() => setSelectedId(macro.id)} />} />
            <Column<MacroRow> field='macro.icon' header={text.icon} />
            <Column<MacroRow> header={text.length} body={({ macro }) => macro.body.length} />
            <Column<MacroRow> header={text.change} body={({ change }) => change && date ? text[change].replace('{date}', date) : null} />
        </DataTableCore>
        {selected && <div key={selected.macro.id}>
            <h5>{selected.macro.name}</h5>
            <TextArea aria-label={text.body} rows={6} readOnly value={selected.macro.body} />
            <PrintActions audience={ExportAudience.Private} text={selected.macro.body} print={false} />
        </div>}
    </>;
};
