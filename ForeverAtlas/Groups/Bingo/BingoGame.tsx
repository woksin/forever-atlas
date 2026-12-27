// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Button, TextArea } from '@cratis/components/Common';
import { FormAction, FormRow } from '../../Design/FormRow';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { fillTemplate } from '../../Localization/fillTemplate';
import { normalizeEntry } from '../repeatableShuffle';
import { BingoCardGrid } from './BingoCardGrid';
import { buildCard, completedLines, formatCard, freeCell } from './bingoCard';
import { changeBingo, readBingo, toggleTick, writeBingo, type BingoState } from './bingoStorage';
import { bingoSquares, bingoText, builtInTexts } from './bingoText';
import { OwnSquaresSection } from './OwnSquaresSection';
import { parseOwnSquares, squareList } from './ownSquares';

/** One game in one workspace, kept in this browser. Remount it to read another workspace. */
export const BingoGame = ({ storageId }: { storageId: string }) => {
    const text = useTranslation(bingoText);
    const texts = useTranslation(bingoSquares);
    const [confirm] = useConfirmationDialog();
    const [state, setState] = useState(() => readBingo(storageId));
    const [word, setWord] = useState(state.word);
    const [name, setName] = useState(state.name);
    const [submitted, setSubmitted] = useState(false);
    const [announced, setAnnounced] = useState<number>();
    const [copied, setCopied] = useState<{ value: string; failed: boolean }>();

    const builtIn = Object.entries(texts).map(([id, squareText]) => ({ id, text: squareText }));
    const listOf = (value: BingoState) => squareList(builtIn, parseOwnSquares(value.own, builtInTexts).squares, value.onlyOwn);
    const own = parseOwnSquares(state.own, builtInTexts).squares;
    const card = buildCard(state.word, state.name, listOf(state));
    const made = !!normalizeEntry(state.word) && !!normalizeEntry(state.name);
    const cells = made && card.kind === 'card' ? card.cells : undefined;
    const tickedCells = (value: BingoState) =>
        new Set((cells ?? []).flatMap((square, cell) => square && value.ticked.includes(square.id) ? [cell] : []));
    const ticked = tickedCells(state);

    const keep = (next: BingoState) => {
        setState(next);
        writeBingo(storageId, next);
        setCopied(undefined);
    };

    const change = (changes: Parameters<typeof changeBingo>[1]) => {
        keep(changeBingo(state, changes, listOf));
        setAnnounced(undefined);
    };

    const make = (event: FormEvent) => {
        event.preventDefault();
        setSubmitted(true);
        if (normalizeEntry(word) && normalizeEntry(name)) change({ word, name });
    };

    const toggle = (id: string) => {
        const next = toggleTick(state, id);
        const before = completedLines(ticked);
        const after = completedLines(tickedCells(next));
        // The status speaks only for a new line, and falls silent when one is undone.
        if (after.some(line => !before.includes(line))) setAnnounced(after.length);
        else if (after.length < before.length) setAnnounced(undefined);
        keep(next);
    };

    const clear = async () => {
        if (await confirm(text.clearTitle, text.clearBody, DialogButtons.YesNo) !== DialogResult.Yes) return;
        keep({ ...state, ticked: [] });
        setAnnounced(undefined);
    };

    const copy = async (value: string) => {
        try {
            await navigator.clipboard.writeText(value);
            setCopied({ value, failed: false });
        } catch {
            setCopied({ value, failed: true });
        }
    };

    const copyCard = () => cells && card.kind === 'card' && copy(formatCard(
        fillTemplate(text.copyHeading, { word: state.word.trim(), name: state.name.trim(), code: card.code }),
        cells.map((square, cell) => ({ text: square?.text ?? text.free, ticked: cell === freeCell || ticked.has(cell) }))));

    return (
        <>
            <form onSubmit={make} noValidate>
                <FormRow>
                    <LabeledTextInput label={text.word} value={word} onChange={setWord} maxLength={40} required autoComplete='off'
                        error={submitted && !normalizeEntry(word) ? text.wordMissing : undefined} />
                    <LabeledTextInput label={text.name} value={name} onChange={setName} maxLength={40} required autoComplete='off'
                        error={submitted && !normalizeEntry(name) ? text.nameMissing : undefined} />
                    <FormAction><Button type='submit'>{text.make}</Button></FormAction>
                </FormRow>
            </form>
            {card.kind === 'tooFew' && <p className='bingo-text' role='alert'>{fillTemplate(text.tooFew, { missing: card.missing })}</p>}
            {cells && card.kind === 'card' && (
                <>
                    <p className='bingo-text'>{fillTemplate(text.listCode, { code: card.code })}</p>
                    <BingoCardGrid cells={cells} ticked={ticked} onToggle={toggle} />
                </>
            )}
            <p className='bingo-status' role='status' aria-live='polite'>
                {announced && (announced === 1 ? text.oneLine : fillTemplate(text.manyLines, { count: announced }))}
            </p>
            <div className='bingo-actions'>
                {cells && <Button variant='outline' className='bingo-action' onClick={copyCard}>{text.copyCard}</Button>}
                {own.length > 0 && <Button variant='outline' className='bingo-action'
                    onClick={() => copy(own.map(square => square.text).join('\n'))}>{text.copyList}</Button>}
                {cells && <Button variant='outline' className='bingo-action' disabled={ticked.size === 0} onClick={clear}>{text.clear}</Button>}
            </div>
            <p className='bingo-text' role='status'>{copied && (copied.failed ? text.copyFailed : text.copied)}</p>
            {copied?.failed && <TextArea aria-label={text.copyFailed} value={copied.value} readOnly rows={8} />}
            <OwnSquaresSection own={state.own} onlyOwn={state.onlyOwn} onUse={(pasted, onlyOwn) => change({ own: pasted, onlyOwn })} />
        </>
    );
};
