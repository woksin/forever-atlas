export type SplitDraft<T> = { value: T; submitted?: T };

/** A draft follows the stored value only once a successful submission appears in the read model. */
export const settleSplitDraft = <T>(draft: SplitDraft<T> | undefined, stored: T, equal: (left: T, right: T) => boolean) =>
    draft?.submitted !== undefined && equal(draft.submitted, stored) ? undefined : draft;
