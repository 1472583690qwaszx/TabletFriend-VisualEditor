using TabletFriend.Editor;
using Xunit;

namespace TabletFriend.Tests;

public sealed class LocalizationTests
{
    [Fact]
    public void BuiltInButtonTextAndMultilineLabelsAreTranslated()
    {
        Assert.Equal("撤销", Localization.ButtonText("undo"));
        Assert.Equal("蓝牙按钮\\n单击", Localization.ButtonText("bluetooth button\\nsingle click"));
        Assert.Equal("默认\\n布局", Localization.ButtonText("Default\\nlayout"));
        Assert.Equal("我的自定义文字", Localization.ButtonText("我的自定义文字"));
        Assert.Equal("custom label", Localization.ButtonText("custom label"));
    }

    [Fact]
    public void BuiltInLayoutAndThemeNamesAreTranslatedWithoutRenamingFiles()
    {
        Assert.Equal("默认", Localization.LayoutDisplayName("default.yaml"));
        Assert.Equal("画图", Localization.LayoutDisplayName("paint"));
        Assert.Equal("Photoshop", Localization.LayoutDisplayName("Photoshop.yaml"));
        Assert.Equal("my layout", Localization.LayoutDisplayName("my_layout"));
        Assert.Equal("极光", Localization.ThemeDisplayName("aurora.yaml"));
        Assert.Equal("custom", Localization.ThemeDisplayName("custom"));
    }

    [Fact]
    public void EveryBundledButtonLabelHasATranslationOrIsAnIntentionalKeyLabel()
    {
        var layoutsDirectory = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "../../../../TabletFriend/files/layouts"));
        var intentionalKeyLabels = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Esc", "K" };
        var checkedLabels = 0;

        foreach (var file in Directory.GetFiles(layoutsDirectory, "*.yaml"))
        {
            var layout = LayoutYaml.Load(file);
            foreach (var button in layout.Buttons.Values)
            {
                if (string.IsNullOrWhiteSpace(button.Text) || intentionalKeyLabels.Contains(button.Text))
                {
                    continue;
                }
                Assert.NotEqual(button.Text, Localization.ButtonText(button.Text));
                checkedLabels += 1;
            }
        }

        Assert.True(checkedLabels > 100, $"Expected to check all bundled labels, checked {checkedLabels}.");
    }
}
