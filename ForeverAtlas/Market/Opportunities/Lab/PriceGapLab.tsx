// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { AcquisitionStrategy } from '../AcquisitionStrategy';
import { OpportunityStatus } from '../OpportunityStatus';
import { BookDepth } from './BookDepth';
import { EvaluateOpportunityScenario, EvaluateOpportunityScenarioParameters, ListOpportunityDemoBooks, OpportunityBookView } from './Lab';
import { initialDraft, ScenarioControls } from './ScenarioControls';
import { Evidence, ScenarioResult } from './ScenarioResult';
import { labText } from './labText';

export const priceGapLabPath = '/market/opportunities/lab';

// Invalid fields still reach the typed server boundary (zero/negative sentinel for counts).
const integer = (draft: string) => /^\d{1,9}$/.test(draft) ? Number(draft) : -1;

const ScenarioQuery = ({ book, args }: { book: OpportunityBookView; args: EvaluateOpportunityScenarioParameters }) => {
    const [result] = EvaluateOpportunityScenario.use(args);
    const data = result.hasData ? result.data : undefined;
    return <>
        <QueryState {...result}>
            {data && <ScenarioResult result={data} prefix={args.strategy === AcquisitionStrategy.priceGapScenario} />}
        </QueryState>
        <Evidence book={book} evaluation={data?.evidence} model={data?.assumptions?.modelVersion} />
    </>;
};

const BookLab = ({ book }: { book: OpportunityBookView }) => {
    const text = useTranslation(labText);
    const [draft, setDraft] = useState(() => initialDraft(book.preset));
    const [settled, setSettled] = useState(draft);
    useEffect(() => {
        const timer = setTimeout(() => setSettled(draft), 325);
        return () => clearTimeout(timer);
    }, [draft]);

    const args: EvaluateOpportunityScenarioParameters = {
        ...settled, marketKey: book.marketKey, itemId: book.itemId,
        amount: integer(settled.amount), feeBasisPoints: integer(settled.feeBasisPoints),
        baseTargetUnits: integer(settled.baseTargetUnits), optimisticTargetUnits: integer(settled.optimisticTargetUnits),
    };
    return <>
        <BookDepth book={book} />
        <ScenarioControls draft={draft} onChange={setDraft} />
        {draft === settled ? <ScenarioQuery book={book} args={args} /> : <>
            <Typography role='status' color='text.secondary'>{text.pending}</Typography>
            <Evidence book={book} />
        </>}
    </>;
};

export const PriceGapLab = () => {
    const text = useTranslation(labText);
    const [books] = ListOpportunityDemoBooks.use();
    const choices = books.hasData ? books.data.books : [];
    const [selection, setSelection] = useState('');
    const book = choices.find(choice => choice.sample === selection) ?? choices[0];

    return <Stack component='section' spacing={2} minWidth={0}>
        <Stack direction='row' spacing={1} alignItems='center'>
            <Button component={Link} to='/market'>{text.back}</Button>
            <Typography color='text.secondary'>{text.opportunities}</Typography>
        </Stack>
        <Typography variant='h1' component='h1'>{text.title}</Typography>
        <Alert severity='warning'>{text.synthetic}</Alert>
        <QueryState {...books} isEmpty={books.hasData && books.data.status === OpportunityStatus.available && choices.length === 0}
            emptyMessage={text.noBooks}>
            {books.hasData && books.data.status === OpportunityStatus.blocked && <Alert severity='info'>{text.disabled}</Alert>}
            {book && <>
                <TextField select label={text.book} size='small' value={book.sample} onChange={event => setSelection(event.target.value)}
                    sx={{ maxWidth: 420 }}>
                    {choices.map(choice => <MenuItem key={choice.sample} value={choice.sample}>
                        {choice.executionMode === 'WholeLotOnly' ? text.lots : text.divisible} · {choice.sample}
                    </MenuItem>)}
                </TextField>
                <BookLab key={book.sample} book={book} />
            </>}
        </QueryState>
    </Stack>;
};

/** Selectable only when the server makes the synthetic research source available. */
export const MarketOpportunitiesLink = () => {
    const text = useTranslation(labText);
    const [books] = ListOpportunityDemoBooks.use();
    if (!books.hasData || books.data.status !== OpportunityStatus.available) return null;
    return <Button component={Link} to={priceGapLabPath}>{text.opportunities} · {text.title}</Button>;
};
