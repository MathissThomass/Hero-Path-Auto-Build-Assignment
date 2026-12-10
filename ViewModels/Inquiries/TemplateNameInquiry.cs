using System;
using System.Collections.Generic;
using System.Linq;
using HeroPathAutoBuildAssignment.Data;
using HeroPathAutoBuildAssignment.Models;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.ViewModels.Inquiries;

internal static class TemplateNameInquiry
{
    public static void Show(Action<string> onNameConfirmed, TemplateManagerCharacter namedTemplate,
        IEnumerable<TemplateManagerCharacter> allTemplates, string defaultName = "")
    {
        var textInquiry = new TextInquiryData(
            titleText: new TextObject("{=new_template_inquiry_title}Enter the template name").ToString(),
            text: new TextObject("{=new_template_inquiry_text}New template name :").ToString(),
            isAffirmativeOptionShown: true,
            isNegativeOptionShown: true,
            affirmativeText: GameTexts.FindText("str_done").ToString(),
            negativeText: GameTexts.FindText("str_cancel").ToString(),
            affirmativeAction: onNameConfirmed,
            negativeAction: InformationManager.HideInquiry,
            textCondition: templateName => TemplateSaveManager.ValidateNewTemplateName(templateName,
                IsUsedByOtherTemplate(templateName, namedTemplate, allTemplates)),
            defaultInputText: defaultName);
        InformationManager.ShowTextInquiry(textInquiry);
    }

    // Case is ignored because template names become file names, and unsaved templates have no file yet.
    private static bool IsUsedByOtherTemplate(string templateName, TemplateManagerCharacter namedTemplate,
        IEnumerable<TemplateManagerCharacter> allTemplates)
    {
        return allTemplates.Any(template => template != namedTemplate &&
                                            string.Equals(template.Name, templateName,
                                                StringComparison.OrdinalIgnoreCase));
    }
}