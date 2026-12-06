// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Guid } from '@cratis/fundamentals';
import { Box, Button, Stack, Typography } from '@mui/material';
import { useId, useState } from 'react';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FixtureChip } from '../../MarketChips';
import { ScanChecklistInMarket } from './Checklist';
import { ScanCoachItem } from './ScanCoachItem';
import { scanCoachText } from './scanCoachText';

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
    const cadenceId = useId();
    const options = cadenceOptions.map(hours => ({ value: hours, label: format.fill(
        hours < 24 ? text.hours : hours === 24 ? text.day : text.days, { count: hours < 24 ? hours : hours / 24 },
    ) }));

    return <Stack spacing={1.5}>
        <Typography variant='h2'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.help}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.valueHelp}</Typography>
        <Box sx={{ alignSelf: 'flex-start' }}>
            <Typography component='label' htmlFor={cadenceId}>{text.cadence}</Typography>
            <Dropdown id={cadenceId} value={cadenceHours} options={options} optionLabel='label' optionValue='value'
                onChange={value => { if (typeof value === 'number') onCadenceChange(value); }} />
        </Box>
        <Checklist key={cadenceHours} workspaceId={workspaceId} marketKey={marketKey} cadenceHours={cadenceHours} marketItemNames={marketItemNames} />
    </Stack>;
};

const Checklist = ({ workspaceId, marketKey, cadenceHours, marketItemNames }: Omit<ScanCoachPanelProps, 'onCadenceChange'>) => {
    const text = useTranslation(scanCoachText);
    const format = useMessageFormat();
    const names = useItemNames(workspaceId);
    const [pageIndex, setPageIndex] = useState(0);
    const [result] = ScanChecklistInMarket.use({ workspaceId, marketKey, cadenceHours, pageIndex });
    const page = result.data.find(row => row.workspaceId.toString() === workspaceId.toString() &&
        row.marketKey === marketKey && row.cadenceHours === cadenceHours);

    return <QueryState {...result} isEmpty={result.hasData && !page?.rows.length} emptyMessage={page ? text.empty : text.noChecklist}>
        {page && <>
            {page.isFixture && <Box><FixtureChip /></Box>}
            <Stack component='ul' spacing={1} sx={{ p: 0, my: 0 }}>
                {page.rows.map(row => <ScanCoachItem key={row.itemId} item={row} names={names}
                    fallbackName={marketItemNames.get(row.itemId)} asOf={page.asOf} />)}
            </Stack>
            {page.pageCount > 1 && <Stack direction='row' spacing={1} alignItems='center' useFlexGap flexWrap='wrap'>
                <Button disabled={result.isPerforming || page.pageIndex === 0} onClick={() => setPageIndex(page.pageIndex - 1)}>{text.previous}</Button>
                <Typography variant='body2' role='status'>{format.fill(text.page, { page: page.pageIndex + 1, total: page.pageCount })}</Typography>
                <Button disabled={result.isPerforming || page.pageIndex + 1 >= page.pageCount} onClick={() => setPageIndex(page.pageIndex + 1)}>{text.next}</Button>
            </Stack>}
        </>}
    </QueryState>;
};
