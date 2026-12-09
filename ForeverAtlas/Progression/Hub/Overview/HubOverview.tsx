// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { OverviewForWorkspace } from './Overview';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CatalogNotice, DemoChip, Panel, formatInstant, label, useProgressionLabels } from '../../progressionShared';
import { progressionText } from '../../progressionText';
import { hubText } from '../hubText';
import './HubOverview.css';

export interface HubOverviewProps {
    workspaceId: Guid;
    onOpen: (tab: string, characterId?: string) => void;
}

/** Progression hub: one card per character and the raid plans that have not passed. */
export const HubOverview = ({ workspaceId, onOpen }: HubOverviewProps) => {
    const { overview: text } = useTranslation(hubText);
    const { common: shared, page } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { locale } = useMessageFormat();
    const countOrUnknown = (value: number | undefined | null, template?: string): string => value == null ? text.unknown : template ? fillTemplate(template, { count: value }) : String(value);
    const [result] = OverviewForWorkspace.use({ workspaceId });
    const data = result.isReady && result.hasData ? result.data : undefined;
    const characters = data?.characters ?? [];
    const raids = data?.raids ?? [];

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={characters.length === 0} emptyMessage={page.noCharacters}>
            <div className='hub-overview'>
                <CatalogNotice catalog={data?.catalog} />
                <div className='hub-overview__cards'>
                    {characters.map(card => {
                        const id = card.characterId.toString();
                        return (
                            <Surface key={id} as='section' className='hub-overview__card'>
                                <div className='hub-overview__row'>
                                    <h2 className='hub-overview__title'>{String(card.name)}</h2>
                                    <DemoChip isDemo={card.isDemo} />
                                </div>
                                <p className='hub-overview__text hub-overview__muted'>
                                    {fillTemplate(text.levelClass, { level: card.level != null ? fillTemplate(text.level, { level: card.level }) : text.levelUnknown, class: card.class ?? text.classUnknown })}
                                </p>
                                <p className='hub-overview__text'>
                                    {fillTemplate(text.build, { build: card.buildRole != null ? fillTemplate(text.buildLine, { role: label(labels.gearRoles, card.buildRole, shared.unknown), stage: card.buildStage ?? shared.unknown, weights: card.weightSetName ?? shared.unknown }) : text.noBuild })}
                                </p>
                                <p className='hub-overview__text'>
                                    {fillTemplate(text.gear, { upgrades: countOrUnknown(card.recommendedUpgrades, text.upgradeSlots), goals: card.openGearGoals })}
                                </p>
                                <p className='hub-overview__text'>{fillTemplate(text.attunements, { done: countOrUnknown(card.attunementsComplete), total: card.attunementsTotal })}</p>
                                <p className='hub-overview__text'>{fillTemplate(text.reputation, { done: countOrUnknown(card.reputationGoalsReached), total: card.reputationGoals })}</p>
                                <p className='hub-overview__text'>{fillTemplate(text.training, { count: countOrUnknown(card.trainingAvailable) })}</p>
                                {card.nextSteps.length > 0 && (
                                    <div>
                                        <h3 className='hub-overview__subtitle'>{text.nextSteps}</h3>
                                        <ul className='hub-overview__list'>{card.nextSteps.map(step => <li key={step}><span>{step}</span></li>)}</ul>
                                    </div>
                                )}
                                {card.unknown.length > 0 && (
                                    <div className='hub-overview__row hub-overview__row--tight'>
                                        {card.unknown.map(item => <Tag key={item} value={item} severity='secondary' />)}
                                    </div>
                                )}
                                <div className='hub-overview__row hub-overview__actions'>
                                    <Button size='small' variant='ghost' onClick={() => onOpen('gear', id)}>{text.openGear}</Button>
                                    <Button size='small' variant='ghost' onClick={() => onOpen('leveling', id)}>{text.openLeveling}</Button>
                                    <Button size='small' variant='ghost' onClick={() => onOpen('quests', id)}>{text.openQuests}</Button>
                                    <Button size='small' variant='ghost' onClick={() => onOpen('training', id)}>{text.openTraining}</Button>
                                </div>
                            </Surface>
                        );
                    })}
                </div>
                <Panel title={text.upcoming} action={<Button size='small' variant='ghost' onClick={() => onOpen('raids')}>{text.openRaids}</Button>}>
                    {raids.length === 0 ? <p className='hub-overview__text hub-overview__muted'>{text.noRaids}</p> : (
                        <div className='hub-scroll'>
                            <table className='hub-table' aria-label={text.upcoming}>
                                <thead>
                                    <tr>{Object.values(text.columns).map(h => <th scope='col' key={h}>{h}</th>)}</tr>
                                </thead>
                                <tbody>
                                    {raids.map(raid => (
                                        <tr key={raid.raidPlanId.toString()}>
                                            <th scope='row'>{raid.contentName}</th>
                                            <td>{formatInstant(raid.plannedAt, raid.timeZoneId, locale)}</td>
                                            <td>{raid.characters}</td>
                                            <td>{raid.ready}</td>
                                            <td>{raid.notReady}</td>
                                            <td>{raid.undetermined}</td>
                                        </tr>
                                    ))}
                                </tbody>
                            </table>
                        </div>
                    )}
                </Panel>
            </div>
        </QueryState>
    );
};
