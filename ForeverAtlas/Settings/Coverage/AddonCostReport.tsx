// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { AddonCostsInWorkspace } from '../../Accounts/Import/AddonCost/AddonCost';
import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { QueryState } from '../../Design/QueryState';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { addonCostText } from './addonCostText';
import './Coverage.css';

export const AddonCostReport = ({ characters }: { characters: readonly CharacterDirectoryEntry[] }) => {
    const text = useTranslation(addonCostText);
    const format = useMessageFormat();
    const { selected } = useSelectedWorkspace();
    const [result] = AddonCostsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    if (!selected) return null;

    const readings = new Map((result.data ?? []).map(row => [row.id.toString(), row.reading] as const));
    const counter = (value?: number | null) => value == null ? text.unknown : format.number(value, 2);
    return (
        <section className='coverage-section'>
            <h2 className='coverage-section__heading'>{text.heading}</h2>
            <p className='coverage-section__note'>{text.answer}</p>
            <p className='coverage-section__note'>{text.note}</p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={characters.length === 0} emptyMessage={text.empty}>
                <NativeCardTable aria-label={text.heading} layout='scroll'>
                        <thead><tr>
                            <th scope='col'>{text.character}</th><th scope='col'>{text.observedAt}</th>
                            <th scope='col'>{text.memory}</th><th scope='col'>{text.cpu}</th><th scope='col'>{text.saved}</th>
                        </tr></thead>
                        <tbody>{characters.map(character => {
                            const id = character.id.toString();
                            const reading = readings.get(id);
                            return <tr key={id}>
                                <th scope='row'>{character.name}</th>
                                <td>{reading ? format.dateTime(reading.observedAt) : text.unknown}</td>
                                <td>{counter(reading?.memoryKiB)}</td>
                                <td>{counter(reading?.cpuMilliseconds)}</td>
                                <td>{reading?.savedVariablesEstimatedBytes == null ? text.unknown : reading.savedVariablesEstimatedBytes.toLocaleString(format.locale)}</td>
                            </tr>;
                        })}</tbody>
                </NativeCardTable>
            </QueryState>
        </section>
    );
};
