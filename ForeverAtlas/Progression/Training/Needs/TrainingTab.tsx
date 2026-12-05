// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { TrainingNeedsForCharacter } from './Needs';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { CatalogNotice, Notes, Panel, copperOrUnknown, label, stateColor, useProgressionLabels } from '../../progressionShared';
import { progressionText } from '../../progressionText';
import { trainingText } from '../trainingText';
import { scrollTableSx } from '../../../Design/responsive';

/** Trainer and riding needs of one character. */
export const TrainingTab = ({ characterId }: { characterId: Guid }) => {
    const { tab: text } = useTranslation(trainingText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [result] = TrainingNeedsForCharacter.use({ characterId });
    const data = result.data;
    const needs = data?.needs ?? [];

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={text.notFound}>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title={text.blocking} items={data.blocking} severity='warning' />
                    <Panel title={text.title}>
                        <Typography variant='body2' color='text.secondary'>
                            {fillTemplate(text.money, {
                                money: copperOrUnknown(data.observedCopper, text.notObservedMoney),
                                when: data.copperObservedAt ? fillTemplate(text.moneyWhen, { when: formatRelative(data.copperObservedAt) }) : '',
                                cost: copperOrUnknown(data.availableKnownCostCopper, shared.unknown),
                                unknownCost: data.availableWithUnknownCost > 0 ? fillTemplate(text.unknownCost, { count: data.availableWithUnknownCost }) : '',
                            })}
                        </Typography>
                        {needs.length === 0 ? <Typography color='text.secondary'>{text.empty}</Typography> : (
                            <TableContainer>
                                <Table size='small' aria-label={text.tableLabel} sx={scrollTableSx}>
                                    <TableHead>
                                        <TableRow>{Object.values(text.columns).map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {needs.map(need => (
                                            <TableRow key={need.key}>
                                                <TableCell component='th' scope='row'>{need.name}{need.provenance.isFixture && <Chip size='small' variant='outlined' label={text.fixture} sx={{ ml: 1 }} />}</TableCell>
                                                <TableCell>{label(labels.trainingKinds, need.kind, shared.unknown)}</TableCell>
                                                <TableCell>{need.requiredLevel}{need.levelsAway != null ? fillTemplate(text.levelsAway, { count: need.levelsAway }) : ''}</TableCell>
                                                <TableCell>
                                                    {copperOrUnknown(need.costCopper, text.costUnknown)}
                                                    {need.affordable === false && <Typography variant='caption' color='error' component='div'>{fillTemplate(text.shortBy, { amount: copperOrUnknown(need.shortfallCopper, shared.unknown) })}</Typography>}
                                                </TableCell>
                                                <TableCell>
                                                    <Chip size='small' color={stateColor(need.state, 1, -1)} variant={Number(need.state) === 0 ? 'outlined' : 'filled'} label={label(labels.trainingStates, need.state, shared.unknown)} />
                                                    <Typography variant='caption' color='text.secondary' component='div'>{need.reason}</Typography>
                                                </TableCell>
                                                <TableCell>{need.benefit}</TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                        )}
                    </Panel>
                    <Notes title={text.notModeled} items={data.notModeled} />
                </Box>
            )}
        </QueryState>
    );
};
