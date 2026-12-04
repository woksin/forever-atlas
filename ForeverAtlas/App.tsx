// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { Typography } from '@mui/material';
import { DialogComponents } from '@cratis/arc.react/dialogs';
import { BusyIndicatorDialog, ConfirmationDialog } from '@cratis/components/Dialogs';
import { AppShell } from './Layout/AppShell';
import { PlannedPage } from './Layout/PlannedPage';
import { navigationItems } from './Layout/navigation';

// Placeholders until the feature screens replace them.
const Title = ({ children }: { children: string }) => <Typography variant='h1' component='h1'>{children}</Typography>;

function App() {
    return (
        <DialogComponents confirmation={ConfirmationDialog} busyIndicator={BusyIndicatorDialog}>
            <BrowserRouter>
                <Routes>
                    <Route element={<AppShell />}>
                        <Route path='/' element={<Navigate to='/today' replace />} />
                        <Route path='/today' element={<Title>Today</Title>} />
                        <Route path='/characters' element={<Title>Characters</Title>} />
                        <Route path='/characters/:id' element={<Title>Character</Title>} />
                        <Route path='/settings' element={<Title>Settings</Title>} />
                        {navigationItems.filter(item => item.milestone && item.description).map(item => (
                            <Route key={item.path} path={item.path} element={<PlannedPage title={item.label} milestone={item.milestone!} description={item.description!} />} />
                        ))}
                    </Route>
                </Routes>
            </BrowserRouter>
        </DialogComponents>
    );
}

export default App;
