// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { OverviewForWorkspace } from './Overview';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CatalogNotice, DemoChip, Panel, formatInstant, label, useProgressionLabels } from '../../progressionShared';
import { progressionText } from '../../progressionText';
import { hubText } from '../hubText';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';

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
    const data = result.data;
    const characters = data?.characters ?? [];
    const raids = data?.raids ?? [];

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={characters.length === 0} emptyMessage={page.noCharacters}>
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                <CatalogNotice catalog={data?.catalog} />
                <Box sx={{ display: 'grid', gap: 2, gridTemplateColumns: 'repeat(auto-fill, minmax(min(100%, 320px), 1fr))' }}>
                    {characters.map(card => {
                        const id = card.characterId.toString();
                        return (
                            <Paper key={id} variant='outlined' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                                    <Typography variant='h6' component='h2'>{String(card.name)}</Typography>
                                    <DemoChip isDemo={card.isDemo} />
                                </Box>
                                <Typography variant='body2' color='text.secondary'>
                                    {fillTemplate(text.levelClass, { level: card.level != null ? fillTemplate(text.level, { level: card.level }) : text.levelUnknown, class: card.class ?? text.classUnknown })}
                                </Typography>
                                <Typography variant='body2'>
                                    {fillTemplate(text.build, { build: card.buildRole != null ? fillTemplate(text.buildLine, { role: label(labels.gearRoles, card.buildRole, shared.unknown), stage: card.buildStage, weights: card.weightSetName }) : text.noBuild })}
                                </Typography>
                                <Typography variant='body2'>
                                    {fillTemplate(text.gear, { upgrades: countOrUnknown(card.recommendedUpgrades, text.upgradeSlots), goals: card.openGearGoals })}
                                </Typography>
                                <Typography variant='body2'>{fillTemplate(text.attunements, { done: countOrUnknown(card.attunementsComplete), total: card.attunementsTotal })}</Typography>
                                <Typography variant='body2'>{fillTemplate(text.reputation, { done: countOrUnknown(card.reputationGoalsReached), total: card.reputationGoals })}</Typography>
                                <Typography variant='body2'>{fillTemplate(text.training, { count: countOrUnknown(card.trainingAvailable) })}</Typography>
                                {card.nextSteps.length > 0 && (
                                    <Box>
                                        <Typography variant='subtitle2'>{text.nextSteps}</Typography>
                                        <Box component='ul' sx={{ m: 0, pl: 2.5 }}>{card.nextSteps.map(step => <li key={step}><Typography variant='body2' component='span'>{step}</Typography></li>)}</Box>
                                    </Box>
                                )}
                                {card.unknown.length > 0 && (
                                    <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                        {card.unknown.map(item => <Chip key={item} size='small' variant='outlined' label={item} />)}
                                    </Box>
                                )}
                                <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', mt: 'auto' }}>
                                    <Button size='small' onClick={() => onOpen('gear', id)}>{text.openGear}</Button>
                                    <Button size='small' onClick={() => onOpen('leveling', id)}>{text.openLeveling}</Button>
                                    <Button size='small' onClick={() => onOpen('quests', id)}>{text.openQuests}</Button>
                                    <Button size='small' onClick={() => onOpen('training', id)}>{text.openTraining}</Button>
                                </Box>
                            </Paper>
                        );
                    })}
                </Box>
                <Panel title={text.upcoming} action={<Button size='small' onClick={() => onOpen('raids')}>{text.openRaids}</Button>}>
                    {raids.length === 0 ? <Typography color='text.secondary'>{text.noRaids}</Typography> : (
                        <TableContainer>
                            <Table size='small' aria-label={text.upcoming} sx={scrollTableSx}>
                                <TableHead>
                                    <TableRow>{Object.values(text.columns).map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                </TableHead>
                                <TableBody>
                                    {raids.map(raid => (
                                        <TableRow key={raid.raidPlanId.toString()}>
                                            <TableCell component='th' scope='row'>{raid.contentName}</TableCell>
                                            <TableCell>{formatInstant(raid.plannedAt, raid.timeZoneId, locale)}</TableCell>
                                            <TableCell>{raid.characters}</TableCell>
                                            <TableCell>{raid.ready}</TableCell>
                                            <TableCell>{raid.notReady}</TableCell>
                                            <TableCell>{raid.undetermined}</TableCell>
                                        </TableRow>
                                    ))}
                                </TableBody>
                            </Table>
                        </TableContainer>
                    )}
                </Panel>
            </Box>
        </QueryState>
    );
};
