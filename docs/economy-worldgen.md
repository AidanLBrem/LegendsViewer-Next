# World-generation inheritance: verification probe

The ongoing inheritance script currently uses a game-day timer and save-specific state. It is not enabled for world generation automatically. DFHack's Core.cpp recognizes a world by its region data; LuaTools.cpp schedules day/tick timers against world.frame_counter. Frame timers can run without a loaded world. None of this establishes that callbacks occur between historical simulation steps or that a save's persistent data is initialized throughout generation.

Install scripts/economy-worldgen-probe.lua into dfhack-config/scripts/ and copy tools/dfhack/dfhack-economy-probe.init into dfhack-config/init/. Restart DFHack, then generate a disposable test world. Alternatively run economy-worldgen-probe start from the title screen before generation.

The probe observes the new-region viewscreen, DFHack world-loaded flag, calendar, frame counter, historical figure and event counts, and newly appended historical death events (bounded scan). It changes no game memory or save records. Check console output for samples over multiple historical years and nonzero new_deaths. The probe only observes callbacks at frame boundaries; fast generation may advance multiple years between them. If it stops or records nothing, the hook or current viewscreen definition needs investigation. Remove the startup init file and run economy-worldgen-probe stop to disable.

If the probe shows timely death detection, the next step is a dedicated generation-session scheduler using generation-local state, processing deaths chronologically between native history updates, and preserving progress only when a world is accepted. Discard/retry must reset all session state; no retroactive backfill may overlap settled estates. Do not enable account mutation during generation before this is tested.

Source: https://github.com/DFHack/dfhack/blob/develop/library/Core.cpp and https://github.com/DFHack/dfhack/blob/develop/library/LuaTools.cpp; https://docs.dfhack.org/en/stable/docs/Core.html.
