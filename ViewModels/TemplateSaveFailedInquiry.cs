using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

internal static class TemplateSaveFailedInquiry
{
    public static void Show(IEnumerable<string> templateNames)
    {
        var text = new TextObject(
                "{=template_save_failed_text}These templates could not be saved: {TEMPLATE_NAMES}. Check that their files are not open in another program or read-only.")
            .SetTextVariable("TEMPLATE_NAMES", string.Join(", ", templateNames))
            .ToString();

        var inquiry = new InquiryData(
            titleText: new TextObject("{=template_save_failed_title}Template not saved").ToString(),
            text: text,
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: false,
            affirmativeText: GameTexts.FindText("str_ok").ToString(),
            negativeText: string.Empty,
            affirmativeAction: InformationManager.HideInquiry,
            negativeAction: null
        );
        InformationManager.ShowInquiry(inquiry);
    }
}