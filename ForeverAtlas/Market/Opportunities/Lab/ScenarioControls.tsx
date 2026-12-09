// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Checkbox, Surface } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { AcquisitionStrategy } from '../AcquisitionStrategy';
import { ScenarioPreset } from './Lab';
import { labText } from './labText';
import '../opportunities.css';

const horizons = [2, 6, 24, 72, 168];

type Fields = Pick<ScenarioPreset, 'amount' | 'cashCapCopper' | 'targetCopper' | 'fallbackCopper' | 'feeBasisPoints' |
    'lostFeesCopper' | 'openDepositCopper' | 'baseTargetUnits' | 'optimisticTargetUnits'>;

export type ScenarioDraft = Record<keyof Fields, string> & Pick<ScenarioPreset, 'strategy' | 'horizonHours'> & {
    liquidateFallback: boolean;
    replayExpired: boolean;
};

export const initialDraft = (preset: ScenarioPreset): ScenarioDraft => ({
    strategy: preset.strategy,
    amount: String(preset.amount),
    horizonHours: preset.horizonHours,
    cashCapCopper: preset.cashCapCopper,
    targetCopper: preset.targetCopper,
    fallbackCopper: preset.fallbackCopper,
    feeBasisPoints: String(preset.feeBasisPoints),
    lostFeesCopper: preset.lostFeesCopper,
    openDepositCopper: preset.openDepositCopper,
    baseTargetUnits: String(preset.baseTargetUnits),
    optimisticTargetUnits: String(preset.optimisticTargetUnits),
    liquidateFallback: false,
    replayExpired: false,
});

export const ScenarioControls = ({ draft, onChange }: { draft: ScenarioDraft; onChange: (draft: ScenarioDraft) => void }) => {
    const text = useTranslation(labText);
    const prefix = draft.strategy === AcquisitionStrategy.priceGapScenario;
    const fields: readonly [keyof Fields, string][] = [
        ['amount', prefix ? text.tiers : text.requested], ['cashCapCopper', text.cap], ['targetCopper', text.target],
        ['fallbackCopper', text.fallback], ['feeBasisPoints', text.fee], ['lostFeesCopper', text.lost],
        ['openDepositCopper', text.open], ['baseTargetUnits', text.baseSold], ['optimisticTargetUnits', text.optimisticSold],
    ];

    const strategies = [
        { value: AcquisitionStrategy.priceGapScenario, label: text.prefix },
        { value: AcquisitionStrategy.fixedQuantity, label: text.fixed },
    ];
    const horizonOptions = horizons.map(hours => ({ value: hours, label: String(hours) }));

    return <Surface as='section' className='opportunities-card'>
        <div className='opportunities-stack opportunities-stack--loose'>
            <h2 className='opportunities-heading opportunities-heading--3'>{text.controls}</h2>
            <p className='opportunities-text opportunities-muted'>{text.controlsNote}</p>
            <div className='opportunities-controls'>
                <LabeledDropdown label={text.strategy} value={draft.strategy} options={strategies}
                    onChange={value => onChange({ ...draft, strategy: Number(value) === AcquisitionStrategy.fixedQuantity
                        ? AcquisitionStrategy.fixedQuantity : AcquisitionStrategy.priceGapScenario })} />
                <LabeledDropdown label={text.horizon} value={draft.horizonHours} options={horizonOptions}
                    onChange={value => onChange({ ...draft, horizonHours: Number(value) })} />
                {fields.map(([field, label]) => <LabeledTextInput key={field} label={label} value={draft[field]}
                    inputMode='numeric' maxLength={16} onChange={value => onChange({ ...draft, [field]: value })} />)}
            </div>
            <div className='opportunities-row'>
                <Checkbox label={text.liquidate} checked={draft.liquidateFallback}
                    onChange={checked => onChange({ ...draft, liquidateFallback: checked })} />
                <Checkbox label={text.expired} checked={draft.replayExpired}
                    onChange={checked => onChange({ ...draft, replayExpired: checked })} />
            </div>
        </div>
    </Surface>;
};
