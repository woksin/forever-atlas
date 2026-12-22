type AnswerStatus = { isAuthorized: boolean; isReady: boolean; isSuccess: boolean; isPerforming: boolean };

export type KeptAnswer<T> = { key: string; answer: T };

export const privatePageAnswer = <T extends AnswerStatus>(key: string, current: T, previous?: KeptAnswer<T>) => {
    const ready = current.isReady && current.isAuthorized;
    const sameRequest = ready && previous?.key === key ? previous : undefined;
    // A ready cached success can already be shown while Arc requests a newer answer.
    const remember = ready && current.isSuccess && (!current.isPerforming || !sameRequest);
    const kept = remember && sameRequest?.answer !== current ? { key, answer: current } : sameRequest;
    const fallback = current.isSuccess ? undefined : sameRequest;
    return { kept, answer: fallback?.answer ?? current, rereadFailed: !!fallback && !current.isPerforming };
};
