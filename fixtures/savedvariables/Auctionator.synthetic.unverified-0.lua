-- SYNTHETIC FIXTURE. Written by hand for Forever Atlas specifications.
-- Not exported by Auctionator and not taken from any player's client. Realm names, item ids and prices are invented.
-- The layout below is the ASSUMED, UNVERIFIED shape the adapter's format detector accepts (schema label "unverified-0").
-- It is not evidence of what Auctionator writes on WoW Forever (Interface 16001).
--
-- Day indexes assume day 0 = 2020-01-01 UTC (also unverified): 2300 = 2026-04-19, 2301 = 2026-04-20, 2302 = 2026-04-21.
-- A spec that wants scan days to be determinable should use a file time on or shortly after 2026-04-21.

AUCTIONATOR_PRICE_DATABASE = {
	["__dbversion"] = 6,
	["Synthetic Realm Alliance"] = {
		-- Day indexes in h/l/a tables. Newest day 2302.
		["900001"] = {
			["m"] = 12500,
			["h"] = { ["2301"] = 14000, ["2302"] = 13100 },
			["l"] = { ["2301"] = 11900, ["2302"] = 12500 },
			["a"] = { ["2301"] = 40, ["2302"] = 37 },
		},
		-- Last scanned a day earlier than the rest: newest day 2301.
		["900002"] = {
			["m"] = 480,
			["h"] = { ["2300"] = 520, ["2301"] = 495 },
			["l"] = { ["2300"] = 470, ["2301"] = 480 },
		},
		-- A price with no day index: dated by file time only.
		["900003"] = {
			["m"] = 9900000,
		},
		-- Numeric item key instead of text.
		[900004] = {
			["m"] = 75,
			["a"] = { ["2302"] = 200 },
		},
		-- Not a plain item id: skipped, never guessed at.
		["g:900005:12"] = {
			["m"] = 310000,
			["a"] = { ["2302"] = 1 },
		},
		-- No minimum buyout: invalid row.
		["900006"] = {
			["h"] = { ["2302"] = 900 },
		},
		-- Fractional and zero prices: invalid rows.
		["900007"] = {
			["m"] = 12.5,
		},
		["900008"] = {
			["m"] = 0,
		},
		-- Entry is not a table: invalid row.
		["900009"] = 4200,
	},
	["Synthetic Realm Horde"] = {
		-- Same item id as in the other key with a different price: the two keys are never merged.
		["900001"] = {
			["m"] = 13900,
			["a"] = { ["2302"] = 12 },
		},
		["900010"] = {
			["m"] = 66,
			["l"] = { ["2302"] = 66 },
		},
	},
	-- An encoded value instead of a table: reported as unreadable, not decoded.
	["Synthetic Realm Encoded"] = "c3ludGhldGljLW5vdC1yZWFsLWRhdGE=",
}

-- Another variable of the same file. The adapter ignores it.
AUCTIONATOR_CONFIG = {
	["synthetic"] = true,
}
