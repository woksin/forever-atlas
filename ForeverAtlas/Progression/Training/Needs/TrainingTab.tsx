// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { TrainingNeedsForCharacter } from './Needs';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CatalogNotice, Notes, Panel, copperOrUnknown, label, stateColor, useProgressionLabels } from '../../progressionShared';
import { progressionText } from '../../progressionText';
import { trainingText } from '../trainingText';
import '../Training.css';

const severities = { success: 'success', error: 'danger', warning: 'warn', info: 'info', default: 'secondary' } as const;

/** Trainer and riding needs of one character. */
export const TrainingTab = ({ characterId }: { characterId: Guid }) => {
    const { locale } = useMessageFormat();
    const { tab: text } = useTranslation(trainingText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [result] = TrainingNeedsForCharacter.use({ characterId });
    const data = result.isReady && result.hasData ? result.data : undefined;
    const needs = data?.needs ?? [];

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={text.notFound}>
            {data && (
                <div className='training-stack'>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title={text.blocking} items={data.blocking} severity='warning' />
                    <Panel title={text.title}>
                        <p className='training-body training-muted'>
                            {fillTemplate(text.money, {
                                money: copperOrUnknown(data.observedCopper, text.notObservedMoney, locale),
                                when: data.copperObservedAt ? fillTemplate(text.moneyWhen, { when: formatRelative(data.copperObservedAt, undefined, locale) }) : '',
                                cost: copperOrUnknown(data.availableKnownCostCopper, shared.unknown, locale),
                                unknownCost: data.availableWithUnknownCost > 0 ? fillTemplate(text.unknownCost, { count: data.availableWithUnknownCost }) : '',
                            })}
                        </p>
                        {needs.length === 0 ? <p className='training-text training-muted'>{text.empty}</p> : (
                            <div className='training-scroll'>
                                <table className='training-table' aria-label={text.tableLabel}>
                                    <thead>
                                        <tr>{Object.values(text.columns).map(h => <th scope='col' key={h}>{h}</th>)}</tr>
                                    </thead>
                                    <tbody>
                                        {needs.map(need => (
                                            <tr key={need.key}>
                                                <th scope='row'>{need.name}{need.provenance.isFixture && <Tag className='training-tag-gap' severity='secondary' value={text.fixture} />}</th>
                                                <td>{label(labels.trainingKinds, need.kind, shared.unknown)}</td>
                                                <td>{need.requiredLevel}{need.levelsAway != null ? fillTemplate(text.levelsAway, { count: need.levelsAway }) : ''}</td>
                                                <td>
                                                    {copperOrUnknown(need.costCopper, text.costUnknown, locale)}
                                                    {need.affordable === false && <div className='training-caption training-error'>{fillTemplate(text.shortBy, { amount: copperOrUnknown(need.shortfallCopper, shared.unknown, locale) })}</div>}
                                                </td>
                                                <td>
                                                    <Tag severity={severities[stateColor(need.state, 1, -1)]} value={label(labels.trainingStates, need.state, shared.unknown)} />
                                                    <div className='training-caption training-muted'>{need.reason}</div>
                                                </td>
                                                <td>{need.benefit}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            </div>
                        )}
                    </Panel>
                    <Notes title={text.notModeled} items={data.notModeled} />
                </div>
            )}
        </QueryState>
    );
};
