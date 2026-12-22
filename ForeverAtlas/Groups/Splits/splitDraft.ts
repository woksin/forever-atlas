export type SplitDraft<T> = { value: T; submission?: { value: T; storedBefore: T } };

/** A saved draft gives way once the read model moves on: to the submitted value, or to a newer change from elsewhere. */
export const settleSplitDraft = <T>(draft: SplitDraft<T> | undefined, stored: T, equal: (left: T, right: T) => boolean) =>
    draft?.submission && (equal(draft.submission.value, stored) || !equal(draft.submission.storedBefore, stored)) ? undefined : draft;
