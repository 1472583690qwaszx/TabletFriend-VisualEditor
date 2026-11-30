using System.Numerics;
using TabletFriend.Data;
using TabletFriend.Editor;
using Xunit;

namespace TabletFriend.Tests;

public sealed class LayoutYamlTests
{
    [Fact]
    public void RoundTripPreservesOrderAndAllButtonProperties()
    {
        var data = new LayoutData
        {
            LayoutWidth = 6,
            ButtonSize = 42,
            Margin = 5,
            MinOpacity = "0.25",
            MaxOpacity = "0.95",
            App = "krita*",
            Buttons = new Dictionary<string, ButtonData>
            {
                ["first"] = new ButtonData
                {
                    Action = "ctrl+shift+z",
                    Text = "Redo\\nnow",
                    Icon = "redo",
                    IconStretch = StretchData.Fit,
                    Size = "2,1",
                    Style = "accent",
                    Visibility = ButtonVisibility.Docked_Right,
                    Font = "Segoe UI",
                    FontSize = 18,
                    FontWeight = 700
                },
                ["space"] = new ButtonData
                {
                    Spacer = true,
                    Size = "1,2",
                    Visibility = ButtonVisibility.Undocked
                },
                ["batch"] = new ButtonData
                {
                    Actions = new[] { "type hello", "wait 100", "enter" },
                    Text = "Sequence"
                }
            }
        };

        var yaml = LayoutYaml.Serialize(data);
        var loaded = LayoutYaml.Deserialize(yaml);

        Assert.Equal(new[] { "first", "space", "batch" }, loaded.Buttons.Keys.ToArray());
        Assert.Equal(6, loaded.LayoutWidth);
        Assert.Equal(42, loaded.ButtonSize);
        Assert.Equal(5, loaded.Margin);
        Assert.Equal("0.25", loaded.MinOpacity);
        Assert.Equal("0.95", loaded.MaxOpacity);
        Assert.Equal("krita*", loaded.App);

        var first = loaded.Buttons["first"];
        Assert.Equal("ctrl+shift+z", first.Action);
        Assert.Equal("Redo\\nnow", first.Text);
        Assert.Equal("redo", first.Icon);
        Assert.Equal(StretchData.Fit, first.IconStretch);
        Assert.Equal("2,1", first.Size);
        Assert.Equal("accent", first.Style);
        Assert.Equal(ButtonVisibility.Docked_Right, first.Visibility);
        Assert.Equal("Segoe UI", first.Font);
        Assert.Equal(18, first.FontSize);
        Assert.Equal(700, first.FontWeight);
        Assert.True(loaded.Buttons["space"].Spacer);
        Assert.Equal(new[] { "type hello", "wait 100", "enter" }, loaded.Buttons["batch"].Actions);

        Assert.Contains("layout_width:", yaml);
        Assert.Contains("icon_stretch:", yaml);
        Assert.Contains("font_size:", yaml);
        Assert.DoesNotContain("actions: null", yaml);
    }

    [Fact]
    public void ReorderingButtonsSurvivesSerialization()
    {
        var data = LayoutYaml.Deserialize(@"
layout_width: 3
buttons:
  undo:
    action: ctrl+z
  redo:
    action: ctrl+y
  copy:
    action: ctrl+c
");

        var reordered = new LayoutData
        {
            LayoutWidth = data.LayoutWidth,
            Buttons = new Dictionary<string, ButtonData>
            {
                ["copy"] = data.Buttons["copy"],
                ["undo"] = data.Buttons["undo"],
                ["redo"] = data.Buttons["redo"]
            }
        };

        var loaded = LayoutYaml.Deserialize(LayoutYaml.Serialize(reordered));
        Assert.Equal(new[] { "copy", "undo", "redo" }, loaded.Buttons.Keys.ToArray());
        Assert.Equal("ctrl+c", loaded.Buttons["copy"].Action);
    }

    [Fact]
    public void SaveReplacesFileAndCreatesBackup()
    {
        var directory = Path.Combine(Path.GetTempPath(), "TabletFriendTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "default.yaml");
        try
        {
            File.WriteAllText(path, "buttons:\n  old:\n    action: ctrl+z\n");
            var data = new LayoutData
            {
                LayoutWidth = 4,
                Buttons = new Dictionary<string, ButtonData>
                {
                    ["new"] = new ButtonData { Action = "ctrl+y", Text = "New" }
                }
            };

            LayoutYaml.Save(path, data);

            Assert.Contains("old:", File.ReadAllText(path + ".bak"));
            Assert.False(File.Exists(path + ".editor-tmp"));
            var loaded = LayoutYaml.Load(path);
            Assert.Equal(new[] { "new" }, loaded.Buttons.Keys.ToArray());
            Assert.Equal("ctrl+y", loaded.Buttons["new"].Action);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void EmptyLayoutCanBeEditedAndSaved()
    {
        var loaded = LayoutYaml.Deserialize(LayoutYaml.Serialize(new LayoutData
        {
            LayoutWidth = 4,
            Buttons = new Dictionary<string, ButtonData>()
        }));

        Assert.NotNull(loaded.Buttons);
        Assert.Empty(loaded.Buttons);
        Assert.Equal(4, loaded.LayoutWidth);
    }

    [Fact]
    public void BundledLayoutsRoundTripWithoutChangingData()
    {
        var layoutsDirectory = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "../../../../TabletFriend/files/layouts"));
        var files = Directory.GetFiles(layoutsDirectory, "*.yaml");
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            var firstPass = LayoutYaml.Serialize(LayoutYaml.Load(file));
            var secondPass = LayoutYaml.Serialize(LayoutYaml.Deserialize(firstPass));
            Assert.Equal(firstPass, secondPass);
        }
    }

    [Fact]
    public void InvalidEmptyYamlHasUsefulError()
    {
        Assert.Throws<FormatException>(() => LayoutYaml.Deserialize(" \r\n"));
    }
}

public sealed class PackerTests
{
    [Fact]
    public void PackUsesOriginalFlowLayoutRules()
    {
        var sizes = new[]
        {
            new Vector2(2, 1),
            new Vector2(1, 1),
            new Vector2(1, 1),
            new Vector2(1, 2)
        };

        var positions = Packer.Pack(sizes, 3);

        Assert.Equal(new Vector2(0, 0), positions[0]);
        Assert.Equal(new Vector2(2, 0), positions[1]);
        Assert.Equal(new Vector2(0, 1), positions[2]);
        Assert.Equal(new Vector2(1, 1), positions[3]);
        Assert.Equal(new Vector2(3, 3), Packer.GetSize(positions, sizes));
    }

    [Fact]
    public void PackHandlesEmptyLayout()
    {
        var positions = Packer.Pack(Array.Empty<Vector2>(), 4);
        Assert.Empty(positions);
        Assert.Equal(Vector2.Zero, Packer.GetSize(positions, Array.Empty<Vector2>()));
    }
}
