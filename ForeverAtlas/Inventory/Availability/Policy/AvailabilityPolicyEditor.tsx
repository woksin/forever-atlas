// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Switch } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { SetAvailabilityPolicy } from './Policy';
import { PolicyInWorkspace } from '../Listing/Listing';
import { AvailabilityPolicyEditorViewModel } from './AvailabilityPolicyEditorViewModel';
import { inventoryText } from '../../inventoryText';
import '../../inventory.css';

/** The defaults of a workspace that never chose: mail counts, unsold listings do not (ADR 0027). */
export const defaultAvailabilityPolicy = { countMailAttachments: true, countUnsoldListings: false };

export interface AvailabilityPolicyEditorProps {
    workspaceId: Guid;
}

/**
 * Chooses which non-bag stock the workspace counts as available. The choice is stored per workspace and read by
 * Inventory totals, transfers, Workshop, the shopping list and Today, so they always agree. Closed by default;
 * the summary says when the saved choice differs from the default, so a rule in effect is never hidden.
 */
export const AvailabilityPolicyEditor = withViewModel<AvailabilityPolicyEditorViewModel, AvailabilityPolicyEditorProps>(AvailabilityPolicyEditorViewModel, ({ viewModel: editor, props: { workspaceId } }) => {
    const { policy: text } = useTranslation(inventoryText);
    const [policies] = PolicyInWorkspace.use({ workspaceId });
    const [command] = SetAvailabilityPolicy.use();
    const current = policies.data[0] ?? defaultAvailabilityPolicy;

    const isCustom = current.countMailAttachments !== defaultAvailabilityPolicy.countMailAttachments
        || current.countUnsoldListings !== defaultAvailabilityPolicy.countUnsoldListings;

    const save = (countMailAttachments: boolean, countUnsoldListings: boolean) =>
        editor.save(command, workspaceId, countMailAttachments, countUnsoldListings, text.saveFailed);

    return (
        <details className='inventory-disclosure'>
            <summary className='inventory-disclosure__summary'>
                <span className='inventory-subtitle'>{text.title}</span>
                {isCustom && <span className='inventory-secondary'> · {text.customInUse}</span>}
            </summary>
            <div className='inventory-disclosure__body inventory-stack inventory-stack--tight'>
                <Switch label={text.mailLabel} checked={current.countMailAttachments} disabled={editor.busy}
                    onChange={checked => save(checked, current.countUnsoldListings)} />
                <span className='inventory-caption'>
                    {text.mailHelp}
                </span>
                <Switch label={text.listingsLabel} checked={current.countUnsoldListings} disabled={editor.busy}
                    onChange={checked => save(current.countMailAttachments, checked)} />
                <span className='inventory-caption'>
                    {text.listingsHelp}
                </span>
                {editor.errors.map(error => <Message key={error} severity='error' text={error} />)}
            </div>
        </details>
    );
});
