using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace HeroPathAutoBuildAssignment.PrefabExtensions;

[PrefabExtension("CharacterDeveloper", "/Prefab/Window/Widget/Children")]
public class CharacterDeveloperPatchInsertTemplatesButton : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Child;

    public override int Index => int.MaxValue;

    [PrefabExtensionFileName] public string Content => "CharacterDeveloperTemplateControlsPatch";
}