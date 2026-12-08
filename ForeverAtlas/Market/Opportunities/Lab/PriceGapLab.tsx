// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { QueryState } from '../../../Design/QueryState';
import { AcquisitionStrategy } from '../AcquisitionStrategy';
import { OpportunityStatus } from '../OpportunityStatus';
import { BookDepth } from './BookDepth';
import { EvaluateOpportunityScenario, EvaluateOpportunityScenarioParameters, ListOpportunityDemoBooks, OpportunityBookView } from './Lab';
import { initialDraft, ScenarioControls } from './ScenarioControls';
import { Evidence, ScenarioResult } from './ScenarioResult';
import { labText } from './labText';
import '../opportunities.css';

export const priceGapLabPath = '/market/opportunities/lab';

// Invalid fields still reach the typed server boundary (zero/negative sentinel for counts).
const integer = (draft: string) => /^\d{1,9}$/.test(draft) ? Number(draft) : -1;

const ScenarioQuery = ({ book, args }: { book: OpportunityBookView; args: EvaluateOpportunityScenarioParameters }) => {
    const [result] = EvaluateOpportunityScenario.use(args);
    const data = result.isReady && result.hasData ? result.data : undefined;
    return <>
        <QueryState {...result} hasData={result.hasData}>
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
            <Message severity='secondary' text={text.pending} />
            <Evidence book={book} />
        </>}
    </>;
};

export const PriceGapLab = () => {
    const text = useTranslation(labText);
    const [books] = ListOpportunityDemoBooks.use();
    const choices = books.isReady && books.hasData ? books.data.books : [];
    const [selection, setSelection] = useState('');
    const book = choices.find(choice => choice.sample === selection) ?? choices[0];

    return <section className='opportunities-stack opportunities-stack--loose'>
        <div className='opportunities-row'>
            <Link to='/market'>{text.back}</Link>
            <span className='opportunities-muted'>{text.opportunities}</span>
        </div>
        <h1 className='opportunities-heading opportunities-heading--1'>{text.title}</h1>
        <div role='alert'><Message severity='warn' text={text.synthetic} live={false} /></div>
        <QueryState {...books} hasData={books.hasData} isEmpty={books.hasData && books.data.status === OpportunityStatus.available && choices.length === 0}
            emptyMessage={text.noBooks}>
            {books.hasData && books.data.status === OpportunityStatus.blocked && <div role='alert'><Message severity='info' text={text.disabled} live={false} /></div>}
            {book && <>
                <LabeledDropdown label={text.book} value={book.sample} onChange={setSelection} width='min(420px, 100%)'
                    options={choices.map(choice => ({ value: choice.sample,
                        label: `${choice.executionMode === 'WholeLotOnly' ? text.lots : text.divisible} · ${choice.sample}` }))} />
                <BookLab key={book.sample} book={book} />
            </>}
        </QueryState>
    </section>;
};

/** Selectable only when the server makes the synthetic research source available. */
export const MarketOpportunitiesLink = () => {
    const text = useTranslation(labText);
    const [books] = ListOpportunityDemoBooks.use();
    if (!books.hasData || books.data.status !== OpportunityStatus.available) return null;
    return <Link to={priceGapLabPath}>{text.opportunities} · {text.title}</Link>;
};
