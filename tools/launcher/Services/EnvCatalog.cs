using System.IO;
using System.Text;
using System.Text.Json;

namespace Razda4aLauncher.Services;

public sealed record SettingMeta(
    string Key,
    string Label,
    string Category,
    string Summary,
    string Impact,
    string DefaultValue,
    string[] AllowedValues
);

public sealed class CustomOverrides
{
    public bool VSync { get; set; }
    public bool AllowTearing { get; set; } = true;
    public bool HudlessFg { get; set; } = true;
    public bool OverlayEnabled { get; set; } = true;
    public string OverlayCorner { get; set; } = "top-right";
    public string FilePhysical { get; set; } = "auto";
    public bool ExperimentalCbv { get; set; }
    public int PipelineWorkers { get; set; } = 4;
    public int SubmitFrames { get; set; } = 2;
    public int JoinParts { get; set; } = 16;
    public bool HelperPriority { get; set; } = true;
    public bool PortDescriptors { get; set; } = true;
    public int ThinThreads { get; set; } = 4;
    public bool HeapRecheck { get; set; } = true;
    public int? PipelineWaitMs { get; set; }
    public bool LaneCore { get; set; }
    public bool Customized { get; set; }
}

public static class EnvCatalog
{
    public static readonly (string Key, string Title, string Blurb)[] Profiles =
    {
        ("balanced", "Balanced (Default, 12-16+ GB VRAM)", "Official 16 GB RAM / Auto-VRAM profile. Full safety shields, 4 pipeline workers, 4 thin threads."),
        ("low_commit", "Low-Commit NVMe (16 GB RAM / Small Pagefile)", "Forces VICTORY_FILE_PHYSICAL=1 to keep commit low. Recommended on NVMe SSDs only."),
        ("cbv_exp", "Max FPS Experimental (PORT_CBV)", "Enables experimental constant-buffer port (PORT_CBV=1, PLACE=1, SHADOW=2). Revert if graphical glitches occur."),
        ("safe", "Safe Mode (8-12 GB VRAM / Live-Budget Fit)", "Uses strict 8 GB texture budgets on smaller cards and the live DXGI tier policy on 12 GB cards. Pair with FG OFF when troubleshooting."),
        ("wave13_fps", "Wave 13 FPS Experimental (Opt-In)", "Balanced plus HEAP_RECHECK=0, PIPELINE_WAIT_MS=16, LANE_CORE=1. Run Warm Shaders first so pipelines are ready.")
    };

    public static readonly SettingMeta[] Metadata =
    {
        new("VICTORY_FIDELITYFX_FRAMEGEN", "AMD FidelityFX Frame Generation", "Display",
            "Interpolates one displayed frame between each native frame. Doubles displayed FPS while native FPS stays unchanged.",
            "Smoother motion; adds ~1 frame latency and ~300-400 MB VRAM. Turn OFF for pure native benchmarking or 8 GB VRAM troubleshooting.",
            "1", new[] { "0", "1" }),
        new("VICTORY_SKIP_INTRO", "Skip startup intro videos", "Startup",
            "Fast-forwards pre-roll Bink boot clips right to their last frame before 3D world rendering begins.",
            "Faster startup without touching game files. Automatically disables itself once the 3D world loads, leaving in-game videos untouched.",
            "0", new[] { "0", "1" }),
        new("VICTORY_VSYNC", "VSync", "Display",
            "Synchronizes presentation to monitor refresh rate.",
            "Reduces screen tearing at the cost of extra input latency; Safe Mode defaults VSync ON.",
            "0", new[] { "0", "1" }),
        new("VICTORY_ALLOW_TEARING", "Allow Tearing", "Display",
            "Permits DXGI_PRESENT_ALLOW_TEARING when VSync is off (lowest latency, VRR/FreeSync friendly).",
            "Minimal latency on FreeSync/VRR monitors.",
            "1", new[] { "0", "1" }),
        new("VICTORY_FRAMEGEN_HUDLESS", "HUD-less Frame Generation", "Display",
            "Passes the HUD-less backbuffer to FidelityFX Frame Generation to prevent UI ghosting.",
            "Sharper minimap and HUD text when Frame Generation is ON.",
            "1", new[] { "0", "1" }),
        new("VICTORY_PANEL", "F3 Performance Overlay", "Overlay",
            "Shows the built-in RAZDA4A XEN telemetry HUD (native/FG FPS, frame-time graph, GPU/VRAM/RAM/CPU). Toggle anytime with F3.",
            "Negligible overhead. The automatic shader-compilation banner appears whenever shaders compile even if F3 is hidden.",
            "1", new[] { "0", "1" }),
        new("VICTORY_PANEL_POS", "Overlay Corner", "Overlay",
            "Selects which screen corner holds the F3 overlay.",
            "Defaults to top-right so top-left quest text stays clear.",
            "top-right", new[] { "top-right", "top-left", "bottom-right", "bottom-left" }),
        new("VICTORY_FILE_PHYSICAL", "File-backed Physical Memory", "Memory",
            "Controls whether console physical memory backs onto a disk file instead of RAM commit (auto, 1=on, 0=off).",
            "Setting 1 (Low-Commit NVMe) cuts Windows commit usage dramatically on 16 GB RAM PCs. Avoid 1 on slow SATA/HDD drives.",
            "auto", new[] { "auto", "1", "0" }),
        new("VICTORY_PIPELINE_WORKERS", "Shader Pipeline Workers", "CPU",
            "Number of background worker threads compiling host D3D12 pipelines.",
            "4 is balanced on 6-core CPUs. Lowering to 2 slows shader compilation noticeably; pre-warm with Warm Shaders instead.",
            "4", new[] { "2", "4", "6" }),
        new("VICTORY_THIN_THREADS", "Command-List Translation Threads", "CPU",
            "Worker threads translating console draw lists in parallel.",
            "4 is default on 6-core CPUs; 6 may raise native FPS on 6C/12T or 8C+ CPUs.",
            "4", new[] { "4", "6", "8" }),
        new("VICTORY_JOIN_PARTS", "Joined List Parts", "CPU",
            "Controls how command list translation splits work across threads.",
            "16 is default; 12 is used in Safe Mode.",
            "16", new[] { "8", "12", "16" }),
        new("VICTORY_SUBMIT_FRAMES", "Max In-Flight Submit Frames", "CPU",
            "How many frames may be submitted ahead of the GPU.",
            "2 gives higher throughput; 1 reduces VRAM/latency in Safe Mode.",
            "2", new[] { "1", "2" }),
        new("VICTORY_HELPER_PRIORITY", "Below-Normal Helper Priority", "CPU",
            "Runs background workers at below-normal OS priority so main render threads stay responsive.",
            "Recommended ON on 6-core CPUs.",
            "1", new[] { "0", "1" }),
        new("VICTORY_PORT_DESCRIPTORS", "Descriptor Write Hooks (Port #2)", "CPU",
            "Intercepts console descriptor stores directly to avoid scanning full heaps.",
            "Major CPU win in dense city scenes. Disabled only in Safe Mode troubleshooting.",
            "1", new[] { "0", "1" }),
        new("VICTORY_HEAP_RECHECK", "Heap Recheck", "Experimental",
            "Re-checks descriptor heap entries for changes. Turning OFF (0) saves CPU in Wave 13 FPS profile.",
            "Part of Wave 13 FPS experimental profile.",
            "1", new[] { "1", "0" }),
        new("VICTORY_PIPELINE_WAIT_MS", "Per-Frame Pipeline Wait Budget (ms)", "Experimental",
            "How long a frame waits for an uncompiled pipeline before skipping the draw. Leave blank for default (500 ms), or 16 in Wave 13 FPS after warming shaders.",
            "Always run Warm Shaders first when using 16 ms so lighting shaders are already cached. Does NOT lower VICTORY_COMPUTE_WAIT_MS (stays 5000).",
            "", new[] { "", "16", "24", "100" }),
        new("VICTORY_LANE_CORE", "Pin Presenting Lane Core", "Experimental",
            "Pins the presenting/submitting lane thread to its own CPU core.",
            "Part of Wave 13 FPS experimental profile.",
            "0", new[] { "0", "1" }),
        new("VICTORY_PORT_CBV", "Experimental CBV Port", "Experimental",
            "Enables VICTORY_PORT_CBV=1, VICTORY_PORT_CBV_PLACE=1, VICTORY_PORT_CBV_SHADOW=2.",
            "Can increase FPS on some scenes; disable if you see missing geometry or crashes.",
            "0", new[] { "0", "1" })
    };

    public static Dictionary<string, string> BuildLaunchEnv(
        string rootDir,
        string gameDir,
        LauncherPrefs prefs,
        CustomOverrides? custom,
        double vramGb)
    {
        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["VICTORY_GAME_DIR"] = gameDir,
            ["VICTORY_CACHE_DIR"] = Path.Combine(rootDir, "cache"),
            ["VICTORY_DATA_DIR"] = Path.Combine(rootDir, "data"),
            ["VICTORY_FIDELITYFX_DIR"] = Path.Combine(rootDir, "fidelityfx"),
            ["VICTORY_LOG"] = "info",
            ["VICTORY_LOG_FILE"] = Path.Combine(rootDir, "logs", "last_run.log"),

            // Solved invariants — never quietly broken
            ["VICTORY_FSR_PC"] = "1",
            ["VICTORY_AMBIENT"] = "0.75",
            ["VICTORY_AMBIENT_AIR"] = "1.5",
            ["VICTORY_AMBIENT_REFLECT"] = "1.0",
            ["VICTORY_SCALAR_SPLITS"] = "0",
            ["VICTORY_COMPUTE_WAIT_MS"] = "5000",
            ["VICTORY_COMPUTE_LATE_WAIT_MS"] = "400",
            ["VICTORY_SKIP_PIPELINES"] = "240cb516c1af0bc3",

            // Frame Generation (independent checkbox)
            ["VICTORY_FIDELITYFX_FRAMEGEN"] = prefs.FrameGen ? "1" : "0",
            ["VICTORY_FRAMEGEN_AHEAD"] = "1",
            ["VICTORY_FRAMEGEN_HUDLESS"] = "1",
            ["VICTORY_ALLOW_TEARING"] = "1",
            ["VICTORY_VSYNC"] = "0",
            ["VICTORY_FRAME_INTERVAL_MS"] = "16.667",

            // Official Balanced 16 GB block (exact parity with RAZDA4A XEN.bat)
            ["VICTORY_HELPER_PRIORITY"] = "1",
            ["VICTORY_SUBMIT_FRAMES"] = "2",
            ["VICTORY_CARD_STEPS"] = "2",
            ["VICTORY_PLACED_ORDER"] = "1",
            ["VICTORY_FETCH_CHECK"] = "1",
            ["VICTORY_TEXTURE_NO_WAIT"] = "1",
            ["VICTORY_TEXTURE_LOOK_MS"] = "350",
            ["VICTORY_RELAY"] = "2",
            ["VICTORY_WIDE_BACK"] = "1",
            ["VICTORY_WIDE_SPIN"] = "100",
            ["VICTORY_CARD_REHASH_RUNS"] = "1",
            ["VICTORY_JOIN_COPIES"] = "1",
            ["VICTORY_JOIN_BARRIERS"] = "1",
            ["VICTORY_UP_QUEUE"] = "1",
            ["VICTORY_INDIRECT_WINDOW"] = "0",
            ["VICTORY_RELAY_COPY"] = "1",
            ["VICTORY_INDIRECT_BATCH"] = "1",
            ["VICTORY_MAP_THREADS"] = "1",
            ["VICTORY_CARD_AWAKE"] = "1",
            ["VICTORY_SHOW_AFTER"] = "1",
            ["VICTORY_KEEP_SHOWN"] = "2",
            ["VICTORY_TEXTURE_AWAY_MS"] = "10000",
            ["VICTORY_THIN"] = "1",
            ["VICTORY_THIN_THREADS"] = "4",
            ["VICTORY_LAND_THREADS"] = "3",
            ["VICTORY_LAND_SKIP"] = "1",
            ["VICTORY_JOIN_PARTS"] = "16",
            ["VICTORY_UPLOAD_AHEAD"] = "1",
            ["VICTORY_HOLES_ONCE"] = "30",
            ["VICTORY_FILE_CACHE"] = "1",
            ["VICTORY_WC_NO_BACK"] = "1",
            ["VICTORY_CLOSED_PLAN"] = "1",
            ["VICTORY_PORT_JOURNAL"] = "1",
            ["VICTORY_PORT_GUARD"] = "1",
            ["VICTORY_PORT_DESCRIPTORS"] = "1",
            ["VICTORY_SWEEP_ASYNC"] = "1",
            ["VICTORY_LIBRARY"] = "1",
            ["VICTORY_LIBRARY_STORE_LATER"] = "1",
            ["VICTORY_LIBRARY_SAVE_S"] = "60",
            ["VICTORY_PIPELINE_BOOK"] = "1",
            ["VICTORY_PIPELINE_WORKERS"] = "4",
            ["VICTORY_RESIDENCY"] = "1",
            ["VICTORY_SEGMENT_TIGHT"] = "92",
            ["VICTORY_STAGING_IDLE_MS"] = "1500",
            ["VICTORY_WINDOW_IDLE_MS"] = "2500",
            ["VICTORY_SCRATCH_SPARE_MB"] = "16",
            ["VICTORY_READ_KEEP_MB"] = "16",
            ["VICTORY_WAIT_RESIDENT"] = "textures",
            ["VICTORY_KEEP_FREED"] = "0",
            ["VICTORY_LIST_IDLE_MOST"] = "1024",
            ["VICTORY_LIST_IDLE_TRIM_S"] = "60",
            ["VICTORY_LATE_WAIT_LISTS"] = "160",
            ["VICTORY_BURY_LAG"] = "4",
            ["VICTORY_SNAPSHOT_POOL"] = "32",
            ["VICTORY_MEMORY_MAP"] = "0",
            ["VICTORY_FILE_PHYSICAL"] = "auto",
            ["VICTORY_STAGING_BAR"] = "0",
            ["VICTORY_SEND_BAR"] = "0",
            ["VICTORY_KBM_PC"] = "1",
            ["VICTORY_PANEL"] = "1",
            ["VICTORY_PANEL_POS"] = "top-right"
        };

        switch (prefs.Profile.ToLowerInvariant())
        {
            case "low_commit":
                env["VICTORY_FILE_PHYSICAL"] = "1";
                break;
            case "cbv_exp":
                env["VICTORY_PORT_CBV"] = "1";
                env["VICTORY_PORT_CBV_PLACE"] = "1";
                env["VICTORY_PORT_CBV_SHADOW"] = "2";
                break;
            case "safe":
                env["VICTORY_ALLOW_TEARING"] = "0";
                env["VICTORY_VSYNC"] = "1";
                env["VICTORY_HELPER_PRIORITY"] = "0";
                env["VICTORY_SUBMIT_FRAMES"] = "1";
                env["VICTORY_JOIN_PARTS"] = "12";
                env["VICTORY_PORT_DESCRIPTORS"] = "0";
                env["VICTORY_PIPELINE_WORKERS"] = "2";
                env["VICTORY_SEGMENT_TIGHT"] = "85";
                env["VICTORY_TEXTURE_KEEP_PERCENT"] = "40";
                // These tight values were measured for 8 GB cards. On larger
                // cards, let the runtime's live DXGI tier policy choose the
                // texture admission line and target reserve instead of carrying
                // the 8 GB ceiling into 12 GB sessions.
                var use8GbBudget = vramGb <= 8.5;
                env["VICTORY_TEXTURE_ROOM_PERCENT"] = use8GbBudget ? "65" : "auto";
                env["VICTORY_TEXTURE_STAGE_MB"] = "64";
                env["VICTORY_STAGING_MAX_MB"] = "96";
                env["VICTORY_STAGING_IDLE_MS"] = "1000";
                env["VICTORY_WINDOW_BUDGET_MB"] = "96";
                env["VICTORY_WINDOW_IDLE_MS"] = "2000";
                env["VICTORY_SEND_SPARE_MB"] = "24";
                env["VICTORY_CARD_BUFFERS_MIN_KB"] = "128";
                env["VICTORY_CARD_BUFFERS_MB"] = "768";
                env["VICTORY_CARD_ROOM_FOR_TARGETS_MB"] = use8GbBudget ? "2048" : "auto";
                env["VICTORY_LIST_IDLE_MOST"] = "128";
                env["VICTORY_LIST_IDLE_TRIM_S"] = "30";
                env["VICTORY_LATE_WAIT_LISTS"] = "128";
                env["VICTORY_SNAPSHOT_POOL"] = "24";
                env["VICTORY_FILE_PHYSICAL"] = "1";
                break;
            case "wave13_fps":
                env["VICTORY_HEAP_RECHECK"] = "0";
                env["VICTORY_PIPELINE_WAIT_MS"] = "16";
                env["VICTORY_LANE_CORE"] = "1";
                env["VICTORY_THIN_THREADS"] = "6";
                env["VICTORY_WC_KEEP_STORES"] = "1";
                break;
        }

        if (prefs.SkipIntro)
            env["VICTORY_SKIP_INTRO"] = "1";

        if (custom != null && custom.Customized)
        {
            env["VICTORY_VSYNC"] = custom.VSync ? "1" : "0";
            env["VICTORY_ALLOW_TEARING"] = custom.AllowTearing ? "1" : "0";
            env["VICTORY_FRAMEGEN_HUDLESS"] = custom.HudlessFg ? "1" : "0";
            env["VICTORY_PANEL"] = custom.OverlayEnabled ? "1" : "0";
            env["VICTORY_PANEL_POS"] = custom.OverlayCorner;
            env["VICTORY_FILE_PHYSICAL"] = custom.FilePhysical;
            env["VICTORY_PIPELINE_WORKERS"] = custom.PipelineWorkers.ToString();
            env["VICTORY_SUBMIT_FRAMES"] = custom.SubmitFrames.ToString();
            env["VICTORY_JOIN_PARTS"] = custom.JoinParts.ToString();
            env["VICTORY_HELPER_PRIORITY"] = custom.HelperPriority ? "1" : "0";
            env["VICTORY_PORT_DESCRIPTORS"] = custom.PortDescriptors ? "1" : "0";
            env["VICTORY_THIN_THREADS"] = custom.ThinThreads.ToString();
            env["VICTORY_HEAP_RECHECK"] = custom.HeapRecheck ? "1" : "0";
            if (custom.PipelineWaitMs.HasValue)
                env["VICTORY_PIPELINE_WAIT_MS"] = custom.PipelineWaitMs.Value.ToString();
            else
                env.Remove("VICTORY_PIPELINE_WAIT_MS");
            env["VICTORY_LANE_CORE"] = custom.LaneCore ? "1" : "0";

            if (custom.ExperimentalCbv)
            {
                env["VICTORY_PORT_CBV"] = "1";
                env["VICTORY_PORT_CBV_PLACE"] = "1";
                env["VICTORY_PORT_CBV_SHADOW"] = "2";
            }
            else
            {
                env.Remove("VICTORY_PORT_CBV");
                env.Remove("VICTORY_PORT_CBV_PLACE");
                env.Remove("VICTORY_PORT_CBV_SHADOW");
            }
        }

        // Re-assert hard safety invariants regardless of customizer state.
        env["VICTORY_SCALAR_SPLITS"] = "0";
        env["VICTORY_SKIP_PIPELINES"] = "240cb516c1af0bc3";
        env["VICTORY_COMPUTE_WAIT_MS"] = "5000";
        env["VICTORY_FSR_PC"] = "1";

        return env;
    }

    public static string ExportAsBat(Dictionary<string, string> env)
    {
        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("setlocal");
        sb.AppendLine("REM Exported by RAZDA4A XEN Launcher (UTF-8 no BOM)");
        sb.AppendLine("set \"ROOT=%~dp0\"");
        sb.AppendLine("if \"%ROOT:~-1%\"==\"\\\" set \"ROOT=%ROOT:~0,-1%\"");
        sb.AppendLine("call \"%ROOT%\\config.bat\"");
        sb.AppendLine("for /f \"delims==\" %%V in ('set VICTORY_ 2^>nul') do set \"%%V=\"");
        foreach (var kv in env.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (kv.Key.Equals("VICTORY_GAME_DIR", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine("set \"VICTORY_GAME_DIR=%GAME_DIR%\"");
            else if (kv.Key.Equals("VICTORY_CACHE_DIR", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine("set \"VICTORY_CACHE_DIR=%ROOT%\\cache\"");
            else if (kv.Key.Equals("VICTORY_DATA_DIR", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine("set \"VICTORY_DATA_DIR=%ROOT%\\data\"");
            else if (kv.Key.Equals("VICTORY_FIDELITYFX_DIR", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine("set \"VICTORY_FIDELITYFX_DIR=%ROOT%\\fidelityfx\"");
            else if (kv.Key.Equals("VICTORY_LOG_FILE", StringComparison.OrdinalIgnoreCase))
                sb.AppendLine("set \"VICTORY_LOG_FILE=%ROOT%\\logs\\last_run.log\"");
            else
                sb.AppendLine($"set \"{kv.Key}={kv.Value}\"");
        }
        sb.AppendLine("pushd \"%ROOT%\"");
        sb.AppendLine("start \"\" /WAIT /B \"%ROOT%\\RAZDA4A_XEN.exe\" run --console series-s \"%GAME_EXE%\" --execute");
        sb.AppendLine("popd");
        sb.AppendLine("pause");
        return sb.ToString();
    }

    public static void SaveCustomJson(string path, CustomOverrides custom)
    {
        var json = JsonSerializer.Serialize(custom, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json, new UTF8Encoding(false));
    }

    public static CustomOverrides? LoadCustomJson(string path)
    {
        var json = File.ReadAllText(path, Encoding.UTF8);
        var loaded = JsonSerializer.Deserialize<CustomOverrides>(json);
        if (loaded != null) loaded.Customized = true;
        return loaded;
    }
}
