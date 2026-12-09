-- ============================================================================
-- Water-Breathing Longsword VFX - REFramework Companion Script (MHWilds)
-- ============================================================================
-- Purpose:
--   Monitors the local Longsword hunter's active Action transition (e.g.
--   app.Wp03Action.cKijinSlash1/2/3, cKijinKaiten, cKijinFumikomi, cIai...)
--   and triggers the Tier-2 sleek Water-Breathing ribbon wave
--   (Container 10, Element 4 -> 11_it03_001.efx Group_3) directly on the
--   hunter's ObjectEffectManager component.
--
--   Why Action-Transition instead of hooking Container 10 / Element 0?
--   In MHWilds, basic trails (11_pl_swordtrail_000.efx) are spawned by native
--   C++ Motion Sequence tracks that bypass managed requestEffect hooks.
--   Watching the hunter's Action transition guarantees reliable triggering on
--   Spirit Blade I-III, Spirit Step Slash, Spirit Roundslash, and Iai Slash!
-- ============================================================================

local MOD_NAME = "Water-Breathing LS"

local config = {
    enabled = true,
    element_id = 4,     -- 4 = Group_3 (Tier-2 sleek wave), 1 = Group_0 (full wave), 2 = Group_1
    delay_frames = 4,   -- Small frame delay so the wave aligns with the blade swing arc
    debug_log = false,
}

-- Matches Spirit Blade I-III, Spirit Step Slash, Spirit Roundslash, and Iai Slash
-- Verified from live MHWilds REFramework readout:
--   app.Wp03Action.cKijinSlash1 / cKijinSlash2 / cKijinSlash3 / cKijinKaiten
local TARGET_PATTERNS = {
    "kijin",        -- Spirit Blade I-III, Spirit Roundslash (cKijinKaiten), Spirit Step Slash
    "spirit",
    "kaiten",
    "iai",          -- Iai Slash
    "batto",        -- Iai draw slash
    "nuki",
    "fumikomi",     -- Spirit Step Slash
}

-- Explicitly excluded so Red-Gauge Crimson Slash (which already fires 0_ribbon)
-- and basic Triangle/Circle attacks (which use Tier-1 4_PLG_trail) do not double-trigger
local EXCLUDE_PATTERNS = {
    "crimson",
    "red",
    "tate",
    "overhead",
    "tsuki",
    "thrust",
    "kiriage",
    "rising",
    "fade",
    "ido",
    "kesa",
    "helm",
    "kabuto",
    "release",
    "specialsheathe",
    "noto",
    "sheathe",
}

local custom_actions = {}

local state = {
    hunter_found = false,
    last_action = "",
    last_triggered_action = "(none)",
    last_effect_result = "Ready",
    trigger_count = 0,
    pending_delay = -1,
    pending_action = "",
    red_gauge_cooldown = 0, -- Skips Tier-2 if native Red-Gauge Container 10 Element 1..3 just fired
}

-- Retrieves the local player's HunterCharacter instance
local function get_local_hunter()
    local ok, hunter = pcall(function()
        local pm = sdk.get_managed_singleton("app.PlayerManager")
        if not pm then return nil end
        local master = pm:call("getMasterPlayer()")
        if not master then return nil end
        local ch = nil
        pcall(function() ch = master:call("get_Character()") end)
        if not ch then pcall(function() ch = master:get_field("_Character") end) end
        return ch
    end)
    if ok and hunter then
        state.hunter_found = true
        return hunter
    end
    state.hunter_found = false
    return nil
end

-- Reads the full managed Action class name (e.g. "app.Wp03Action.cKijinSlash2")
local function get_action_name(hunter)
    if not hunter then return "" end
    local ok, name = pcall(function()
        local ac = nil
        pcall(function() ac = hunter:call("get_BaseActionController()") end)
        if not ac then pcall(function() ac = hunter:get_field("_BaseActionController") end) end
        if not ac then pcall(function() ac = hunter:call("get_ActionController()") end) end
        if not ac then pcall(function() ac = hunter:get_field("_ActionController") end) end
        if not ac then return "" end

        local act = nil
        pcall(function() act = ac:call("get_CurrentAction()") end)
        if not act then pcall(function() act = ac:get_field("_CurrentAction") end) end
        if not act then return "" end

        local td = act:get_type_definition()
        return td and td:get_full_name() or ""
    end)
    if ok and type(name) == "string" then return name end
    return ""
end

-- Returns true only for Longsword Spirit Blade / Roundslash / Iai Slash actions
local function is_target_ls_action(action_name)
    if not action_name or action_name == "" then return false end
    if custom_actions[action_name] then return true end

    local lower = string.lower(action_name)
    -- Restrict to Longsword weapon actions (Wp03) unless user whitelisted it
    if not string.find(lower, "wp03", 1, true) then
        return false
    end

    for _, ex in ipairs(EXCLUDE_PATTERNS) do
        if string.find(lower, ex, 1, true) then
            return false
        end
    end
    for _, pat in ipairs(TARGET_PATTERNS) do
        if string.find(lower, pat, 1, true) then
            return true
        end
    end
    return false
end

-- Creates a via.effect.script.EffectID ValueType for (ContainerID, ElementID)
local function make_effect_id(container_id, element_id)
    local ok, id_obj = pcall(function()
        local td = sdk.find_type_definition("via.effect.script.EffectID")
        if not td then return nil end
        local inst = ValueType.new(td)
        inst:set_field("ContainerID", container_id)
        inst:set_field("ElementID", element_id)
        return inst
    end)
    if ok then return id_obj end
    return nil
end

-- Finds the ObjectEffectManager component on the local hunter's GameObject and
-- spawns Container 10 / Element config.element_id (11_it03_001.efx Group_3)
local function trigger_water_wave(hunter, reason)
    if not hunter then return false end
    local ok, result = pcall(function()
        local go = hunter:call("get_GameObject()")
        if not go then return "No GameObject" end

        local mgr = nil
        local t1 = sdk.typeof("via.effect.script.ObjectEffectManager")
        if t1 then mgr = go:call("getComponent(System.Type)", t1) end
        if not mgr then
            local t2 = sdk.typeof("via.effect.script.ObjectEffectManager2")
            if t2 then mgr = go:call("getComponent(System.Type)", t2) end
        end
        if not mgr then return "No ObjectEffectManager on Hunter" end

        local eff_id = make_effect_id(10, config.element_id)
        if not eff_id then return "Failed to create EffectID" end

        mgr:call("requestEffect(via.effect.script.EffectID)", eff_id)
        return "OK (10/" .. tostring(config.element_id) .. ")"
    end)

    if ok and type(result) == "string" and string.sub(result, 1, 2) == "OK" then
        state.trigger_count = state.trigger_count + 1
        state.last_triggered_action = reason
        state.last_effect_result = result
        if config.debug_log then
            log.info(string.format("[%s] Spawned 10/%d for %s", MOD_NAME, config.element_id, reason))
        end
        return true
    else
        state.last_effect_result = tostring(result)
        return false
    end
end

-- Lightweight hook to detect when native Red-Gauge Container 10 Element 1..3 already fired
-- so we don't stack Tier-2 on top of Red-Gauge Tier-3 waves
local function install_red_gauge_detector()
    local td = sdk.find_type_definition("via.effect.script.ObjectEffectManager")
    if not td then return end
    for _, m in ipairs(td:get_methods()) do
        if m:get_name() == "requestEffect" then
            local params = m:get_param_types()
            if params and #params >= 1 and params[1]:get_full_name() == "via.effect.script.EffectID" then
                pcall(function()
                    sdk.hook(m, function(args)
                        local eff_id = sdk.to_valuetype(args[3], "via.effect.script.EffectID")
                        if not eff_id then return end
                        local cid, eid = nil, nil
                        pcall(function()
                            cid = eff_id:get_field("ContainerID")
                            eid = eff_id:get_field("ElementID")
                        end)
                        if cid == 10 and (eid == 1 or eid == 2 or eid == 3 or eid == 7) then
                            state.red_gauge_cooldown = 15
                        end
                    end, function(retval) return retval end)
                end)
                break
            end
        end
    end
end

install_red_gauge_detector()

-- Main per-frame action-transition watcher (ultra-lightweight string compare)
re.on_frame(function()
    if not config.enabled then return end
    if state.red_gauge_cooldown > 0 then
        state.red_gauge_cooldown = state.red_gauge_cooldown - 1
    end

    local hunter = get_local_hunter()
    if not hunter then return end

    -- Fire delayed wave if a Spirit/Iai slash started a few frames ago
    if state.pending_delay >= 0 then
        if state.pending_delay == 0 then
            if state.red_gauge_cooldown == 0 then
                trigger_water_wave(hunter, state.pending_action)
            end
            state.pending_delay = -1
            state.pending_action = ""
        else
            state.pending_delay = state.pending_delay - 1
        end
    end

    local act = get_action_name(hunter)
    if act ~= "" and act ~= state.last_action then
        state.last_action = act
        if is_target_ls_action(act) then
            state.pending_delay = config.delay_frames
            state.pending_action = act
        end
    end
end)

-- REFramework Script Generated UI
re.on_draw_ui(function()
    if imgui.tree_node(MOD_NAME) then
        local changed, val = imgui.checkbox("Enabled (Spirit Blade I-III / Roundslash / Iai Slash)", config.enabled)
        if changed then config.enabled = val end

        local c_del, new_del = imgui.slider_int("Swing Sync Delay (frames)", config.delay_frames, 0, 15)
        if c_del then config.delay_frames = new_del end

        local items = { "Tier-2 Sleek Wave (Element 4 / Group_3)", "Tier-3 Full Wave (Element 1 / Group_0)", "Heavy Wave (Element 2 / Group_1)" }
        local idx = (config.element_id == 4 and 1) or (config.element_id == 1 and 2) or 3
        local c_idx, new_idx = imgui.combo("Wave Style", idx, items)
        if c_idx then
            config.element_id = (new_idx == 1 and 4) or (new_idx == 2 and 1) or 2
        end

        local c_dbg, v_dbg = imgui.checkbox("Log triggers to reframework.log", config.debug_log)
        if c_dbg then config.debug_log = v_dbg end

        imgui.separator()
        imgui.text("Hunter: " .. (state.hunter_found and "Found" or "Not found") .. " | Last Spawn: " .. state.last_effect_result)
        imgui.text("Current Action: " .. (state.last_action ~= "" and state.last_action or "(none)"))
        imgui.text("Last Triggered: " .. state.last_triggered_action)
        imgui.text("Water Waves Triggered: " .. tostring(state.trigger_count))

        if imgui.button("Test Trigger Wave Now") then
            local hunter = get_local_hunter()
            trigger_water_wave(hunter, "Manual Test")
        end
        imgui.same_line()
        if state.last_action ~= "" and imgui.button("Whitelist Current Action") then
            custom_actions[state.last_action] = true
        end

        imgui.tree_pop()
    end
end)
