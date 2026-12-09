// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Message } from '@cratis/components/Display';
import './ImportForm.css';

/** An announced import notice; the wrapper is the live region, so the message itself does not announce twice. */
export const ImportNotice = ({ severity, text }: { severity: 'info' | 'success' | 'warn' | 'error'; text: string }) => (
    <div role='alert'><Message severity={severity} text={text} live={false} /></div>
);
