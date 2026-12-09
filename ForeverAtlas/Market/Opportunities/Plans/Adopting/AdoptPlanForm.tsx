// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useState } from 'react';
import { LabeledTextInput } from '../../../../Design/LabeledTextInput';
import type { OpportunityCandidate } from '../../Candidates/Candidates';
import { opportunitiesText } from '../../opportunitiesText';
import { AdoptOpportunityPlan } from './Adopting';
import { AdoptPlanFormViewModel } from './AdoptPlanFormViewModel';
import '../../opportunities.css';

export const AdoptPlanForm = withViewModel<AdoptPlanFormViewModel, { row: OpportunityCandidate }>(AdoptPlanFormViewModel, ({ viewModel, props: { row } }) => {
    const { plans } = useTranslation(opportunitiesText);
    const [quantity, setQuantity] = useState('');
    const [budget, setBudget] = useState('');
    const [adopt] = AdoptOpportunityPlan.use();
    const locked = viewModel.locked;
    const invalid = !/^\d{0,7}$/.test(quantity) || Number(quantity) > 1_000_000 || !/^\d{0,13}$/.test(budget);

    return <div className='opportunities-stack'>
        {viewModel.error && <div role='alert'><Message severity='warn' text={viewModel.error} live={false} /></div>}
        <div className='opportunities-row opportunities-row--fields'>
            {row.itemNumber != null && <LabeledTextInput label={plans.quantity} value={quantity} disabled={locked}
                inputMode='numeric' onChange={setQuantity} />}
            <LabeledTextInput label={plans.budget} value={budget} disabled={locked}
                inputMode='numeric' onChange={setBudget} />
            <Button variant='outline' disabled={invalid || locked} onClick={() => void viewModel.adopt(adopt, row, quantity, budget, plans.failed)}>{plans.adopt}</Button>
        </div>
    </div>;
});
