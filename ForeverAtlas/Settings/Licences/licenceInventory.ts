// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export interface LicenceEntry {
    name: string;
    licence?: string;
    href: string;
}

// Runtime libraries from package.json and the app/infrastructure project references, plus shipped CSS and icons.
// The release SBOMs cover the larger transitive dependency inventory.
export const bundledLibraries: readonly LicenceEntry[] = [
    { name: 'Cratis Arc', licence: 'MIT', href: 'https://github.com/Cratis/Arc/blob/main/LICENSE' },
    { name: 'Cratis Chronicle', licence: 'MIT', href: 'https://github.com/Cratis/Chronicle/blob/main/LICENSE' },
    { name: 'Cratis Components and MUI adapter', licence: 'MIT', href: 'https://github.com/Cratis/Components/blob/main/LICENSE' },
    { name: 'Cratis Fundamentals and OpenTelemetry integration', licence: 'MIT', href: 'https://github.com/Cratis/Fundamentals/blob/main/LICENSE' },
    { name: 'Emotion', licence: 'MIT', href: 'https://github.com/emotion-js/emotion/blob/main/LICENSE' },
    { name: 'Material UI', licence: 'MIT', href: 'https://github.com/mui/material-ui/blob/master/LICENSE' },
    { name: '.NET and ASP.NET Core', licence: 'MIT', href: 'https://github.com/dotnet/aspnetcore/blob/main/LICENSE.txt' },
    { name: '.NET HTTP Resilience and Service Discovery', licence: 'MIT', href: 'https://github.com/dotnet/extensions/blob/main/LICENSE.TXT' },
    { name: 'Entity Framework Core', licence: 'MIT', href: 'https://github.com/dotnet/efcore/blob/main/LICENSE.txt' },
    { name: 'SQLitePCLRaw', licence: 'Apache-2.0', href: 'https://github.com/ericsink/SQLitePCL.raw/blob/main/LICENSE.TXT' },
    { name: 'SQLite', licence: 'Public Domain', href: 'https://sqlite.org/copyright.html' },
    { name: 'Model Context Protocol C# SDK', licence: 'Apache-2.0', href: 'https://github.com/modelcontextprotocol/csharp-sdk/blob/main/LICENSE' },
    { name: 'OpenTelemetry .NET', licence: 'Apache-2.0', href: 'https://github.com/open-telemetry/opentelemetry-dotnet/blob/main/LICENSE' },
    { name: 'React and React DOM', licence: 'MIT', href: 'https://github.com/facebook/react/blob/main/LICENSE' },
    { name: 'React Icons', licence: 'MIT', href: 'https://github.com/react-icons/react-icons/blob/master/LICENSE' },
    { name: 'Google Material Design Icons', licence: 'Apache-2.0', href: 'https://github.com/google/material-design-icons/blob/master/LICENSE' },
    { name: 'React Router', licence: 'MIT', href: 'https://github.com/remix-run/react-router/blob/main/LICENSE.md' },
    { name: 'reflect-metadata', licence: 'Apache-2.0', href: 'https://spdx.org/licenses/Apache-2.0.html' },
    { name: 'RxJS', licence: 'Apache-2.0', href: 'https://github.com/ReactiveX/rxjs/blob/master/LICENSE.txt' },
    { name: 'Tailwind CSS', licence: 'MIT', href: 'https://github.com/tailwindlabs/tailwindcss/blob/main/LICENSE' },
    { name: 'ts-deepmerge', licence: 'ISC', href: 'https://spdx.org/licenses/ISC.html' },
    { name: 'tslib', licence: '0BSD', href: 'https://github.com/microsoft/tslib/blob/main/LICENSE.txt' },
    { name: 'tsyringe', licence: 'MIT', href: 'https://github.com/microsoft/tsyringe/blob/master/LICENSE' },
    { name: 'usehooks-ts', licence: 'MIT', href: 'https://spdx.org/licenses/MIT.html' },
];

// Players' observations or interface references, not redistributed addon code, art or databases.
// Source pins and licensing notes are tracked in docs/integrations and the corresponding ADRs.
export const upstreamAddons: readonly LicenceEntry[] = [
    { name: 'AllTheThings (ATT)', licence: 'MIT', href: 'https://github.com/ATTWoWAddon/AllTheThings/blob/ee629c531431370afd0dc8b3d0b69dc4d0690f0c/LICENSE' },
    { name: 'Altoholic / DataStore / AddonFactory', licence: 'All Rights Reserved', href: 'https://github.com/Thaoky/Altoholic_Forever/blob/873969817e8aa1a4f37cf1fe3d9e7f88218a9a2d/Altoholic/License.txt' },
    { name: 'Alts Forever', href: 'https://github.com/KadmaiDev/AltsForever/tree/21735c9fa6f7463d38864c19f980a8fa17f1706e' },
    { name: 'AltStable', licence: 'MIT', href: 'https://github.com/Spotnick2/AltStable/blob/f8a08226e1e5988daf1669a040191b4dcb4ac061/LICENSE' },
    { name: 'Auction House DataBase', licence: 'GPLv3 (LICENSE) / LGPLv3 (TOC)', href: 'https://github.com/mooreatv/AuctionDB/blob/1b67b60212ae057ae99543c791f3241500cfec47/LICENSE' },
    { name: 'Auctionator', href: 'https://github.com/Auctionator/Auctionator' },
    { name: 'Auctioneer Suite (Classic Era port)', licence: 'GPL-2.0-or-later (Auc-ScanData)', href: 'https://github.com/Yekateryna-Shramko/Auctioneer-Classic-Era/blob/f983d829940a07055ea4e615eb381de471ab954d/LICENSE.md' },
    { name: 'AutoBiographer', href: 'https://github.com/AaronV-T/AutoBiographer/tree/527bee0470d2d93ea0191bd22d42d3420795493e' },
    { name: 'BagSync', licence: 'All Rights Reserved', href: 'https://github.com/Xruptor/BagSync/blob/f9c72bc7c6c19ff7bd40258b04c1bfbcbeed0c0c/LICENSE.md' },
    { name: 'Gargul', licence: 'All Rights Reserved', href: 'https://github.com/papa-smurf/Gargul/blob/5c684f2e094f42ad095994d7153da736449b3189/LICENSE' },
    { name: 'GatherMate2', licence: 'GPL-2.0-or-later (LICENSE.txt)', href: 'https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/LICENSE.txt' },
    { name: 'ItemRack', href: 'https://github.com/Rottenbeer/ItemRack/tree/a36c7fc17a5cf1e2ae2a52d9c8ce2c186126f68e' },
    { name: 'Journalator 0.48', licence: 'MIT', href: 'https://github.com/TheMouseNest/Journalator/blob/5ae5814283c2fab31a2ffaa91a22f7d97508f313/LICENSE' },
    { name: 'Nova Instance Tracker', href: 'https://addons.wago.io/addons/nova-instance-tracker' },
    { name: 'NovaWorldBuffs', href: 'https://addons.wago.io/addons/novaworldbuffs' },
    { name: 'Outfitter', licence: 'MIT', href: 'https://github.com/gogo1951/Outfitter/blob/a21acea1fb1be3ccd37fcbcaee9973a321862283/LICENSE' },
    { name: 'Pawn', licence: 'CC BY-NC-ND 3.0', href: 'https://github.com/VgerMods/Pawn/blob/53c7daae935cee0d7fb073c5d0ccca403e5f1e42/Readme.htm#L400-L405' },
    { name: 'Questie', licence: 'GPLv3 / All Rights Reserved', href: 'https://github.com/Questie/Questie/blob/84fb343c35a1d00c5af5d983a39e6f27f246b180/LICENSE.md' },
    { name: 'RCLootCouncil2', licence: 'LGPLv3', href: 'https://github.com/evil-morfar/RCLootCouncil2/blob/d48e394f9e7e95adf4d4f5c27b57b638ac20f669/LICENSE.md' },
    { name: 'RestedXP Guides', licence: 'CC BY-NC-SA 4.0', href: 'https://github.com/RestedXP/RXPGuides/tree/20d585c85ed642c378eb776f8ef1dccfea691efa' },
    { name: 'Syndicator', licence: 'All Rights Reserved', href: 'https://addons.wago.io/addons/syndicator' },
    { name: 'TomTom', licence: 'All Rights Reserved', href: 'https://addons.wago.io/addons/tomtom' },
];
