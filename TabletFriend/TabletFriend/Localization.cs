using System;
using System.Collections.Generic;
using System.IO;

namespace TabletFriend
{
	/// <summary>
	/// Chinese display strings for the built-in layouts and themes. Configuration
	/// keys, action commands and file names deliberately stay unchanged.
	/// </summary>
	public static class Localization
	{
		private static readonly Dictionary<string, string> ButtonTexts =
			new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				["previous desktop"] = "上一个桌面",
				["next desktop"] = "下一个桌面",
				["undo"] = "撤销",
				["redo"] = "重做",
				["copy"] = "复制",
				["paste"] = "粘贴",
				["cut"] = "剪切",
				["select all"] = "全选",
				["toggle shift"] = "切换 Shift",
				["toggle space"] = "切换空格",
				["toggle ctrl"] = "切换 Ctrl",
				["toggle alt"] = "切换 Alt",
				["toggle keyboard layout"] = "切换键盘布局",
				["new explorer window"] = "新建资源管理器窗口",
				["reopen closed browser tab"] = "重新打开已关闭的标签页",
				["dock left"] = "停靠左侧",
				["dock right"] = "停靠右侧",
				["undock"] = "取消停靠",
				["hide"] = "隐藏",
				["save"] = "保存",
				["new"] = "新建",
				["shift"] = "Shift",
				["type"] = "输入文本",
				["bluetooth button"] = "蓝牙按钮",
				["single click"] = "单击",
				["double click"] = "双击",
				["hold"] = "按住",
				["Default"] = "默认",
				["layout"] = "布局",
				["bold"] = "粗体",
				["thin"] = "细体",
				["honk :)"] = "鸣笛 :)",
				["create new layer"] = "新建图层",
				["duplicate layer"] = "复制图层",
				["merge with layer below"] = "向下合并图层",
				["merge with layer below (Ctrl+E)"] = "向下合并图层 (Ctrl+E)",
				["transform"] = "变换",
				["select (M)"] = "选择 (M)",
				["deselect all"] = "取消全选",
				["click (V)"] = "点击 (V)",
				["brush (B)"] = "画笔 (B)",
				["switch colors"] = "交换颜色",
				["fill (G)"] = "填充 (G)",
				["erase (E)"] = "橡皮擦 (E)",
				["add text (T)"] = "添加文字 (T)",
				["brush"] = "画笔",
				["eraser"] = "橡皮擦",
				["brush angle"] = "画笔角度",
				["brush size"] = "画笔大小",
				["magic wand tool"] = "魔棒工具",
				["rectangle selection tool"] = "矩形选区工具",
				["lasso selection tool"] = "套索选区工具",
				["move"] = "移动",
				["hand tool"] = "抓手工具",
				["rotate tool"] = "旋转工具",
				["paint bucket tool"] = "油漆桶工具",
				["gradient tool"] = "渐变工具",
				["backspace"] = "退格",
				["delete"] = "删除",
				["deselect (Ctrl+Shift+A)"] = "取消选区 (Ctrl+Shift+A)",
				["reset zoom"] = "重置缩放",
				["reset rotation"] = "重置旋转",
				["rotate left"] = "向左旋转",
				["flip horizontal"] = "水平翻转",
				["palette knife"] = "调色刀",
				["transform layer"] = "变换图层",
				["select"] = "选择",
				["resize brush"] = "调整画笔大小",
				["eyedropper"] = "吸管",
				["warp"] = "变形",
				["cocke :D"] = "开心画图 :D"
			};

		private static readonly Dictionary<string, string> LayoutNames =
			new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				["default"] = "默认",
				["artrage"] = "ArtRage",
				["krita"] = "Krita",
				["leonardo"] = "Leonardo",
				["photoshop"] = "Photoshop",
				["paint"] = "画图",
				["sample_layout"] = "示例布局"
			};

		private static readonly Dictionary<string, string> ThemeNames =
			new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
			{
				["default"] = "默认",
				["aurora"] = "极光",
				["beach"] = "海滩",
				["hipster"] = "复古",
				["iceberg"] = "冰山",
				["peach"] = "蜜桃",
				["pink"] = "粉色",
				["plum"] = "梅紫",
				["poop"] = "棕色",
				["void"] = "深邃"
			};

		public static string ButtonText(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return text;
			}
			if (ButtonTexts.TryGetValue(text, out var translated))
			{
				return translated;
			}

			// Multi-line labels use a literal \n in the original YAML format.
			var lines = text.Split(new[] { "\\n" }, StringSplitOptions.None);
			for (var i = 0; i < lines.Length; i += 1)
			{
				if (ButtonTexts.TryGetValue(lines[i], out var translatedLine))
				{
					lines[i] = translatedLine;
				}
			}
			return string.Join("\\n", lines);
		}

		public static string LayoutDisplayName(string path)
		{
			var name = Path.GetFileNameWithoutExtension(path);
			return LayoutNames.TryGetValue(name, out var translated)
				? translated
				: name.Replace("_", " ");
		}

		public static string ThemeDisplayName(string path)
		{
			var name = Path.GetFileNameWithoutExtension(path);
			return ThemeNames.TryGetValue(name, out var translated)
				? translated
				: name.Replace("_", " ");
		}
	}
}
