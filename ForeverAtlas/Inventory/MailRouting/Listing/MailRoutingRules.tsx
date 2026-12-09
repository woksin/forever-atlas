// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience } from '../../../Exporting/ExportNotice';
import { Fragment } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { MailRoutingRulesInWorkspace } from './Listing';
import { RemoveMailRoutingRule } from '../Removing/Removing';
import { EditMailRoutingRuleForm } from '../Updating/EditMailRoutingRuleForm';
import { MailRoutingMatch } from '../MailRoutingMatch';
import { SavedPlansInWorkspace } from '../../../Workshop/Production/Listing/Listing';
import { type ItemNames, itemName } from '../../ItemCatalog/Listing/ItemLabel';
import { PrintActions } from '../../../Design/PrintActions';
import { QueryState } from '../../../Design/QueryState';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MailRoutingRulesViewModel } from './MailRoutingRulesViewModel';
import { inventoryText } from '../../inventoryText';
import '../../inventory.css';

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
export const MailRoutingRules = withViewModel<MailRoutingRulesViewModel, MailRoutingRulesProps>(MailRoutingRulesViewModel, ({ viewModel: list, props: { workspaceId, characters, names, problems } }) => {
    const { mail: { rules: text } } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [rules] = MailRoutingRulesInWorkspace.use({ workspaceId });
    const [plans] = SavedPlansInWorkspace.use({ workspaceId });
    const [remove] = RemoveMailRoutingRule.use();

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

    const removeRule = (rule: Rule) => list.remove(remove, rule.id, text.removeFailed);

    const summary = ordered.map(rule => {
        const problem = problems.get(rule.id.toString());
        return `${rule.priority}. ${rule.name ? `${rule.name}: ` : ''}${matches(rule)} → ${characters.nameOf(rule.destinationId)} · ${text.headings.keep}: ${rule.keepOnSource.toLocaleString(format.locale ?? 'en-US')}${problem ? ` · ${problem}` : ''}`;
    }).join('\n');

    return (
        <QueryState isReady={rules.isReady} isPerforming={rules.isPerforming} hasData={rules.hasData} isAuthorized={rules.isAuthorized} isSuccess={rules.isSuccess}>
            {ordered.length === 0
                ? <p className='inventory-secondary'>{text.empty}</p>
                : (
                    <div className='inventory-scroll'>
                        <table className='inventory-table' aria-label={text.aria}>
                            <thead>
                                <tr>
                                    <th scope='col'>{text.headings.priority}</th>
                                    <th scope='col'>{text.headings.matches}</th>
                                    <th scope='col'>{text.headings.mailTo}</th>
                                    <th scope='col' className='inventory-table__end'>{text.headings.keep}</th>
                                    <td />
                                </tr>
                            </thead>
                            <tbody>
                                {ordered.map(rule => {
                                    const problem = problems.get(rule.id.toString());
                                    const id = rule.id.toString();
                                    return (
                                        <Fragment key={id}>
                                        <tr>
                                            <td>{rule.priority}</td>
                                            <td>
                                                {rule.name && <p className='inventory-body inventory-strong'>{rule.name}</p>}
                                                <p className='inventory-body'>{matches(rule)}</p>
                                                {problem && <p className='inventory-body inventory-warning'>{problem}</p>}
                                            </td>
                                            <td>{characters.nameOf(rule.destinationId)}</td>
                                            <td className='inventory-table__end'>{rule.keepOnSource.toLocaleString(format.locale ?? 'en-US')}</td>
                                            <td className='inventory-table__end inventory-table__nowrap'>
                                                <Button size='small' variant='ghost' disabled={list.busy || list.editingId === id} onClick={() => list.edit(id)}
                                                    aria-label={format.fill(text.editAria, { label: rule.name || matches(rule) })}>{text.edit}</Button>
                                                <Button size='small' variant='ghost' disabled={list.busy} onClick={() => removeRule(rule)}
                                                    aria-label={format.fill(text.removeAria, { label: rule.name || matches(rule) })}>{text.remove}</Button>
                                            </td>
                                        </tr>
                                        {list.editingId === id && (
                                            <tr>
                                                <td colSpan={5}>
                                                    <EditMailRoutingRuleForm workspaceId={workspaceId} ruleId={rule.id} characters={characters}
                                                        onClose={() => list.closeEditor()}
                                                        rule={{
                                                            name: rule.name, match: rule.match, itemIds: rule.itemIds, planId: rule.planId?.toString(),
                                                            destinationId: rule.destinationId.toString(), keepOnSource: rule.keepOnSource, priority: rule.priority,
                                                        }} />
                                                </td>
                                            </tr>
                                        )}
                                        </Fragment>
                                    );
                                })}
                            </tbody>
                        </table>
                    </div>
                )}
            {ordered.length > 0 && <PrintActions audience={ExportAudience.Private} text={summary} />}
            {ordered.length > 0 && (
                <div>
                    <span className='inventory-caption'>
                        {text.note}
                    </span>
                </div>
            )}
            {list.error && <Message severity='error' text={list.error} />}
        </QueryState>
    );
});
