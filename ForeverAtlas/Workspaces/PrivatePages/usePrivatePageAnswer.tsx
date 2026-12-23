import { useState } from 'react';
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

/** These one-shot reads do not retry by themselves, so every failure offers one. */
export const PrivatePageQueryState = ({ rereadFailed, retry, ...props }: QueryStateProps & { rereadFailed: boolean; retry: () => Promise<unknown> }) => {
    const { query } = useTranslation(designText);
    const failed = rereadFailed || (props.isAuthorized && !props.isSuccess && !props.isPerforming);
    return <>
        {rereadFailed && <Message severity='error'>{query.failure}</Message>}
        <QueryState {...props} isPerforming={!rereadFailed && props.isPerforming} />
        {failed && <div><Button type='button' variant='outline' onClick={() => void retry()}>{query.retry}</Button></div>}
    </>;
};
