import { useState } from 'react';
import { settleSplitDraft, type SplitDraft } from './splitDraft';

export const useSplitDraft = <T>(stored: T, equal: (left: T, right: T) => boolean = Object.is) => {
    const [draft, setDraft] = useState<SplitDraft<T>>();
    const outstanding = settleSplitDraft(draft, stored, equal);
    if (outstanding !== draft) setDraft(outstanding);
    return {
        value: outstanding?.value ?? stored,
        edit: (value: T) => setDraft({ value }),
        saved: (submitted: T) => setDraft(current => current && Object.is(current.value, draft?.value) ? { ...current, submitted } : current),
    };
};
