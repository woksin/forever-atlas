// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Box, Chip, Link, Stack, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { committedGoldAnchor } from '../../../Goals/Gold/Committed/committedGoldText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { TrainingAssistantForCharacter, type TrainerListing, type TrainingBudget } from './Assistant';
import { trainingAssistantText } from './trainingAssistantText';

export const TrainingBudgetLine = ({ budget }: { budget: TrainingBudget }) => {
    const text = useTranslation(trainingAssistantText);
    const { fill, locale } = useMessageFormat();
    const price = (value?: number | null) => value == null ? text.unknown : formatCopper(value, locale);
    return <Typography variant='body2'>
        {fill(text.budget, { wallet: price(budget.walletCopper), reserve: budget.reserveCopper == null ? text.noReserve : price(budget.reserveCopper), spendable: price(budget.spendableCopper) })}
        {budget.observedAt && ` · ${fill(text.seen, { age: formatRelative(budget.observedAt, undefined, locale) })}`}
    </Typography>;
};

const coverage = (covered: boolean | null | undefined, text: ReturnType<typeof trainingAssistantText.forLocale>) =>
    covered == null ? text.unknown : covered ? text.covered : text.short;

type Text = ReturnType<typeof trainingAssistantText.forLocale>;

const statusFor = (row: TrainerListing, text: Text) => {
    switch (row.state) {
        case 'known': return text.states.known;
        case 'unavailable': return text.states.unavailable;
        case 'available': return row.canTrainNow == null ? text.states.eligibility : row.canTrainNow ? text.states.available : text.states.later;
        default: return text.unknown;
    }
};

const TrainerServiceRow = ({ row, text }: { row: TrainerListing; text: Text }) => {
    const { number, locale } = useMessageFormat();
    return <TableRow>
        <TableCell component='th' scope='row'>{row.name}{row.rank && ` · ${row.rank}`}</TableCell>
        <TableCell>{row.requiredLevel == null ? text.unknown : number(row.requiredLevel)}</TableCell>
        <TableCell>{statusFor(row, text)}</TableCell>
        <TableCell>{row.costCopper == null ? text.unknown : formatCopper(row.costCopper, locale)}</TableCell>
        <TableCell>{row.state === 'known' ? text.notApplicable : coverage(row.covered, text)}</TableCell>
        <TableCell>{formatRelative(row.observedAt, undefined, locale)}</TableCell>
    </TableRow>;
};

const TrainerServices = ({ services, riding }: { services: TrainerListing[]; riding: boolean }) => {
    const text = useTranslation(trainingAssistantText);
    const title = riding ? text.riding : text.training;
    return <Box>
        <Typography variant='subtitle1' component='h3'>{title}</Typography>
        {services.length === 0 ? <Typography color='text.secondary'>{riding ? text.noRiding : text.noTraining}</Typography> : (
            <TableContainer>
                <Table size='small' aria-label={title} sx={scrollTableSx}>
                    <TableHead><TableRow>{Object.values(text.columns).map(column => <TableCell key={column}>{column}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{services.map(row => <TrainerServiceRow key={JSON.stringify([row.name, row.rank ?? null])} row={row} text={text} />)}</TableBody>
                </Table>
            </TableContainer>
        )}
    </Box>;
};

export const TrainingAssistantPanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(trainingAssistantText);
    const { fill, locale } = useMessageFormat();
    const [result] = TrainingAssistantForCharacter.use({ workspaceId, characterId });
    const [data] = result.data;
    const workspace = new URLSearchParams({ workspace: workspaceId.toString() });
    return <Panel title={text.title}>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data} emptyMessage={text.noCharacter}>
            {data && <Stack spacing={2}>
                {data.isDemo && <Chip sx={{ alignSelf: 'start' }} variant='outlined' label={text.demo} />}
                <Typography variant='body2' color='text.secondary'>{text.observedOnly}</Typography>
                <TrainingBudgetLine budget={data.budget} />
                <Typography variant='body2'>{fill(text.summary, {
                    total: data.trainingCostCopper == null ? text.unknown : formatCopper(data.trainingCostCopper, locale),
                    level: data.level ?? text.unknown, coverage: coverage(data.trainingCovered, text), next: data.nextTrainingLevel ?? text.unknown,
                })}</Typography>
                <TrainerServices services={data.services.filter(row => !row.isRiding)} riding={false} />
                <TrainerServices services={data.services.filter(row => row.isRiding)} riding />
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2 }}>
                    <Link component={RouterLink} to={`/goals?${workspace}#${committedGoldAnchor}`}>{text.goals}</Link>
                    <Link component={RouterLink} to={`/agenda?${workspace}`}>{text.agenda}</Link>
                </Box>
            </Stack>}
        </QueryState>
    </Panel>;
};
