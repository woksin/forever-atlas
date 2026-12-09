// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { layoutText } from '../layoutText';

export interface PaletteAction {
    id: keyof ReturnType<typeof layoutText.forLocale>['search']['actions']['labels'];
    label: string;
    disabledReason?: string;
}
