// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import { Fragment, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { MailRoutingRulesInWorkspace } from './Listing';
import { RemoveMailRoutingRule } from '../Removing/Removing';
import { EditMailRoutingRuleForm } from '../Updating/EditMailRoutingRuleForm';
import { MailRoutingMatch } from '../MailRoutingMatch';
import { SavedPlansInWorkspace } from '../../../Workshop/Production/Listing/Listing';
import { type ItemNames, itemName } from '../../ItemCatalog/Listing/ItemLabel';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { inventoryText } from '../../inventoryText';
import { scrollTableSx } from '../../../Design/responsive';

type Rule = ReturnType<typeof MailRoutingRulesInWorkspace.use>[0]['data'][number];

const shownItems = 8;

export interface MailRoutingRulesProps {
    workspaceId: Guid;
    characters: CharacterNames;
    names: ItemNames;
    /** Problems the mail plan found, by rule id. */
    problems: ReadonlyMap<string, string>;
}

/** The workspace's routing rules in the order they are applied: highest priority first, then oldest. */
export const MailRoutingRules = ({ workspaceId, characters, names, problems }: MailRoutingRulesProps) => {
    const { mail: { rules: text } } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [rules] = MailRoutingRulesInWorkspace.use({ workspaceId });
    const [plans] = SavedPlansInWorkspace.use({ workspaceId });
    const [remove] = RemoveMailRoutingRule.use();
    const runner = useCommandRunner();
    const [editingId, setEditingId] = useState<string>();

    const ordered = [...rules.data].sort((a, b) =>
        b.priority - a.priority || new Date(a.definedAt).getTime() - new Date(b.definedAt).getTime() || a.id.toString().localeCompare(b.id.toString()));

    const matches = (rule: Rule) => {
        if (rule.match === MailRoutingMatch.savedPlanInputs) {
            const plan = plans.data.find(saved => saved.id.toString() === rule.planId?.toString());
            return plan ? format.fill(text.planReagents, { plan: plan.name }) : text.planMissing;
        }
        const shown = rule.itemIds.slice(0, shownItems).map(itemId => itemName(itemId, names)).join(', ');
        return rule.itemIds.length > shownItems ? format.fill(text.moreItems, { items: shown, count: rule.itemIds.length - shownItems }) : shown;
    };

    const removeRule = (rule: Rule) => runner.run(() => {
        remove.ruleId = rule.id;
        return remove.execute();
    }, text.removeFailed);

    const summary = ordered.map(rule => {
        const problem = problems.get(rule.id.toString());
        return `${rule.priority}. ${rule.name ? `${rule.name}: ` : ''}${matches(rule)} → ${characters.nameOf(rule.destinationId)} · ${text.headings.keep}: ${rule.keepOnSource.toLocaleString(format.locale ?? 'en-US')}${problem ? ` · ${problem}` : ''}`;
    }).join('\n');

    return (
        <QueryState isPerforming={rules.isPerforming} hasData={rules.hasData} isAuthorized={rules.isAuthorized} isSuccess={rules.isSuccess}>
            {ordered.length === 0
                ? <Typography color='text.secondary'>{text.empty}</Typography>
                : (
                    <TableContainer>
                        <Table size='small' aria-label={text.aria} sx={scrollTableSx}>
                            <TableHead>
                                <TableRow>
                                    <TableCell>{text.headings.priority}</TableCell>
                                    <TableCell>{text.headings.matches}</TableCell>
                                    <TableCell>{text.headings.mailTo}</TableCell>
                                    <TableCell align='right'>{text.headings.keep}</TableCell>
                                    <TableCell />
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {ordered.map(rule => {
                                    const problem = problems.get(rule.id.toString());
                                    const id = rule.id.toString();
                                    return (
                                        <Fragment key={id}>
                                        <TableRow>
                                            <TableCell>{rule.priority}</TableCell>
                                            <TableCell>
                                                {rule.name && <Typography variant='body2' sx={{ fontWeight: 600 }}>{rule.name}</Typography>}
                                                <Typography variant='body2'>{matches(rule)}</Typography>
                                                {problem && <Typography variant='body2' color='warning.main'>{problem}</Typography>}
                                            </TableCell>
                                            <TableCell>{characters.nameOf(rule.destinationId)}</TableCell>
                                            <TableCell align='right'>{rule.keepOnSource.toLocaleString(format.locale ?? 'en-US')}</TableCell>
                                            <TableCell align='right' sx={{ whiteSpace: 'nowrap' }}>
                                                <Button size='small' color='inherit' disabled={runner.busy || editingId === id} onClick={() => setEditingId(id)}
                                                    aria-label={format.fill(text.editAria, { label: rule.name || matches(rule) })}>{text.edit}</Button>
                                                <Button size='small' color='inherit' disabled={runner.busy} onClick={() => removeRule(rule)}
                                                    aria-label={format.fill(text.removeAria, { label: rule.name || matches(rule) })}>{text.remove}</Button>
                                            </TableCell>
                                        </TableRow>
                                        {editingId === id && (
                                            <TableRow>
                                                <TableCell colSpan={5}>
                                                    <EditMailRoutingRuleForm workspaceId={workspaceId} ruleId={rule.id} characters={characters}
                                                        onClose={() => setEditingId(undefined)}
                                                        rule={{
                                                            name: rule.name, match: rule.match, itemIds: rule.itemIds, planId: rule.planId?.toString(),
                                                            destinationId: rule.destinationId.toString(), keepOnSource: rule.keepOnSource, priority: rule.priority,
                                                        }} />
                                                </TableCell>
                                            </TableRow>
                                        )}
                                        </Fragment>
                                    );
                                })}
                            </TableBody>
                        </Table>
                    </TableContainer>
                )}
            {ordered.length > 0 && <PrintActions audience={ExportAudience.Private} text={summary} />}
            {ordered.length > 0 && (
                <Box>
                    <Typography variant='caption' color='text.secondary'>
                        {text.note}
                    </Typography>
                </Box>
            )}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </QueryState>
    );
};
