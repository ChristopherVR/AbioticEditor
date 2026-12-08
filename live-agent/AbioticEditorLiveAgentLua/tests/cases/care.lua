return function(H)
    H.hostSession()
    local progress, stage = 123, 1
    local crop = H.object("Plant_Proxy_Tomato_C", { ItemRow = { RowName = H.fname("Plant_Tomato") } })
    local spot = H.object("FarmingPlot_BP_C", { PlotIndex = 0, VisualFertilizeQuality = 1000, PlantProxy = crop }, {
        HasPlant = function() return true end,
        GetCurrentGrowthProgress = function() return progress end,
        GetCurrentGrowthStage = function() return stage end,
        SetCurrentGrowthProgress = function(_, value) progress = value end,
        SetCurrentGrowthStage = function(_, value, skip) H.eq(skip, false, "stage saves crop"); stage = value end,
        SetPlantFertilized = function(self, value, skip) H.eq(skip, false, "fertilizer saves crop"); self.VisualFertilizeQuality = value * 1000 end,
        SavePlot = function() end,
        ClearPlant = function() end,
        -- Real game spawns a fresh PlantProxy here; the fake just swaps the row name in place.
        SetPlantFromItemData = function(self, itemRow, changeableData, skipSave)
            H.eq(itemRow.DataTable ~= nil, true, "crop set carries a resolved DataTable")
            H.eq(skipSave, false, "crop set saves the plot")
            self.PlantProxy = H.object("Plant_Proxy_C", { ItemRow = { RowName = itemRow.RowName } })
            return true
        end,
    })
    local garden = H.world.add(H.object("GardenPlot_ParentBP_C", {
        FarmingPlots = { spot }, Liquid_FillLevel = 10, Liquid_MaxFill = 400,
        ChangeableData = { CurrentLiquid_19_3E1652F448223AAE5F405FB510838109 = 1 },
    }, { Server_ModifyFillState = function(self, liquid, level, skip, instigator)
        H.eq(liquid, 1, "water keeps existing liquid type")
        H.eq(skip, false, "water saves plot")
        H.eq(instigator, nil, "editing water does not grant player XP")
        self.Liquid_FillLevel = level
    end }))
    local listing = H.ok(H.dispatch("care.list", {featureId="garden-plots"}))
    H.eq(#listing.entries, 1, "garden listed")
    H.eq(#listing.entries[1].fields, 5, "garden care fields listed")
    local cropField
    for _, f in ipairs(listing.entries[1].fields) do if f.id == "crop:0" then cropField = f end end
    H.eq(cropField.value, "Plant_Tomato", "crop field reports the planted row, not a display label")
    H.eq(cropField.kind, "enum", "crop field is a choice, not plain text")
    H.eq(cropField.editable, true, "host sees crop field as editable")
    local id = garden:GetFullName()
    local function set(field, value) return H.dispatch("care.set", {featureId="garden-plots", id=id, fieldId=field, value=value}) end
    H.ok(set("water", 300), "water set with readback")
    H.fails(set("water", 401), "whole number", "over-capacity water rejected")
    H.eq(garden.Liquid_FillLevel, 300, "rejected water has no mutation")
    H.ok(set("growth:0", 999), "growth set")
    H.eq(H.calls(spot, "SavePlot"), 1, "growth explicitly saves plot")
    H.ok(set("stage:0", "Grown"), "growth stage set")
    H.eq(stage, 4, "native growth enum ordinal passed")
    H.ok(set("fertilizer:0", 2500), "fertilizer multiplier converted")
    H.eq(spot.VisualFertilizeQuality, 2500, "fertilizer readback")
    H.fails(set("stage:0", "Unknown"), "unknown growth stage", "invalid stage rejected")
    H.fails(set("growth:1", 50), "spot not found", "foreign spot rejected")
    H.fails(set("crop:0", "Seed"), "unknown crop", "unrecognised crop rejected")
    H.ok(set("crop:0", "Plant_Corn"), "crop changed to a known row")
    H.eq(H.calls(spot, "ClearPlant"), 1, "changing crop uproots the old plant first")
    H.eq(H.calls(spot, "SetPlantFromItemData"), 1, "changing crop plants the new row")
    H.eq(spot.PlantProxy.ItemRow.RowName:ToString(), "Plant_Corn", "new crop row readback")
    H.eq(stage, 0, "changing crop resets growth stage")
    H.eq(progress, 0, "changing crop resets growth progress")
    local apple = H.object("Plant_Proxy_Apple_C", { ItemRow = { RowName = H.fname("Plant_Apple") } })
    local treeStage, treeProgress, retainsProgress = 4, 200, true
    local treeSpot = H.object("FarmingPlot_BP_TreePlot_Barrel_C", {
        PlotIndex = 0, PlantProxy = apple, PlantGrowthStageMax = 9000,
    }, {
        HasPlant = function(self) return self.PlantProxy ~= nil end,
        GetCurrentGrowthStage = function() return treeStage end,
        GetCurrentGrowthProgress = function() return treeProgress end,
        SetCurrentGrowthStage = function(_, value, skipSave)
            H.eq(skipSave, false, "tree growth stage saves")
            treeStage = value
        end,
        SetCurrentGrowthProgress = function(_, value) if retainsProgress then treeProgress = value end end,
        SavePlot = function() end,
        ClearPlant = function() error("tree edits must not uproot the plant") end,
    })
    local tree = H.world.add(H.object("Deployed_TreePlot_Barrel_C", { FarmingPlots = { treeSpot } }))
    local trees = H.ok(H.dispatch("care.list", {featureId="garden-plots"}))
    H.eq(#trees.entries, 2, "tree plot appears alongside legacy gardens")
    local treeEntry
    for _, entry in ipairs(trees.entries) do if entry.id == tree:GetFullName() then treeEntry = entry end end
    H.eq(treeEntry.fields[2].value, "Plant_Apple", "live tree plot shows its saved crop")
    H.eq(treeEntry.fields[2].editable, false, "live tree plot crop is read-only")
    H.eq(treeEntry.fields[3].value, "Grown", "live tree plot keeps the reported growth stage")
    H.eq(treeEntry.fields[3].editable, true, "host can change a planted tree's stage")
    H.eq(treeEntry.fields[4].value, "200", "live tree plot includes numeric growth")
    H.eq(treeEntry.fields[4].maximum, 9000, "the field uses the tree's native stage cap")
    local function setTree(field, value)
        return H.dispatch("care.set", {featureId="garden-plots", id=tree:GetFullName(), fieldId=field, value=value})
    end
    H.ok(setTree("stage:0", "Flowering"), "native setter successfully changed a tree stage")
    H.eq(treeStage, 3, "requested tree stage was applied")
    H.ok(setTree("growth:0", 5500), "native setter successfully changed tree growth")
    H.eq(treeProgress, 5500, "requested tree growth was applied")
    H.eq(H.calls(treeSpot, "SavePlot"), 1, "tree progress saved once")
    H.fails(setTree("growth:0", 9001), "whole number", "native stage cap enforced")
    H.fails(setTree("stage:0", "Dormant"), "unknown growth stage", "invalid tree stage rejected")
    H.fails(setTree("growth:4", 10), "spot not found", "foreign tree spot is not accessible")
    H.fails(setTree("crop:0", "Plant_Corn"), "read-only", "tree plot rejects generic crop writes")
    H.eq(treeSpot.PlantProxy, apple, "tree stage and growth edits preserve the apple crop")
    retainsProgress = false
    H.fails(setTree("growth:0", 5000), "did not retain", "native clamp or rejection is not reported as success")
    local data = { LiquidLevel_46_D6414A6E49082BC020AADC89CC29E35A = 25 }
    local component = H.object("RechargeableComponent_C", {}, { Server_ModifyBattery = function(_, delta, notOwned)
        H.eq(notOwned, true, "placed chair uses deployed battery path")
        data.LiquidLevel_46_D6414A6E49082BC020AADC89CC29E35A = data.LiquidLevel_46_D6414A6E49082BC020AADC89CC29E35A + delta
    end })
    local chair = H.world.add(H.object("Deployed_Furniture_Chair_PowerChair_C", {ChangeableData=data, RechargeableComponent=component}))
    H.ok(H.dispatch("care.set", {featureId="power-chairs",id=chair:GetFullName(),fieldId="charge",value=200}), "chair charge set")
    H.eq(data.LiquidLevel_46_D6414A6E49082BC020AADC89CC29E35A, 200, "chair charge delta applied")

    -- Sconce lamps: the lamp's own switch, saved as it changes.
    local lamp = H.world.add(H.object("Deployed_Lamp_Sconce_C", { SwitchOn = false }, {
        Server_ToggleLight = function(self, on, skipSave)
            H.eq(skipSave, false, "the lamp switch saves")
            rawget(self, "__fields").SwitchOn = on
        end,
    }))
    local lamps = H.ok(H.dispatch("care.list", {featureId="sconce-lamps"}), "lamps listed")
    H.eq(lamps.entries[1].fields[1].value, "false", "lamp reads off")
    H.eq(lamps.entries[1].fields[1].kind, "bool", "lamp field is on/off")
    H.ok(H.dispatch("care.set", {featureId="sconce-lamps",id=lamp:GetFullName(),fieldId="on",value=true}), "lamp switched on")
    H.eq(lamp.SwitchOn, true, "lamp is on")
    H.fails(H.dispatch("care.set", {featureId="sconce-lamps",id=lamp:GetFullName(),fieldId="on",value=3}), "on or off", "a number is not a lamp state")

    -- Teleporter pads: the saved tag in the dynamic-property array; set with the pad's own function.
    H.world.static("/Script/AbioticFactor.EDynamicProperty", H.object("UEnum", {}, {
        ForEachName = function(_, fn) fn("EDynamicProperty::PaintColor", 6); fn("EDynamicProperty::TeleporterFrequency", 9) end,
    }))
    local padData = { DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7 = { { Key = 6, Value = 2 }, { Key = 9, Value = 4 } } }
    local pad = H.world.add(H.object("Deployed_TeleporterPad_C", { ChangeableData = padData }, {
        ["Set New Location ID"] = function(_, id, force)
            H.eq(force, true, "the pad's tag is forced, as choosing it in game")
            padData.DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7[2].Value = tonumber(id)
        end,
    }))
    local pads = H.ok(H.dispatch("care.list", {featureId="teleporter-pads"}), "pads listed")
    H.eq(pads.entries[1].fields[1].value, "4", "pad reads its saved tag")
    H.ok(H.dispatch("care.set", {featureId="teleporter-pads",id=pad:GetFullName(),fieldId="tag",value=12}), "pad tag set")
    H.eq(padData.DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7[2].Value, 12, "pad tag changed")
    local benchInv = H.object("Abiotic_InventoryComponent_C", { CurrentInventory = {
        { ItemDataTable_18_BF1052F141F66A976F4844AB2B13062B = { RowName = H.fname("Empty") },
          ChangeableData_12_2B90E1F74F648135579D39A49F5A2313 = { CurrentStack_9_D443B69044D640B0989FD8A629801A49 = 0, DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7 = {} } },
        { ItemDataTable_18_BF1052F141F66A976F4844AB2B13062B = { RowName = H.fname("Empty") },
          ChangeableData_12_2B90E1F74F648135579D39A49F5A2313 = { CurrentStack_9_D443B69044D640B0989FD8A629801A49 = 0, DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7 = {} } },
        { ItemDataTable_18_BF1052F141F66A976F4844AB2B13062B = { RowName = H.fname("Empty") },
          ChangeableData_12_2B90E1F74F648135579D39A49F5A2313 = { CurrentStack_9_D443B69044D640B0989FD8A629801A49 = 0, DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7 = {} } },
        { ItemDataTable_18_BF1052F141F66A976F4844AB2B13062B = { RowName = H.fname("Empty") },
          ChangeableData_12_2B90E1F74F648135579D39A49F5A2313 = { CurrentStack_9_D443B69044D640B0989FD8A629801A49 = 0, DynamicProperties_50_5C138DB145048726E8C0FEAC7C9600F7 = {} } },
    } }, { OnRep_CurrentInventory = function() end })
    local bench = H.world.add(H.object("Deployed_ChemistryBench_C", { BenchInventory = benchInv, ProcessingActive = false }, {
        AttemptToActivateProcessing = function(self, character) if character ~= nil then self.ProcessingActive = true end end,
    }))
    local benchId = bench:GetFullName()
    local benchListing = H.ok(H.dispatch("care.list", {featureId="chemistry-benches"}))
    local flaskFieldCount = 0
    for _, f in ipairs(benchListing.entries[1].fields) do
        if f.id:sub(1, 6) == "flask:" then flaskFieldCount = flaskFieldCount + 1 end
    end
    H.eq(flaskFieldCount, 4, "bench flask fields listed")
    H.eq(benchListing.entries[1].fields[1].editable, true, "bench input slot is editable for the host")
    H.eq(benchListing.entries[1].fields[4].editable, false, "bench output slot is always read-only")
    H.eq(benchListing.entries[1].containerId, benchId, "bench still exposes a container id for the deep link")
    local function setBench(field, value) return H.dispatch("care.set", {featureId="chemistry-benches", id=benchId, fieldId=field, value=value}) end
    H.ok(setBench("flask:0", "bandage"), "bench input slot set")
    H.eq(benchInv.CurrentInventory[1].ItemDataTable_18_BF1052F141F66A976F4844AB2B13062B.RowName:ToString(), "bandage", "bench slot readback")
    H.ok(setBench("flask:0", ""), "bench input slot cleared")
    H.eq(benchInv.CurrentInventory[1].ItemDataTable_18_BF1052F141F66A976F4844AB2B13062B.RowName:ToString(), "Empty", "cleared bench slot reads back empty")
    H.fails(setBench("flask:3", "bandage"), "computed by the game", "bench output slot rejects writes")
    -- Round 90: the "mixing" state field and the start action.
    local function mixingField(listing)
        for _, f in ipairs(listing.entries[1].fields) do if f.id == "mixing" then return f end end
    end
    H.eq(mixingField(H.ok(H.dispatch("care.list", {featureId="chemistry-benches"}))).value, "idle", "bench reports idle before a mix")
    H.ok(setBench("process", "start"), "bench mixing started through AttemptToActivateProcessing")
    H.eq(H.calls(bench, "AttemptToActivateProcessing"), 1, "AttemptToActivateProcessing called once")
    H.eq(mixingField(H.ok(H.dispatch("care.list", {featureId="chemistry-benches"}))).value, "active", "bench reports an active mix")
    H.fails(setBench("process", "stop"), "unknown mixing action", "only start is a known mixing action")

    local canBrew, actuallyStops = true, true
    local brewing = H.world.add(H.object("Deployed_BrewingStation_C", {
        ProcessingActive = false, BenchInventory = benchInv, OutputInventoryID = 3,
        LiquidContainerComponent = H.object("LiquidContainerComponent_C", { CurrentLiquid_Type=1, Liquid_FillLevel=100 }),
    }, {
        CanProcess = function(_, err)
            H.eq(type(err), "table", "the brewing capability probe supplies the native out parameter")
            return canBrew
        end,
        AttemptToActivateProcessing = function(self, character)
            H.eq(character ~= nil, true, "stock start gets the local host character")
            self.ProcessingActive = true
        end,
        Server_DeactivateProcessing = function(self) if actuallyStops then self.ProcessingActive = false end end,
    }))
    local function brewingField(field)
        local listing = H.ok(H.dispatch("care.list", {featureId="brewing-stations"}))
        H.eq(#listing.entries, 1, "a brewing station is listed separately from chemistry")
        for _, f in ipairs(listing.entries[1].fields) do if f.id == field then return f end end
    end
    local function setBrew(field, value)
        return H.dispatch("care.set", {featureId="brewing-stations", id=brewing:GetFullName(), fieldId=field, value=value})
    end
    H.eq(brewingField("mixing").value, "idle", "idle brewing status")
    H.eq(brewingField("liquid-level").value, "100", "actual container liquid amount")
    H.eq(brewingField("flask:3").editable, false, "computed brewing output is read-only")
    H.eq(brewingField("process").options[1], "start", "valid idle brew offers a start action")
    H.fails(setBrew("process", "stop"), "cannot stop", "idle stations cannot stop a nonexistent brew")
    canBrew = false
    H.eq(brewingField("process").editable, false, "invalid ingredients do not offer a start action")
    H.fails(setBrew("process", "start"), "cannot start", "invalid ingredients cannot start a brew")
    H.eq(H.calls(brewing, "AttemptToActivateProcessing"), 0, "the failed start did not touch native state")
    canBrew = true
    H.ok(setBrew("process", "start"), "brew started through native recipe checks")
    H.eq(brewingField("mixing").value, "active", "active brewing status reflects native state")
    H.eq(brewingField("process").options[1], "stop", "active brew offers stock cancellation")
    H.fails(setBrew("process", "start"), "cannot start", "an active brew cannot be started again")
    H.fails(setBrew("remaining", 0), "read-only", "no fabricated timer API")
    H.fails(setBrew("flask:3", "bandage"), "read-only", "brew outputs cannot be written")
    actuallyStops = false
    H.fails(setBrew("process", "stop"), "did not stop", "active mutation requires read-back")
    actuallyStops = true
    H.ok(setBrew("process", "stop"), "active brew stops through the native authority function")
    H.eq(brewingField("mixing").value, "idle", "stopped brew reads back idle")

    H.clientSession()
    H.world.add(garden)
    H.world.add(tree)
    H.world.add(brewing)
    H.eq(brewingField("process").editable, false, "clients cannot control the brewing station")
    H.fails(setBrew("process", "stop"), "only the host", "client brew mutation refused")
    H.fails(setTree("stage:0", "Grown"), "only the host", "client tree mutation refused")
    local clientList = H.ok(H.dispatch("care.list", {featureId="garden-plots"}))
    H.eq(clientList.entries[1].fields[1].editable, false, "clients see read-only care fields")
    H.fails(set("water", 20), "only the host", "client write refused")
end
