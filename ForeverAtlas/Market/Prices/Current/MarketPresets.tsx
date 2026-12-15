// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button } from '@cratis/components/Common';
import { SavedViewNameForm } from '../../../Layout/SavedViews/SavedViewNameForm';
import { SavedViewPath } from '../../../Layout/SavedViews/SavedViewPath';
import { useSavedViews } from '../../../Layout/SavedViews/SavedViewsProvider';
import { TableId } from '../../../Layout/TablePreferences/TableId';
import type { TablePreferences } from '../../../Layout/TablePreferences/TablePreferences';
import { tablePreferenceSnapshot } from '../../../Layout/TablePreferences/tablePreferenceStorage';
import { usePricesLabels } from '../usePricesLabels';
import { canSaveAsView, filteredPresetRows, type MarketPreset, marketPresets } from './marketPresets';

export interface MarketPresetsProps {
    marketKey: string;
    active?: MarketPreset;
    preferences: TablePreferences;
    onChange: (preset: MarketPreset | undefined) => void;
}

/** Shipped presets beside the saved views. Choosing one again, or clearing it, returns to the screener as it was. */
export const MarketPresets = ({ marketKey, active, preferences, onChange }: MarketPresetsProps) => {
    const { text, format } = usePricesLabels();
    const { workspaceId, create } = useSavedViews();
    const [copying, setCopying] = useState(false);
    const labels = text.screener.presets;
    const copy = (preset: MarketPreset, name: string) => create(name, SavedViewPath.Market, new URLSearchParams({ market: marketKey }).toString(),
        tablePreferenceSnapshot(TableId.MarketScreener, { ...preferences, sortBy: preset.sortBy, direction: preset.direction }));

    return (
        <div className='prices-screener__presets' role='group' aria-label={labels.label}>
            {marketPresets.map(preset => (
                <Button key={preset.id} size='small' variant={active?.id === preset.id ? 'solid' : 'outline'} aria-pressed={active?.id === preset.id}
                    title={format.fill(labels.rule, { rule: labels[preset.id].rule })} label={labels[preset.id].name}
                    onClick={() => { setCopying(false); onChange(active?.id === preset.id ? undefined : preset); }} />
            ))}
            {active && (
                <div className='prices-screener__preset-rule'>
                    <p className='prices-muted-caption'>
                        {format.fill(labels.rule, { rule: labels[active.id].rule })}
                        {active.keep && ` ${format.fill(labels.filteredNote, { count: filteredPresetRows })}`}
                    </p>
                    <Button size='small' variant='ghost' label={labels.clear} onClick={() => { setCopying(false); onChange(undefined); }} />
                    {workspaceId && canSaveAsView(active) && !copying && <Button size='small' variant='ghost' label={labels.saveAsView} onClick={() => setCopying(true)} />}
                    {copying && <SavedViewNameForm initialName={labels[active.id].name} onSave={name => copy(active, name)} onClose={() => setCopying(false)} />}
                </div>
            )}
        </div>
    );
};
