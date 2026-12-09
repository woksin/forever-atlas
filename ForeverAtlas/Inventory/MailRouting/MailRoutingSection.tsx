// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { DefineMailRoutingRuleForm } from './Defining/DefineMailRoutingRuleForm';
import { MailDownload } from './Export/MailDownload';
import { MailRoutingRules } from './Listing/MailRoutingRules';
import { MailPlanForWorkspace } from './Planning/Planning';
import { MailPlanView } from './Planning/MailPlanView';
import type { ItemNames } from '../ItemCatalog/Listing/ItemLabel';
import { Panel } from '../../Design/Planning';
import { inventoryText } from '../inventoryText';
import { QueryState } from '../../Design/QueryState';
import type { CharacterNames } from '../../Farming/useCharacterNames';

/** Routing rules and the mail plan they produce for the workspace. */
export const MailRoutingSection = ({ workspaceId, characters, names }: { workspaceId: Guid; characters: CharacterNames; names: ItemNames }) => {
    const { mail: text } = useTranslation(inventoryText);
    const [result] = MailPlanForWorkspace.use({ workspaceId });
    const plan = result.data[0];
    const problems = useMemo(
        () => new Map((plan?.ruleProblems ?? []).map(problem => [problem.ruleId.toString(), problem.problem])),
        [plan]);
    // The observed item catalog comes first; the plan fills in names it lacks, which is every name in a demo workspace.
    const shownNames = useMemo(() => {
        const merged = new Map<number, { name: string; quality?: number | null }>(names);
        for (const entry of plan?.itemNames ?? []) {
            if (!merged.has(entry.itemId)) merged.set(entry.itemId, { name: entry.name });
        }
        return merged as ItemNames;
    }, [names, plan]);
    return (
        <>
            <Panel title={text.rulesTitle}>
                <MailRoutingRules workspaceId={workspaceId} characters={characters} names={shownNames} problems={problems} />
                <DefineMailRoutingRuleForm workspaceId={workspaceId} characters={characters} />
            </Panel>
            <Panel title={text.planTitle}>
                <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                    {plan && <MailPlanView plan={plan} names={shownNames} />}
                </QueryState>
            </Panel>
            <MailDownload key={workspaceId.toString()} workspaceId={workspaceId} />
        </>
    );
};
