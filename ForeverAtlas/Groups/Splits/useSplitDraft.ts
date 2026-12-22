import { useState } from 'react';
import { settleSplitDraft, type SplitDraft } from './splitDraft';

export const useSplitDraft = <T>(stored: T, equal: (left: T, right: T) => boolean = Object.is) => {
    const [draft, setDraft] = useState<SplitDraft<T>>();
    const outstanding = settleSplitDraft(draft, stored, equal);
    if (outstanding !== draft) setDraft(outstanding);
    return {
        value: outstanding?.value ?? stored,
        edit: (value: T) => setDraft({ value }),
        // `stored` is the value shown when the save started, since the caller holds this render's closure.
        saved: (submitted: T) => setDraft(current => current && Object.is(current.value, draft?.value)
            ? { ...current, submission: { value: submitted, storedBefore: stored } } : current),
    };
};
