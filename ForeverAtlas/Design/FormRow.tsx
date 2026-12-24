// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CSSProperties, ReactNode } from 'react';
import './FormRow.css';

/**
 * Lines up labels, controls and help text across fields. Children are `labeled-field` elements (label, one
 * control, then optional help and error as direct children) and {@link FormAction}. Do not give a control its
 * own `description`: render it as help, so the control line holds only the control.
 */
export const FormRow = ({ columnWidth, children }: { columnWidth?: string; children: ReactNode }) => (
    <div className='form-row' style={columnWidth ? { '--form-row-column': columnWidth } as CSSProperties : undefined}>{children}</div>
);

/** Puts a button on the control line of a {@link FormRow}. */
export const FormAction = ({ children }: { children: ReactNode }) => <div className='form-row__action'>{children}</div>;
