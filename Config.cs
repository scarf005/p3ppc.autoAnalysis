using System.ComponentModel;
using p3ppc.autoAnalysis.Template.Configuration;

namespace p3ppc.autoAnalysis.Configuration;

public class Config : Configurable<Config>
{
    [DisplayName("Analyse On Victory")]
    [Description("Marks every enemy in a battle you win as fully analysed.")]
    [DefaultValue(true)]
    public bool AnalyseOnVictory { get; set; } = true;
}

/// <summary>
/// Allows you to override certain aspects of the configuration creation process (e.g. create multiple configurations).
/// Override elements in <see cref="ConfiguratorMixinBase"/> for finer control.
/// </summary>
public class ConfiguratorMixin : ConfiguratorMixinBase
{
}
