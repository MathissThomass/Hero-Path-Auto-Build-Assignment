using System.Collections.Generic;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels.Inquiries;

internal static class TemplateFileErrorInquiry
{
    public static void Show(IEnumerable<string> templateNames)
    {
        var text = new TextObject(
                "{=template_file_error_text}The template files could not be modified: {TEMPLATE_NAMES}. Check that they are not open in another program or set to read-only.")
            .SetTextVariable("TEMPLATE_NAMES", string.Join(", ", templateNames))
            .ToString();

        var inquiry = new InquiryData(
            titleText: new TextObject("{=template_file_error_title}Template file error").ToString(),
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