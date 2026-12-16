// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Shows a farm-time estimate or status without leaving an empty line when there is no label. */
export const FarmTimeCostLabel = ({ label, className }: { label?: string; className?: string }) =>
    label ? <div className={className}>{label}</div> : null;
