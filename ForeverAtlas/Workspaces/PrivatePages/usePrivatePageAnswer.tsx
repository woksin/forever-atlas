import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { designText } from '../../Design/designText';
import { QueryState, type QueryStateProps } from '../../Design/QueryState';
import { privatePageAnswer, type KeptAnswer } from './privatePageAnswer';

/** Arc keys the current result by arguments; retain at most one successful answer for those same arguments. */
export const usePrivatePageAnswer = <T,>(current: QueryResultWithState<T>, ...args: readonly (string | number)[]) => {
    const [previous, setPrevious] = useState<KeptAnswer<QueryResultWithState<T>>>();
    const { kept, answer, rereadFailed } = privatePageAnswer(JSON.stringify(args), current, previous);
    if (kept !== previous) setPrevious(kept);
    return { answer, rereadFailed };
};

/** The first workspace made after the server starts can be refused for some seconds while its read model gets ready. */
const firstReadRetryDelays = [1000, 2000, 4000, 8000];

/** Repeats a failed first read a few times; true while another attempt is coming or running. */
const useFirstReadRetry = (failed: boolean, answered: boolean, retry: () => Promise<unknown>) => {
    const [attempt, setAttempt] = useState(0);
    const latestRetry = useRef(retry);
    useEffect(() => { latestRetry.current = retry; });
    if (answered && attempt > 0) setAttempt(0);
    const delay = failed ? firstReadRetryDelays[attempt] : undefined;
    useEffect(() => {
        if (delay === undefined) return;
        let stopped = false;
        // Arc keeps the failed result while a refresh runs, and a new refresh replaces one still running: wait for each to end.
        const timer = setTimeout(() => void latestRetry.current().catch(() => undefined).then(() => {
            if (!stopped) setAttempt(count => count + 1);
        }), delay);
        return () => { stopped = true; clearTimeout(timer); };
    }, [delay]);
    return delay !== undefined;
};

/** These one-shot reads are not live. A failed first read is repeated briefly; every failure that remains offers a retry. */
export const PrivatePageQueryState = ({ rereadFailed, retry, ...props }: QueryStateProps & { rereadFailed: boolean; retry: () => Promise<unknown> }) => {
    const { query } = useTranslation(designText);
    const firstReadFailed = !rereadFailed && props.isAuthorized && !props.isSuccess && !props.isPerforming;
    const retrying = useFirstReadRetry(firstReadFailed, props.isSuccess && !props.isPerforming, retry);
    const failed = rereadFailed || (firstReadFailed && !retrying);
    return <>
        {rereadFailed && <Message severity='error'>{query.failure}</Message>}
        <QueryState {...props} isReady={props.isReady && !retrying} isPerforming={retrying || (!rereadFailed && props.isPerforming)} />
        {failed && <div><Button type='button' variant='outline' onClick={() => void retry()}>{query.retry}</Button></div>}
    </>;
};
