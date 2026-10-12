using System.Diagnostics;
using Reloaded.Hooks.Definitions;
using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;
using Reloaded.Hooks.ReloadedII.Interfaces;
using Reloaded.Memory.SigScan.ReloadedII.Interfaces;
using Reloaded.Mod.Interfaces;
using p3ppc.autoAnalysis.Template;
using p3ppc.autoAnalysis.Configuration;

namespace p3ppc.autoAnalysis;

/// <summary>
/// Marks the enemies of a won battle as analysed by setting the game flag the navigator's analysis sets.
/// </summary>
public unsafe class Mod : ModBase // <= Do not Remove.
{
    // The navigator's analysis sets game flag 0x3240 + enemy id; enemy ids are below 0x150.
    private const int AnalysedFlag = 0x3240;
    private const int EnemyCount = 0x150;

    private readonly IReloadedHooks? _hooks;
    private readonly ILogger _logger;
    private Config _configuration;
    private readonly IModConfig _modConfig;

    private uint* _flags;
    private byte** _battle;
    private readonly HashSet<ushort> _defeated = new();
    private IHook<DefeatEnemyDelegate>? _defeatEnemyHook;
    private IHook<CreateBattleResultDelegate>? _createBattleResultHook;

    public Mod(ModContext context)
    {
        _hooks = context.Hooks;
        _logger = context.Logger;
        _configuration = context.Configuration;
        _modConfig = context.ModConfig;

        if (!context.ModLoader.GetController<IStartupScanner>().TryGetTarget(out var scanner))
        {
            Log("Unable to get the Reloaded SigScan controller");
            return;
        }
        var baseAddress = Process.GetCurrentProcess().MainModule!.BaseAddress;
        void Scan(string pattern, string name, Action<nint> found) => scanner.AddMainModuleScan(pattern, result =>
        {
            if (result.Found) found(baseAddress + result.Offset);
            else Log($"Unable to find {name}, enemies will not be analysed");
        });

        // Game flag check; loads the flag array with lea rax, [rip + disp32] at +0x2c.
        Scan("40 53 48 83 EC 20 8B D9 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 8B C3 99", "BitCheck",
            address => _flags = (uint*)(address + 0x33 + *(int*)(address + 0x2f)));
        // Awards a defeated enemy's experience and drop once (battle\btlefficacy.c); loads the battle context with
        // mov rcx, [rip + disp32] at +0x9e.
        Scan("40 57 48 83 EC 30 48 8B 05 ?? ?? ?? ?? 48 31 E0 48 89 44 24 28 48 89 CF 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 0F B7 47 1E 8A 0D ?? ?? ?? ?? 80 F1 49 84 C8 0F 84 ?? ?? ?? ?? 48 89 74 24 50 48 8B 77 38 80 BE A2 00 00 00 01 0F 85 ?? ?? ?? ?? B9 50 01 00 00 66 39 8E A4 00 00 00 72 ?? 8B 15 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 83 C2 0F E8 ?? ?? ?? ?? 0F B7 47 1E A8 20 0F 85 ?? ?? ?? ?? 66 83 C8 20 48 89 5C 24 48 66 89 47 1E 48 8B 8E E0 0C 00 00 E8 ?? ?? ?? ?? 89 C3 E8 ?? ?? ?? ?? 48 8B 0D",
            "DefeatEnemy", address =>
            {
                _battle = (byte**)(address + 0xa5 + *(int*)(address + 0xa1));
                _defeatEnemyHook = _hooks!.CreateHook<DefeatEnemyDelegate>(DefeatEnemy, address).Activate();
            });
        // Creates the battle result task after a won battle (battle\result\btlresult.c).
        Scan("48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 40 48 89 CB 48 89 D7 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 8B 15 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 83 C2 07 E8",
            "CreateBattleResult",
            address => _createBattleResultHook = _hooks!.CreateHook<CreateBattleResultDelegate>(CreateBattleResult, address).Activate());
    }

    // Defeated enemies leave the battle's enemy list, so remember them until the battle ends. target + 0x38 is the
    // enemy unit with its id at +0xa4; target + 0x1e gets 0x20 once the defeat is counted. Each battle allocates a
    // new context whose experience total at +0x11ac starts at 0.
    private void DefeatEnemy(byte* target)
    {
        if (*(int*)(*_battle + 0x11ac) == 0) _defeated.Clear();
        var counted = (*(ushort*)(target + 0x1e) & 0x20) != 0;
        _defeatEnemyHook!.OriginalFunction(target);
        if (!counted && (*(ushort*)(target + 0x1e) & 0x20) != 0)
            _defeated.Add(*(ushort*)(*(byte**)(target + 0x38) + 0xa4));
    }

    private nint CreateBattleResult(nint task, byte* result)
    {
        if (_configuration.AnalyseOnVictory && _flags != null)
        {
            foreach (var id in _defeated)
            {
                if (id >= EnemyCount) continue;
                var flag = AnalysedFlag + id;
                _flags[flag >> 5] |= 1u << (flag & 31);
            }
        }
        _defeated.Clear();
        return _createBattleResultHook!.OriginalFunction(task, result);
    }

    private void Log(string message) => _logger.WriteLine($"[{_modConfig.ModId}] {message}");

    private delegate void DefeatEnemyDelegate(byte* target);
    private delegate nint CreateBattleResultDelegate(nint task, byte* result);

    #region Standard Overrides
    public override void ConfigurationUpdated(Config configuration)
    {
        _configuration = configuration;
        Log("Config Updated: Applying");
    }
    #endregion

    #region For Exports, Serialization etc.
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider declaring as nullable.
    public Mod() { }
#pragma warning restore CS8618
    #endregion
}
