using UnrealBuildTool;

public class SyndicateTarget : TargetRules
{
    public SyndicateTarget(TargetInfo Target) : base(Target)
    {
        Type = TargetType.Game;
        DefaultBuildSettings = BuildSettingsVersion.V5;
        ExtraModuleNames.Add("Syndicate");
    }
}
