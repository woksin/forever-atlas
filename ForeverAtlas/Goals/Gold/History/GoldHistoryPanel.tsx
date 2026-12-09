// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';
import { Surface } from '@cratis/components/Common';
import { completenessLabel } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { formatInstant, formatSignedCopper } from '../../../Farming/money';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { CharacterGoldHistory, GoldHistoryInWorkspace } from './History';
import '../../Goals.css';

const CharacterHistory = ({ history, name }: { history: CharacterGoldHistory; name: string }) => {
    const { history: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const locale = format.locale;
    const label = history.isDemo ? format.fill(text.demoSuffix, { name }) : name;
    const latest = history.points[0];
    if (!latest) return <p className='goals-body2'>{format.fill(text.none, { label })}</p>;

    return (
        <details>
            <summary className='goals-body2 goals-summary'>
                {format.fill(text.summary, { label, gold: formatSignedCopper(latest.copper, false, locale), completeness: completenessLabel(latest.completeness, locale) })}
            </summary>
            <div className='goals-scroll'>
                <table className='goals-table' aria-label={format.fill(text.tableLabel, { label })}>
                    <thead>
                        <tr>
                            <th scope='col'>{text.observedAt}</th>
                            <th scope='col' className='goals-table__number'>{text.gold}</th>
                            <th scope='col'>{text.completeness}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {history.points.map(point => (
                            <tr key={new Date(point.observedAt).toISOString()}>
                                <td>{formatInstant(point.observedAt, undefined, locale)}</td>
                                <td className='goals-table__number'>{formatSignedCopper(point.copper, false, locale)}</td>
                                <td>{completenessLabel(point.completeness, locale)}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
        </details>
    );
};

export const GoldHistoryPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const { history: text } = useTranslation(goalsText);
    const [result] = GoldHistoryInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const histories = [...result.data].sort((left, right) => characters.nameOf(left.id).localeCompare(characters.nameOf(right.id)));

    return (
        <Surface as='section' aria-labelledby='gold-history-title' className='goals-panel goals-panel--tight'>
            <h2 id='gold-history-title' className='goals-h2'>{text.title}</h2>
            <p className='goals-body goals-secondary'>{text.intro}</p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={histories.length === 0} emptyMessage={text.empty}>
                {histories.map(history => <CharacterHistory key={history.id.toString()} history={history} name={characters.nameOf(history.id)} />)}
            </QueryState>
        </Surface>
    );
};
