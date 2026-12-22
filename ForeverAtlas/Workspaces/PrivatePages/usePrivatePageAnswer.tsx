import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { QueryResultWithState } from '@cratis/arc/queries';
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

export const PrivatePageQueryState = ({ rereadFailed, ...props }: QueryStateProps & { rereadFailed: boolean }) => {
    const { query } = useTranslation(designText);
    return <>
        {rereadFailed && <Message severity='error'>{query.failure}</Message>}
        <QueryState {...props} isPerforming={!rereadFailed && props.isPerforming} />
    </>;
};
