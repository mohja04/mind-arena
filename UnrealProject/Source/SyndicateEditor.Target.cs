using UnrealBuildTool;

public class SyndicateEditorTarget : TargetRules
{
    public SyndicateEditorTarget(TargetInfo Target) : base(Target)
    {
        Type = TargetType.Editor;
        DefaultBuildSettings = BuildSettingsVersion.V5;
        ExtraModuleNames.Add("Syndicate");
    }
}
