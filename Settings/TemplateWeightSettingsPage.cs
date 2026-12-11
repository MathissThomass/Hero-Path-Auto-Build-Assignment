using System.Collections.Generic;
using System.ComponentModel;
using HeroPathAutoBuildAssignment.Data;
using MCM.Abstractions.Base;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Common;
using TaleWorlds.Localization;

namespace HeroPathAutoBuildAssignment.Settings;

internal static class TemplateWeightSettingsPage
{
    private const string PageId = "HeroPathTemplateWeights";
    private const string WeightIdPrefix = "weight_";
    private const string PercentageIdPrefix = "percentage_";
    private static FluentGlobalSettings? _registeredPage;

    private static string DisplayName =>
        "Hero's Path - " + new TextObject("{=template_weights_page_title}Template clan needs weights");

    // A fluent page cannot gain or lose properties once built: it is rebuilt whenever the template list changes.
    public static void Rebuild(List<string> templateNames)
    {
        _registeredPage?.Unregister();
        _registeredPage = null;

        if (templateNames.Count == 0)
        {
            return;
        }

        var pageBuilder = BaseSettingsBuilder.Create(PageId, DisplayName);
        if (pageBuilder == null)
        {
            return;
        }

        // No MCM format: TemplateWeightStore is the only persistence, an MCM file would overwrite it on registration.
        _registeredPage = pageBuilder
            .SetFolderName("Hero's Path")
            .SetFormat("none")
            .CreateGroup(HeroPathSettings.AutoTemplateAssignGroupName,
                groupBuilder => AddTemplateProperties(groupBuilder, templateNames))
            .BuildAsGlobal();

        _registeredPage.PropertyChanged += OnPagePropertyChanged;
        _registeredPage.Register();
    }

    private static void AddTemplateProperties(ISettingsPropertyGroupBuilder groupBuilder, List<string> templateNames)
    {
        // TemplateOrderStore stores the order as displayed bottom-to-top in the Template Manager:
        // the MCM order is inverted so that the manager's first template appears first here.
        for (int i = 0; i < templateNames.Count; i++)
        {
            var templateName = templateNames[i];
            var sliderOrder = (templateNames.Count - 1 - i) * 2;

            groupBuilder.AddInteger(WeightIdPrefix + templateName, templateName,
                TemplateWeightStore.MinWeight, TemplateWeightStore.MaxWeight,
                new ProxyRef<int>(() => TemplateWeightStore.GetWeight(templateName),
                    weight => ChangeWeight(templateName, weight, templateNames)),
                sliderBuilder => sliderBuilder.SetOrder(sliderOrder).SetRequireRestart(false));

            // MCM sliders only accept a static value format: the percentage needs its own read-only text field.
            groupBuilder.AddText(PercentageIdPrefix + templateName, $"{templateName} (%)",
                new ProxyRef<string>(() => FormatPercentage(templateName, templateNames), _ => { }),
                textBuilder => textBuilder.SetOrder(sliderOrder + 1).SetRequireRestart(false));
        }
    }

    private static void ChangeWeight(string templateName, int weight, List<string> templateNames)
    {
        TemplateWeightStore.SetWeight(templateName, weight);

        foreach (var refreshedTemplateName in templateNames)
        {
            _registeredPage?.OnPropertyChanged(PercentageIdPrefix + refreshedTemplateName);
        }
    }

    private static string FormatPercentage(string templateName, List<string> templateNames)
    {
        return $"{TemplateWeightStore.GetPercentage(templateName, templateNames):0.#} %";
    }

    // Written only on "Done", so that "Cancel" leaves the file untouched.
    private static void OnPagePropertyChanged(object sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName == BaseSettings.SaveTriggered)
        {
            TemplateWeightStore.Save();
        }
    }
}