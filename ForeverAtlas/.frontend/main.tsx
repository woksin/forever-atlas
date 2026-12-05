// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import 'reflect-metadata';
import { CratisComponentsProvider } from '@cratis/components';
import { muiUiLibrary } from '@cratis/components.mui';
import ReactDOM from 'react-dom/client';
import './index.css';
import React from 'react';
import { AtlasLocaleProvider } from '../Localization/AtlasLocaleProvider.tsx';
import App from '../App.tsx';
import { CrashCapture } from '../Diagnostics/Crashes/Capture/CrashCapture';
import { AtlasThemeProvider } from '../Design/AtlasThemeProvider.tsx';
import { initializeLocalSession } from '../Security/localSession';

void initializeLocalSession().then(() => {
    ReactDOM.createRoot(document.getElementById('root')!).render(
        <React.StrictMode>
            <AtlasLocaleProvider>
                <AtlasThemeProvider>
                    <CratisComponentsProvider value={{ locale: 'en-US' }} library={muiUiLibrary} toaster>
                        <CrashCapture>
                            <App />
                        </CrashCapture>
                    </CratisComponentsProvider>
                </AtlasThemeProvider>
            </AtlasLocaleProvider>
        </React.StrictMode>
    );
});
