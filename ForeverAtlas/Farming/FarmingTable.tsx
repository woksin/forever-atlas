// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { NativeCardTable, type NativeCardTableLayout } from '../Design/NativeCardTable';
import './farmingTable.css';

/** Farm tables preserve their desktop columns; the journal and ranking use short phone rows. */
export const FarmingTable = ({ label, children, layout, className = '' }: {
    label: string; children: ReactNode; layout?: NativeCardTableLayout; className?: string;
}) => layout ? (
    <NativeCardTable observeRows aria-label={label} layout={layout} className={`farming-table ${className}`}>
        {children}
    </NativeCardTable>
) : (
    <div className='farming-table-scroll'>
        <table className='farming-table' aria-label={label}>{children}</table>
    </div>
);
