// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { recentChangeDescriptions } from '../recentChange.ts';

for (const [key, locale, expected] of [
    ['sell-keep-added', 'en', 'Keep rule added for {item}'],
    ['sell-keep-removed', 'en', 'Keep rule removed for {item}'],
    ['auction-posting-rule-changed', undefined, 'Auction posting rule changed'],
    ['auction-fee-assumptions-changed', 'en', 'Auction fee assumptions changed'],
    ['sell-keep-added', 'nb', 'Behold-regel lagt til for {item}'],
    ['auction-fee-assumptions-changed', 'nb', 'Forutsetningene for auksjonsgebyrer ble endret'],
]) {
    test(`${key} is worded as ${expected} for ${locale}`, () => {
        assert.equal(recentChangeDescriptions[key](locale), expected);
    });
}
