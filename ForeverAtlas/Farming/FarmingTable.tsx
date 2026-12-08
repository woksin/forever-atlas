// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import './farmingTable.css';

/** A native table with scoped headers inside a horizontally scrolling container; the first column stays in view on narrow screens. */
export const FarmingTable = ({ label, children }: { label: string; children: ReactNode }) => (
    <div className='farming-table-scroll'>
        <table className='farming-table' aria-label={label}>{children}</table>
    </div>
);
