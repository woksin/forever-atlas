local _, ns = ...
local maximumText, maximumNotes = 500, 25
local L = ns.L.quickNote
local frame, edit

local function save(text)
    text = ns.Value(text, "string")
    text = text and #text <= maximumText and ns.Plain(text:match("^%s*(.-)%s*$"), maximumText)
    if not text then ns.Report(L.invalid); return end
    local at = ns.Now()
    if not at or not ns.character or not ns.LiveCharacterKey() or not ns.Enabled("identity") then ns.Report(L.unavailable); return end
    local zone = ns.Plain(ns.Read(GetRealZoneText, "string"), 96) or ns.Plain(ns.Read(GetZoneText, "string"), 96)
    local sections = ns.character.sections
    local existing = ns.Value(sections.quickNotes, "table")
    local previous = existing and ns.Value(existing.notes, "table") or {}
    local notes = {}
    for index = math.max(1, #previous - maximumNotes + 2), #previous do
        notes[#notes + 1] = previous[index]
    end
    notes[#notes + 1] = { text = text, zone = zone, notedAt = at }
    -- ExportAudience: Private. Never repeat the note in local messages or send it anywhere in game.
    local section = { version = 1, completeness = "partial", notes = notes }
    ns.SetSection("quickNotes", section, nil, at)
    if sections.quickNotes ~= section then ns.Report(L.unavailable); return end
    ns.Report(#previous >= maximumNotes and L.savedAtLimit or L.saved)
    return true
end

local function build()
    local popup = ns.Read(CreateFrame, "table", "Frame", nil, UIParent, "BackdropTemplate")
    local input = popup and ns.Read(CreateFrame, "table", "EditBox", nil, popup, "InputBoxTemplate")
    if not input then if popup then popup:Hide() end; return end
    popup:SetSize(354, 96)
    popup:SetPoint("CENTER")
    popup:SetFrameStrata("DIALOG")
    popup:SetClampedToScreen(true)
    popup:EnableMouse(true)
    local background = popup:CreateTexture(nil, "BACKGROUND")
    background:SetAllPoints()
    background:SetColorTexture(0.07, 0.10, 0.14, 0.98)
    local title = popup:CreateFontString(nil, "OVERLAY", "GameFontNormal")
    title:SetPoint("TOPLEFT", 14, -12)
    title:SetText(L.title)
    input:SetPoint("TOPLEFT", 18, -33)
    input:SetSize(318, 22)
    input:SetAutoFocus(false)
    input:SetMaxBytes(maximumText)
    local function submit()
        if save(input:GetText()) then popup:Hide() end
    end
    input:SetScript("OnEscapePressed", function() popup:Hide() end)
    input:SetScript("OnEnterPressed", submit)
    popup:SetScript("OnHide", function() input:ClearFocus(); input:SetText("") end)
    local saveButton = ns.Button(popup, 90, 23, L.save, submit)
    saveButton:SetPoint("BOTTOMRIGHT", -14, 9)
    local cancelButton = ns.Button(popup, 90, 23, L.cancel, function() popup:Hide() end)
    cancelButton:SetPoint("RIGHT", saveButton, "LEFT", -8, 0)
    frame, edit = popup, input
end

function ns.QuickNote(argument)
    if argument ~= "" then save(argument); return end
    if ns.InCombat() or not UIParent then ns.Report(L.unavailable); return end
    if not frame then build() end
    if not frame then ns.Report(L.unavailable); return end
    frame:Show()
    edit:SetFocus()
end
