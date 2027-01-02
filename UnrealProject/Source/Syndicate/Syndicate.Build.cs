using UnrealBuildTool;

public class Syndicate : ModuleRules
{
    public Syndicate(ReadOnlyTargetRules Target) : base(Target)
    {
        PCHUsage = PCHUsageMode.UseExplicitOrSharedPCHs;
        PublicDependencyModuleNames.AddRange(new[]
        {
            "Core", "CoreUObject", "Engine", "InputCore", "NetCore", "UMG"
        });
    }
}
