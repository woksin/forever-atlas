// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useEffectEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Autocomplete, TextField } from '@mui/material';
import { useDebounced } from '../../../Design/useDebounced';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { itemPasteText } from './itemPasteText';
import { ResolvePastedItem } from './Resolving';

export interface ItemSelection {
    itemId: number;
    name: string;
}

export interface ItemPasteValue {
    text: string;
    item?: ItemSelection;
    kind?: string;
}

interface ItemPasteInputProps {
    workspaceId: Guid;
    value: ItemPasteValue;
    onChange: (value: ItemPasteValue) => void;
    options?: readonly ItemSelection[];
    label?: string;
    disabled?: boolean;
}

/** Only a catalog match or an explicit selection has an item value. Failed pastes keep the original text. */
export const ItemPasteInput = ({ workspaceId, value, onChange, options = [], label, disabled }: ItemPasteInputProps) => {
    const text = useTranslation(itemPasteText);
    const format = useMessageFormat();
    const term = value.text.trim();
    const debounced = useDebounced(term, 250);
    const tooLong = term.length > 512;
    const shouldCheck = !!term && !value.item && !tooLong && !disabled;
    const checking = shouldCheck && term === debounced;
    const [result] = ResolvePastedItem.when(checking).use(checking ? { workspaceId, pastedItem: debounced } : undefined);
    const answer = result.data;
    const resolution = checking && !result.isPerforming && result.isSuccess && result.isAuthorized &&
        answer?.term === term && answer.workspaceId?.toString() === workspaceId.toString() ? answer : undefined;
    const acceptMatch = useEffectEvent((item: ItemSelection, kind: string) => onChange({ text: value.text, item, kind }));

    useEffect(() => {
        if (resolution?.status === 'resolved' && resolution.itemId != null && resolution.name)
            acceptMatch({ itemId: resolution.itemId, name: resolution.name }, resolution.kind);
    }, [resolution]);

    const itemLabel = (item: ItemSelection) => item.name ? format.fill(text.item, { name: item.name, id: item.itemId }) : format.fill(text.idOnly, { id: item.itemId });
    const kindLabel = (kind?: string) => kind === 'link' || kind === 'itemstring' || kind === 'id' || kind === 'name' ? text.kind[kind] : text.label;
    const failed = checking && !result.isPerforming && (!result.isSuccess || !result.isAuthorized || resolution?.status === 'unavailable');
    let message = text.hint;
    if (value.item) {
        message = value.kind
            ? format.fill(text.understood, { kind: kindLabel(value.kind), name: value.item.name, id: value.item.itemId })
            : itemLabel(value.item);
    } else if (tooLong || resolution?.status === 'invalid') message = text.invalid;
    else if (failed) message = text.failed;
    else if (shouldCheck && !resolution) message = text.pending;
    else if (resolution?.status === 'ambiguous') message = text.ambiguous;
    else if (resolution?.status === 'unknown') message = resolution.itemId != null
        ? format.fill(text.unknownId, { kind: kindLabel(resolution.kind), id: resolution.itemId }) : text.unknownName;

    // The free-form input must not clear an unresolved paste on blur or turn it into a selected option.
    return <Autocomplete freeSolo fullWidth size='small' options={options} value={value.item ?? null} inputValue={value.text}
        disabled={disabled} forcePopupIcon={options.length > 0} clearOnBlur={false} getOptionLabel={item => typeof item === 'string' ? item : itemLabel(item)}
        isOptionEqualToValue={(option, selected) => option.itemId === selected?.itemId}
        onInputChange={(_, input, reason) => { if (reason === 'input' || reason === 'clear') onChange({ text: input }); }}
        onChange={(_, item) => { if (item && typeof item !== 'string') onChange({ text: itemLabel(item), item }); }}
        renderInput={params => <TextField {...params} label={label ?? text.label} helperText={message}
            error={tooLong || failed || resolution?.status === 'invalid' || resolution?.status === 'unknown' || resolution?.status === 'ambiguous'}
            slotProps={{ ...params.slotProps, formHelperText: { 'aria-live': 'polite' } }} />} />;
};
