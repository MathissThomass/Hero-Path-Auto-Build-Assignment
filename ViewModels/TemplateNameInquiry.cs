using System;
using HeroPathAutoBuildAssignment.Utils;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels;

internal static class TemplateNameInquiry
{
    public static void Show(Action<string> onNameConfirmed, string defaultName = "")
    {
        var textInquiry = new TextInquiryData(
            titleText: new TextObject("{=new_template_inquiry_title}Enter the template name").ToString(),
            text: new TextObject("{=new_template_inquiry_text}New template name :").ToString(),
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            affirmativeText: GameTexts.FindText("str_done", null).ToString(),
            negativeText: GameTexts.FindText("str_cancel", null).ToString(),
            affirmativeAction: onNameConfirmed,
            negativeAction: InformationManager.HideInquiry,
            textCondition: TemplateSaveManager.ValidateNewTemplateName,
            defaultInputText: defaultName);
        InformationManager.ShowTextInquiry(textInquiry);
    }
}