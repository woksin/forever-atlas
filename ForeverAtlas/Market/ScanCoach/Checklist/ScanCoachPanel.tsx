// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { useState } from 'react';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FixtureChip } from '../../MarketChips';
import { ScanChecklistInMarket } from './Checklist';
import { ScanCoachItem } from './ScanCoachItem';
import { scanCoachText } from './scanCoachText';
import '../ScanCoachViews.css';

const cadenceOptions = [2, 6, 12, 24, 48, 72, 168, 336];

interface ScanCoachPanelProps {
    workspaceId: Guid;
    marketKey: string;
    cadenceHours: number;
    marketItemNames: ReadonlyMap<number, string>;
    onCadenceChange: (hours: number) => void;
}

export const ScanCoachPanel = ({ workspaceId, marketKey, cadenceHours, marketItemNames, onCadenceChange }: ScanCoachPanelProps) => {
    const text = useTranslation(scanCoachText);
    const format = useMessageFormat();
    const options = cadenceOptions.map(hours => ({ value: hours, label: format.fill(
        hours < 24 ? text.hours : hours === 24 ? text.day : text.days, { count: hours < 24 ? hours : hours / 24 },
    ) }));

    return <div className='scan-coach'>
        <h2 className='scan-coach__title'>{text.title}</h2>
        <p className='scan-coach__text scan-coach__muted'>{text.help}</p>
        <p className='scan-coach__text scan-coach__muted'>{text.valueHelp}</p>
        <LabeledDropdown className='scan-coach__cadence' label={text.cadence} value={cadenceHours} options={options} onChange={onCadenceChange} />
        <Checklist key={cadenceHours} workspaceId={workspaceId} marketKey={marketKey} cadenceHours={cadenceHours} marketItemNames={marketItemNames} />
    </div>;
};

const Checklist = ({ workspaceId, marketKey, cadenceHours, marketItemNames }: Omit<ScanCoachPanelProps, 'onCadenceChange'>) => {
    const text = useTranslation(scanCoachText);
    const format = useMessageFormat();
    const names = useItemNames(workspaceId);
    const [pageIndex, setPageIndex] = useState(0);
    const [result] = ScanChecklistInMarket.use({ workspaceId, marketKey, cadenceHours, pageIndex });
    const page = result.data.find(row => row.workspaceId.toString() === workspaceId.toString() &&
        row.marketKey === marketKey && row.cadenceHours === cadenceHours);

    return <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && !page?.rows.length} emptyMessage={page ? text.empty : text.noChecklist}>
        {page && <>
            {page.isFixture && <div><FixtureChip /></div>}
            <ul className='scan-coach__list'>
                {page.rows.map(row => <ScanCoachItem key={row.itemId} item={row} names={names}
                    fallbackName={marketItemNames.get(row.itemId)} asOf={page.asOf} />)}
            </ul>
            {page.pageCount > 1 && <div className='scan-coach__pager'>
                <Button variant='ghost' disabled={result.isPerforming || page.pageIndex === 0} onClick={() => setPageIndex(page.pageIndex - 1)}>{text.previous}</Button>
                <span role='status'>{format.fill(text.page, { page: page.pageIndex + 1, total: page.pageCount })}</span>
                <Button variant='ghost' disabled={result.isPerforming || page.pageIndex + 1 >= page.pageCount} onClick={() => setPageIndex(page.pageIndex + 1)}>{text.next}</Button>
            </div>}
        </>}
    </QueryState>;
};
