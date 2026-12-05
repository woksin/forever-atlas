// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Link } from 'react-router-dom';
import { Button, Drawer, Stack, Typography } from '@mui/material';
import { Evidence } from '../../advisorApi';
import { advisorText } from '../../advisorText';

export const EvidenceDetails = ({ item }: { item: Evidence }) => <Stack spacing={1}>
    <Typography variant='subtitle2'>{item.source} · {item.tool}</Typography>
    <Typography component='pre' variant='body2' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', m: 0 }}>
        {JSON.stringify(item.observation, null, 2)}
    </Typography>
</Stack>;

export const EvidenceDrawer = ({ item, onClose }: { item?: Evidence; onClose: () => void }) => {
    const { evidence: text, chat } = useTranslation(advisorText);
    return <Drawer
        anchor='right' open={Boolean(item)} onClose={onClose} slotProps={{ paper: { 'aria-label': text.title } }}>
        <Stack spacing={2} sx={{ p: 2, width: { xs: '100vw', sm: 470 } }}>
            <Typography variant='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.notGenerated}</Typography>
            {item && <EvidenceDetails item={item} />}
            {item?.localLink && <Button component={Link} to={item.localLink} onClick={onClose}>{chat.openInToday}</Button>}
            <Button onClick={onClose}>{text.close}</Button>
        </Stack>
    </Drawer>;
};
