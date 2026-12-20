// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { cardHeight, cardWidth } from './cardTemplates';

export interface CardPng {
    blob: Blob;
    url: string;
}

/** Rasterize the inert SVG locally; use data URLs because the app's image CSP disallows blob URLs. */
export const renderCardPng = async (svg: string): Promise<CardPng> => {
    const image = await new Promise<HTMLImageElement>((resolve, reject) => {
        const element = new Image();
        element.onload = () => resolve(element);
        element.onerror = () => reject(new Error('Card SVG could not be decoded'));
        element.src = `data:image/svg+xml;charset=utf-8,${encodeURIComponent(svg)}`;
    });
    const canvas = document.createElement('canvas');
    canvas.width = cardWidth;
    canvas.height = cardHeight;
    const context = canvas.getContext('2d');
    if (!context) throw new Error('Card canvas unavailable');
    context.drawImage(image, 0, 0);
    const blob = await new Promise<Blob>((resolve, reject) => canvas.toBlob(value => {
        if (value) resolve(value);
        else reject(new Error('Card PNG could not be encoded'));
    }, 'image/png'));
    return await new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve({ blob, url: reader.result as string });
        reader.onerror = () => reject(new Error('Card PNG could not be read'));
        reader.readAsDataURL(blob);
    });
};
EOF