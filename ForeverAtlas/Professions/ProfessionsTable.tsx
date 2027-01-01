// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { Surface } from '@cratis/components/Common';
import { NativeCardTable } from '../Design/NativeCardTable';
import './professionsLayout.css';

/** A native table with scoped headers inside a keyboard-scrollable region; wide tables scroll sideways and keep their first column in view. */
export const ProfessionsTable = ({ label, children, brief }: { label: string; children: ReactNode; brief?: boolean }) => brief ? (
    <NativeCardTable layout='brief' aria-label={label} observeRows>{children}</NativeCardTable>
) : (
    <Surface className='professions-table-scroll' role='region' tabIndex={0} aria-label={label}>
        <table className='professions-table' aria-label={label}>{children}</table>
    </Surface>
);
