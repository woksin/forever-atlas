// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Provider, ProviderKind } from '../advisorApi';

export const providerPolicy = ({ kind, host }: Provider) => kind === ProviderKind.Anthropic ? 'https://www.anthropic.com/legal/privacy' :
    host === 'api.openai.com' ? 'https://openai.com/policies/privacy-policy/' : undefined;
