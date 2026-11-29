using Bannerlord.UIExtenderEx.Prefabs2;
using Bannerlord.UIExtenderEx.Attributes;

namespace HeroPathAutoBuildAssignment.PrefabExtensionInsertPatch;

[PrefabExtension("CharacterDeveloper", "/Prefab/Window/Widget/Children")]
public class CharacterDeveloperPatchInsertTemplatesButton : Bannerlord.UIExtenderEx.Prefabs2.PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Child;

    public override int Index => int.MaxValue;

    [PrefabExtensionFileName]
    public string Content => "CharacterDeveloperTemplateControlsPatch";
}