export const TradeWindowHintLabel = ({ hint, id }: { hint?: string; id?: string }) =>
    hint ? <><br /><small id={id}>{hint}</small></> : null;
