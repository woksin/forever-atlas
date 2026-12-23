// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Surface } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ledgerText } from '../ledgerText';
import { formatInstant, formatSignedCopper } from '../../Farming/money';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import type { LedgerStatement } from '../Statement/Statement';
import '../Ledger.css';

type Props = {
    statement?: LedgerStatement | null;
    characterId?: string;
    characters: CharacterNames;
};

export const JournalatorEvidencePanel = ({ statement, characterId, characters }: Props) => {
    const { journalator: text } = useTranslation(ledgerText);
    const format = useMessageFormat();
    const rows = statement?.journalatorEvidence ?? [];
    const total = statement?.totalJournalatorEvidence ?? 0;
    const visible = characterId ? rows.filter(row => row.characterId.toString() === characterId) : rows;
    if (!visible.length) return null;

    return (
        <Surface as='section' className='ledger-panel ledger-panel--block' aria-labelledby='ledger-journalator-title'>
            <h2 id='ledger-journalator-title' className='ledger-heading'>{text.title}</h2>
            <p className='ledger-text ledger-text--secondary'>{text.notIncluded}</p>
            <div className='ledger-scroll'>
                <table className='ledger-table' aria-label={text.rowsAria}>
                    <thead>
                        <tr>
                            {text.headings.map(heading => <th scope='col' key={heading}>{heading}</th>)}
                        </tr>
                    </thead>
                    <tbody>
                        {visible.map(row => (
                            <tr key={row.key.toString()}>
                                <td>{formatInstant(row.at, undefined, format.locale)}</td>
                                <td>{characters.nameOf(row.characterId)}</td>
                                <td>{row.description}</td>
                                <td>{row.source}</td>
                                <td>{row.signedCopper != null ? formatSignedCopper(row.signedCopper, true, format.locale)
                                    : row.reportedDepositCopper != null ? format.fill(text.reportedDeposit, { amount: formatSignedCopper(row.reportedDepositCopper, false, format.locale) }) : '—'}</td>
                                <td>{row.isUnmatchedVendorOverlap ? text.unmatchedVendorOverlap : row.isVendorOverlap ? text.vendorOverlap : row.reason}</td>
                            </tr>
                        ))}
                    </tbody>
                </table>
            </div>
            {total > rows.length && <span className='ledger-caption ledger-caption--secondary'>{format.fill(text.showing, { shown: rows.length, total })}</span>}
        </Surface>
    );
};
