using System;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels.Inquiries;

internal static class TemplateConfirmInquiry
{
    public static void Show(string title, string text, string affirmativeText, Action onConfirmed)
    {
        var inquiry = new InquiryData(
            titleText: title,
            text: text,
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            affirmativeText: affirmativeText,
            negativeText: new TextObject("{=3CpNUnVl}Cancel").ToString(),
            affirmativeAction: onConfirmed,
            negativeAction: InformationManager.HideInquiry
        );
        InformationManager.ShowInquiry(inquiry);
    }
}