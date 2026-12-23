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
    const [{ attempt, running }, setRetries] = useState({ attempt: 0, running: false });
    const latestRetry = useRef(retry);
    useEffect(() => { latestRetry.current = retry; });
    if (answered && !running && attempt > 0) setRetries({ attempt: 0, running: false });
    const delay = failed && !running ? firstReadRetryDelays[attempt] : undefined;
    useEffect(() => {
        if (delay === undefined) return;
        // A new refresh replaces one still running, so the next wait starts only when this read has ended.
        const timer = setTimeout(() => {
            setRetries({ attempt: attempt + 1, running: true });
            const ended = () => setRetries(current => ({ ...current, running: false }));
            void latestRetry.current().then(ended, ended);
        }, delay);
        return () => clearTimeout(timer);
    }, [attempt, delay]);
    return (running && !answered) || delay !== undefined;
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
