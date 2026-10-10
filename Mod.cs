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
        // Creates the battle result task after a won battle (battle\result\btlresult.c).
        Scan("48 89 5C 24 08 48 89 74 24 10 57 48 83 EC 40 48 89 CB 48 89 D7 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 8B 15 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? 83 C2 07 E8",
            "CreateBattleResult",
            address => _createBattleResultHook = _hooks!.CreateHook<CreateBattleResultDelegate>(CreateBattleResult, address).Activate());
    }

    // result is the battle context + 0x11a8; the context's unit list starts at +0x1c0 and links through +0xce8.
    // Each unit is an enemy when +0xa2 is 1, with its enemy id at +0xa4.
    private nint CreateBattleResult(nint task, byte* result)
    {
        if (_configuration.AnalyseOnVictory && _flags != null)
        {
            var battle = result - 0x11a8;
            for (var unit = *(byte**)(battle + 0x1c0); unit != null; unit = *(byte**)(unit + 0xce8))
            {
                var id = *(ushort*)(unit + 0xa4);
                if (unit[0xa2] != 1 || id >= EnemyCount) continue;
                var flag = AnalysedFlag + id;
                _flags[flag >> 5] |= 1u << (flag & 31);
            }
        }
        return _createBattleResultHook!.OriginalFunction(task, result);
    }

    private void Log(string message) => _logger.WriteLine($"[{_modConfig.ModId}] {message}");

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
