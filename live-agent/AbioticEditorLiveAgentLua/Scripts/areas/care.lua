-- Deployed care controls use the game's own save-aware functions, exported by
-- GardenPlot_ParentBP, FarmingPlot_BP and RechargeableComponent. No native row handles
-- are constructed here. Each request changes one field and checks the immediate readback.
return function(ctx)
    local stages = { "Sprout", "Budding", "Juvenile", "Flowering", "Grown", "Harvested", "Regrowing", "Dead" }
    -- Mirrors DeployedCareFeatures.cs's GardenPlotsFeature.CropRows (kept in sync by hand; see
    -- that list's own comment for how it was derived). A planted row missing from this list
    -- still shows correctly, it just cannot be chosen as a new selection here.
    local cropRows = {
        "Plant_Corn", "Plant_Tomato", "Plant_Wheat", "Plant_Greyeb", "Plant_Nyxshade", "Plant_Super_Tomato",
        "Plant_RopePlant", "Plant_Egg", "Plant_SpaceLettuce", "Plant_VinePlant", "Plant_Potato", "Plant_Rice",
        "Plant_Antelight", "Plant_Antelight_GRN", "Plant_Antelight_pink", "Plant_Antelight_red",
        "Plant_Antelight_orange", "Plant_Antelight_blue", "Plant_Antelight_RGB", "Plant_Antelight_space",
        "Plant_Pumpkin", "Plant_GlowTulip", "Plant_Shadowberry", "Plant_Carrot",
    }
    local classes = {
        ["garden-plots"] = "GardenPlot_ParentBP_C",
        ["power-chairs"] = "Deployed_Furniture_Chair_PowerChair_C",
        ["chemistry-benches"] = "Deployed_ChemistryBench_C",
        ["brewing-stations"] = "Deployed_BrewingStation_C",
        ["sconce-lamps"] = "Deployed_Lamp_Sconce_C",
        ["teleporter-pads"] = "Deployed_TeleporterPad_C",
    }
    -- A pad's tag is saved as {Key = EDynamicProperty::TeleporterFrequency, Value = n} in its
    -- ChangeableData dynamic-property array (the same array the offline editor reads).
    local function frequencyKey()
        local enum = StaticFindObject("/Script/AbioticFactor.EDynamicProperty")
        if not enum or not enum:IsValid() then return nil end
        local key
        enum:ForEachName(function(name, value)
            local label = type(name) == "string" and name or name:ToString()
            if label == "EDynamicProperty::TeleporterFrequency" then key = value end
        end)
        return key
    end
    local function frequency(obj)
        local key = frequencyKey()
        local okArray, array = pcall(function() return ctx.slotFields.get(obj.ChangeableData, "DynamicProperties") end)
        if key == nil or not okArray or not array then return 0 end
        for i = 1, #array do
            local entry = array[i]
            if (tonumber(entry.Key) or tonumber(tostring(entry.Key))) == key then return tonumber(entry.Value) or 0 end
        end
        return 0
    end
    local function lampOn(obj)
        local ok, on = pcall(function() return obj.SwitchOn end)
        return ok and on == true
    end
    local function valid(obj) return obj and obj:IsValid() end
    local function number(value, maximum)
        if type(value) ~= "number" or value ~= value or value < 0 or value > maximum or value % 1 ~= 0 then
            error("value must be a whole number between 0 and " .. maximum)
        end
        return value
    end
    local function text(value)
        if value == nil then return "" end
        local ok, result = pcall(function() return value:ToString() end)
        return ok and result or tostring(value)
    end
    local function field(id, label, value, kind, editable, options, maximum)
        return { id = id, label = label, value = text(value), kind = kind or "text",
            editable = editable == true, options = options, maximum = maximum }
    end
    local function capacity(obj)
        return obj.Liquid_MaxFill
    end
    local function spots(obj)
        local result = {}
        for i = 1, #obj.FarmingPlots do
            local spot = obj.FarmingPlots[i]
            if valid(spot) then result[spot.PlotIndex] = spot end
        end
        return result
    end
    local function charge(obj)
        return ctx.slotFields.get(obj.ChangeableData, "LiquidLevel")
    end
    local treePlotClass = "Deployed_TreePlot_Barrel_C"
    local function isTreePlot(id) return type(id) == "string" and id:match("^(%S+) ") == treePlotClass end
    local function stageName(stage)
        if type(stage) == "number" then return stages[stage + 1] end
        if stage ~= nil then return text(stage):match("([^:]+)$") end
    end
    local function stageOrdinal(value)
        for index, name in ipairs(stages) do if name == value then return index - 1 end end
    end
    local function growthLimit(spot)
        local ok, limit = pcall(function() return spot.PlantGrowthStageMax end)
        return ok and type(limit) == "number" and limit > 0 and math.min(limit, 10000) or nil
    end
    local function verifyField(fields, id, value)
        for _, f in ipairs(fields) do
            if f.id == id and (f.value == tostring(value) or type(value) == "number" and tonumber(f.value) == value) then return end
        end
        error("the game did not retain the requested value; refresh to see its current state")
    end
    local function treeFields(obj, host)
        local fields = { field("plot-kind", "Plot type", "Tree garden plot"), __forceArray = true }
        local ok, plots = pcall(spots, obj)
        if not ok then return fields end
        for index, spot in pairs(plots) do
            local read, crop = pcall(function()
                return spot:HasPlant() and valid(spot.PlantProxy) and text(spot.PlantProxy.ItemRow.RowName) or nil
            end)
            if read and crop then
                table.insert(fields, field("crop:" .. index, "Spot " .. (index + 1) .. " crop", crop))
                local readStage, stage = pcall(function() return stageName(spot:GetCurrentGrowthStage()) end)
                if readStage and stage and stageOrdinal(stage) ~= nil then
                    table.insert(fields, field("stage:" .. index, "Spot " .. (index + 1) .. " stage", stage, "enum",
                        host and spot.SetCurrentGrowthStage ~= nil, stages))
                end
                local readGrowth, progress = pcall(function() return spot:GetCurrentGrowthProgress() end)
                local limit = growthLimit(spot)
                if readGrowth and type(progress) == "number" then
                    table.insert(fields, field("growth:" .. index, "Spot " .. (index + 1) .. " growth", progress, "integer",
                        host and limit ~= nil and spot.SetCurrentGrowthProgress ~= nil and spot.SavePlot ~= nil, nil, limit))
                end
            end
        end
        return fields
    end
    local function setTreeField(obj, id, value)
        local kind, index = tostring(id):match("^(%a+):(%d+)$")
        if kind ~= "stage" and kind ~= "growth" then error("this tree field is read-only") end
        local ok, plots = pcall(spots, obj)
        local spot = ok and plots[tonumber(index)]
        if not spot then error("planting spot not found") end
        if not spot:HasPlant() or not valid(spot.PlantProxy) then error("this spot has no planted tree") end
        -- The 1.6 tree spot inherits FarmingPlot_BP's save-aware stage/progress setters.
        -- Never use the legacy crop replacement path, which clears the existing PlantProxy.
        local writable = false
        for _, f in ipairs(treeFields(obj, true)) do
            if f.id == id and f.editable then writable = true break end
        end
        if not writable then error("tree growth cannot be edited on this game build") end
        if kind == "stage" then
            local stage = stageOrdinal(value)
            if stage == nil then error("unknown growth stage") end
            spot:SetCurrentGrowthStage(stage, false)
        else
            spot:SetCurrentGrowthProgress(number(value, growthLimit(spot)))
            spot:SavePlot()
        end
        verifyField(treeFields(obj, true), id, value)
    end
    local function brewingAction(obj, active)
        if active == true then
            if obj.Server_DeactivateProcessing ~= nil then return "stop" end
        elseif active == false and obj.AttemptToActivateProcessing ~= nil and valid(ctx.getMyPlayer()) then
            -- CanProcess takes a by-reference error text and returns a boolean.
            local ok, allowed = pcall(function() return obj:CanProcess({}) end)
            if ok and allowed == true then return "start" end
        end
    end
    local function brewingFields(obj, host)
        local fields = { __forceArray = true }
        local active = obj.ProcessingActive
        if type(active) == "boolean" then
            table.insert(fields, field("mixing", "Brewing", active and "active" or "idle"))
            local action = host and brewingAction(obj, active)
            table.insert(fields, field("process", "Brew controls", "", "enum", action ~= nil and action ~= false,
                action and { action } or { __forceArray = true }))
        end
        local liquid = obj.LiquidContainerComponent
        if valid(liquid) then
            table.insert(fields, field("liquid", "Liquid type", liquid.CurrentLiquid_Type))
            table.insert(fields, field("liquid-level", "Liquid stored", liquid.Liquid_FillLevel))
        end
        local inventory = obj.BenchInventory
        local slots = valid(inventory) and inventory.CurrentInventory
        local output = obj.OutputInventoryID
        if slots and type(output) == "number" and output >= 0 and output < #slots then
            for index = 1, #slots do
                local id = index - 1
                local isOutput = id == output
                table.insert(fields, field("flask:" .. id, isOutput and "Output" or "Input " .. index, ctx.slotRowName(slots[index]), "item"))
            end
        end
        return fields
    end
    local function setBrewingProcess(obj, id, value)
        if id ~= "process" then error("this brewing field is read-only") end
        if value ~= "start" and value ~= "stop" then error("unknown brewing action") end
        if brewingAction(obj, obj.ProcessingActive) ~= value then error("the brewing station cannot " .. value .. " right now") end
        -- The parent processing bench owns authority, stock recipe consumption and replication.
        -- Never edit ProcessingTimestamp: it does not reset the game's independent latent timer.
        if value == "start" then obj:AttemptToActivateProcessing(ctx.getMyPlayer())
        else obj:Server_DeactivateProcessing() end
        if obj.ProcessingActive ~= (value == "start") then
            error("the brewing station did not " .. value .. "; refresh to see its current state")
        end
    end
    local function fieldsFor(feature, obj, host)
        local fields = { __forceArray = true }
        if feature == "garden-plots" then
            table.insert(fields, field("water", "Water stored", obj.Liquid_FillLevel, "integer", host, nil, capacity(obj)))
            for index, spot in pairs(spots(obj)) do
                table.insert(fields, field("fertilizer:" .. index, "Spot " .. (index + 1) .. " fertilizer",
                    spot.VisualFertilizeQuality, "integer", host, nil, 10000))
                if spot:HasPlant() then

                    -- The item-table row name (e.g. "Plant_Corn"), not a display label, so it
                    -- round-trips against cropRows the same way file-mode's crop field does.
                    local cropRow = valid(spot.PlantProxy) and text(spot.PlantProxy.ItemRow.RowName) or ""
                    table.insert(fields, field("crop:" .. index, "Spot " .. (index + 1) .. " crop", cropRow, "enum", host, cropRows))
                    table.insert(fields, field("stage:" .. index, "Spot " .. (index + 1) .. " stage", stageName(spot:GetCurrentGrowthStage()), "enum", host, stages))
                    table.insert(fields, field("growth:" .. index, "Spot " .. (index + 1) .. " growth", spot:GetCurrentGrowthProgress(), "integer", host, nil, 10000))
                end
            end
        elseif feature == "power-chairs" then
            table.insert(fields, field("charge", "Battery charge", charge(obj), "integer", host, nil, 200))
        elseif feature == "sconce-lamps" then
            table.insert(fields, field("on", "Lamp on", lampOn(obj), "bool", host))
        elseif feature == "teleporter-pads" then
            table.insert(fields, field("tag", "Tag", frequency(obj), "tag", host))
        elseif feature == "brewing-stations" then
            return brewingFields(obj, host)
        else
            local inv = obj.BenchInventory
            if inv and inv.CurrentInventory then
                for i = 1, math.min(4, #inv.CurrentInventory) do
                    -- The output (slot 4) is computed by the game's own mixing logic and stays
                    -- read-only here; the three inputs are host-editable "item" fields so the
                    -- editor can offer a picker instead of a plain text box.
                    local isOutput = i == 4
                    table.insert(fields, field("flask:" .. (i - 1), isOutput and "Output" or "Input " .. i,
                        ctx.slotRowName(inv.CurrentInventory[i]), "item", not isOutput and host))
                end
            end
            -- Round 90: placing inputs never starts a mix on its own - in game the player turns
            -- the valve, which runs the parent processing bench's AttemptToActivateProcessing
            -- (Deployed_ProcessingBench_ParentBP, per the game's own exports); ProcessingActive
            -- is its replicated "a mix is running" flag. Reported as a plain token the editor
            -- turns into words, so it can also offer the "start" action (see care.set).
            local okActive, active = pcall(function() return obj.ProcessingActive end)
            table.insert(fields, field("mixing", "Mixing", (okActive and active == true) and "active" or "idle"))
        end
        return fields
    end
    ctx.handlers["care.list"] = function(payload, respond)
        ctx.runOnGameThread(function()
            local feature = payload.featureId
            local class = classes[feature]
            if not class then error("unknown deployed care feature") end
            local entries = { __forceArray = true }
            local host = ctx.isHost()
            local seen = {}
            local function listClass(className)
                for _, obj in ipairs(ctx.findAll(className)) do
                    if valid(obj) then
                        local id = ctx.fullName(obj)
                        if id and not seen[id] then
                            seen[id] = true
                            -- Round 89: chemistry benches want to list closest-to-the-player first,
                            -- the same "nearby" convenience containers/dropped items already have -
                            -- x/y/z were never reported here before since none of these three
                            -- features previously needed a real world position.
                            local x, y, z = ctx.actorLocation(obj)
                            local tree = feature == "garden-plots" and isTreePlot(id)
                            table.insert(entries, { id = id, label = tree and "Tree garden plot" or ctx.classLabel(id),
                                fields = tree and treeFields(obj, host) or fieldsFor(feature, obj, host),
                                region = ctx.actorRegion(obj),
                                containerId = feature == "chemistry-benches" and id or nil, x = x, y = y, z = z })
                        end
                    end
                end
            end
            listClass(class)
            if feature == "garden-plots" then listClass(treePlotClass) end
            return { entries = entries, isHost = host }
        end, respond)
    end
    ctx.handlers["care.set"] = function(payload, respond)
        ctx.runOnGameThread(function()
            if not ctx.isHost() then error("only the host can change deployed objects") end
            local feature = payload.featureId
            local class = classes[feature]
            if not class then error("unknown deployed care feature") end
            local tree = feature == "garden-plots" and isTreePlot(payload.id)
            if tree then class = treePlotClass end
            local obj = payload.id and ctx.findByFullName(class, payload.id)
            if not valid(obj) then error("object not found (it may have been unloaded)") end
            local id, value = payload.fieldId, payload.value
            if tree then return setTreeField(obj, id, value)
            elseif feature == "brewing-stations" then return setBrewingProcess(obj, id, value)
            elseif feature == "garden-plots" then
                if id == "water" then
                    value = number(value, capacity(obj))
                    obj:Server_ModifyFillState(ctx.slotFields.get(obj.ChangeableData, "CurrentLiquid"), value, false, nil)
                else
                    local kind, index = tostring(id):match("^(%a+):(%d+)$")
                    local spot = index and spots(obj)[tonumber(index)]
                    if not spot then error("planting spot not found") end
                    if kind == "fertilizer" then
                        spot:SetPlantFertilized(number(value, 10000) / 1000, false)
                    elseif kind == "growth" then
                        if not spot:HasPlant() then error("this spot has no crop") end
                        spot:SetCurrentGrowthProgress(number(value, 10000))
                        spot:SavePlot()
                    elseif kind == "stage" then
                        if not spot:HasPlant() then error("this spot has no crop") end
                        local stage = stageOrdinal(value)
                        if stage == nil then error("unknown growth stage") end
                        spot:SetCurrentGrowthStage(stage, false)
                    elseif kind == "crop" then
                        if not spot:HasPlant() then error("this spot has no crop") end
                        local wanted = tostring(value)
                        local known = false
                        for _, row in ipairs(cropRows) do if row == wanted then known = true break end end
                        if not known then error("unknown crop: " .. wanted) end
                        local dataTable, name = ctx.resolveDataTableRow(ctx.itemTableGlobal, wanted)
                        -- Uproot the current plant before spawning a replacement, mirroring how
                        -- the game's own planting flow always pairs these two functions: a spot
                        -- that already HasPlant() keeps its old PlantProxy actor otherwise.
                        spot:ClearPlant()
                        -- A GlobalItemRowHandle (row name only) since Community Update 5; a
                        -- DataTableRowHandle, which needs its table, before.
                        local okType, handleType = pcall(function() return StaticFindObject("/Script/AbioticFactor.GlobalItemRowHandle") end)
                        local typed = okType and handleType ~= nil and handleType:IsValid()
                        local planted = spot:SetPlantFromItemData(typed and { RowName = name } or { DataTable = dataTable, RowName = name }, {}, false)
                        if planted ~= true then error("the game rejected the new crop") end
                        -- Fresh planting: reset back to the very start, same as file-mode edits.
                        spot:SetCurrentGrowthStage(0, false)
                        spot:SetCurrentGrowthProgress(0)
                        spot:SavePlot()
                    else error("unknown garden field") end
                end
            elseif feature == "power-chairs" and id == "charge" then
                value = number(value, 200)
                local component = obj.RechargeableComponent
                if not valid(component) then error("chair battery is unavailable") end
                component:Server_ModifyBattery(value - charge(obj), true)
            elseif feature == "sconce-lamps" and id == "on" then
                -- The lamp's own switch (what flicking it in game calls), saved as it changes.
                if type(value) ~= "boolean" then error("lamp state must be on or off") end
                obj:Server_ToggleLight(value, false)
            elseif feature == "teleporter-pads" and id == "tag" then
                -- The pad's own "Set New Location ID" (the real name has spaces), as choosing a tag on the pad does: it updates
                -- the saved tag and the game's list of where each tag leads.
                value = number(value, 100000)
                obj["Set New Location ID"](obj, tostring(value), true)
            elseif feature == "chemistry-benches" and id == "process" then
                -- The editor's "start mixing": the same AttemptToActivateProcessing(InteractCharacter)
                -- the valve interaction ends up calling, handed the local player's own character
                -- the way an in-person interaction would be. The bench itself decides whether the
                -- inputs make a recipe; its replicated ProcessingActive flag is the readback.
                if value ~= "start" then error("unknown mixing action") end
                local character = ctx.getMyPlayer()
                if not valid(character) then error("no local player character is loaded") end
                local okCall, callErr = pcall(function() obj:AttemptToActivateProcessing(character) end)
                if not okCall then error("could not start this bench on this game build: " .. tostring(callErr)) end
                local okActive, active = pcall(function() return obj.ProcessingActive end)
                if not (okActive and active == true) then
                    error("the bench did not start mixing - check that the inputs make a real recipe and the bench is powered")
                end
                return nil
            elseif feature == "chemistry-benches" then
                local kind, index = tostring(id):match("^(%a+):(%d+)$")
                if kind ~= "flask" then error("this field is read-only") end
                index = tonumber(index)
                if index == 3 then error("the output flask is computed by the game and cannot be set directly") end
                if index < 0 or index > 2 then error("bench slot not found") end
                local inv = obj.BenchInventory
                if not inv or not inv.CurrentInventory then error("this bench has no inventory") end
                local slot = inv.CurrentInventory[index + 1]
                if not slot then error("bench slot is unavailable; refresh and retry") end
                -- writeSlot's own contract (see prepareSlotWrite) rejects itemId = "Empty"/"None"
                -- outright and requires the explicit clear = true path to empty a slot instead.
                if value == nil or value == "" or value == "Empty" or value == "None" then
                    ctx.writeSlot(slot, { clear = true })
                    value = "Empty"
                else
                    ctx.writeSlot(slot, { itemId = value, stack = 1 })
                end
                pcall(function() inv:OnRep_CurrentInventory() end)
            else error("this field is read-only") end
            return verifyField(fieldsFor(feature, obj, true), id, value)
        end, respond)
    end
end
