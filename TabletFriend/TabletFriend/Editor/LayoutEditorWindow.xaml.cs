using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using TabletFriend.Actions;
using TabletFriend.Data;
using Path = System.IO.Path;

namespace TabletFriend.Editor
{
	public partial class LayoutEditorWindow : Window
	{
		private const double PreviewCellSize = 64;
		private const double PreviewGap = 8;
		private const int MaximumUndoSteps = 100;

		private LayoutData _layout = new LayoutData();
		private readonly List<EditorButtonItem> _buttons = new List<EditorButtonItem>();
		private readonly List<Border> _cards = new List<Border>();
		private readonly List<Rect> _cardBounds = new List<Rect>();
		private readonly Stack<string> _undo = new Stack<string>();
		private readonly Stack<string> _redo = new Stack<string>();

		private string _currentPath;
		private int _selectedIndex = -1;
		private bool _isLoading;
		private bool _suppressListSelection;
		private bool _isDirty;
		private bool _isCapturingShortcut;

		private int _dragIndex = -1;
		private Border _dragCard;
		private Point _dragStart;
		private bool _dragging;
		private TouchDevice _dragTouchDevice;

		private int _resizeIndex = -1;
		private Border _resizeCard;
		private ResizeEdge _resizeEdge = ResizeEdge.None;
		private Point _resizeStart;
		private Vector2 _resizeStartSize;
		private Vector2 _resizePreviewSize;
		private bool _resizeChanged;
		private bool _resizeUndoPushed;
		private TouchDevice _resizeTouchDevice;
		private Border _resizeBadge;

		private enum ResizeEdge
		{
			None,
			Right,
			Bottom,
			BottomRight
		}

		public LayoutEditorWindow()
		{
			InitializeComponent();
			_isLoading = true;
			LoadInitialLayout();
			_isLoading = false;
			UpdateActionControls();
			UpdateSpacerControls();
			UpdateUndoRedoButtons();
		}

		private void LoadInitialLayout()
		{
			Directory.CreateDirectory(AppState.LayoutsRoot);
			RefreshLayoutList();

			var initialPath = AppState.LayoutsRoot;
			if (!string.IsNullOrEmpty(AppState.CurrentLayoutName))
			{
				initialPath = Path.Combine(AppState.LayoutsRoot, AppState.CurrentLayoutName + ".yaml");
			}
			else
			{
				var first = Directory.GetFiles(AppState.LayoutsRoot, "*.yaml").OrderBy(x => x).FirstOrDefault();
				initialPath = first;
			}

			if (!string.IsNullOrEmpty(initialPath) && File.Exists(initialPath))
			{
				LoadLayoutFromPath(initialPath);
			}
			else
			{
				LoadData(CreateNewLayout(), false);
				SetDirty(true, "已创建未命名布局。添加按钮后点击保存。");
			}
		}

		private static LayoutData CreateNewLayout()
		{
			return new LayoutData
			{
				LayoutWidth = 4,
				ButtonSize = 48,
				Margin = 8,
				MinOpacity = "0.2",
				MaxOpacity = "0.9",
				Buttons = new Dictionary<string, ButtonData>()
			};
		}

		private void RefreshLayoutList()
		{
			_isLoading = true;
			var items = Directory.GetFiles(AppState.LayoutsRoot, "*.yaml")
				.OrderBy(x => Path.GetFileNameWithoutExtension(x))
				.Select(x => new LayoutFileItem
				{
					Name = Localization.LayoutDisplayName(x),
					Path = x
				})
				.ToList();

			if (!string.IsNullOrEmpty(_currentPath) && items.All(x => !PathsEqual(x.Path, _currentPath)))
			{
				items.Insert(0, new LayoutFileItem
				{
					Name = Localization.LayoutDisplayName(_currentPath) + "（外部）",
					Path = _currentPath
				});
			}

			LayoutComboBox.ItemsSource = items;
			if (!string.IsNullOrEmpty(_currentPath))
			{
				LayoutComboBox.SelectedItem = items.FirstOrDefault(x => PathsEqual(x.Path, _currentPath));
			}
			else
			{
				LayoutComboBox.SelectedItem = null;
			}
			_isLoading = false;
		}

		private void OnLayoutSelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (_isLoading || !(LayoutComboBox.SelectedItem is LayoutFileItem item))
			{
				return;
			}
			if (PathsEqual(item.Path, _currentPath))
			{
				return;
			}
			if (!ConfirmContinueWithUnsavedChanges())
			{
				RefreshLayoutList();
				return;
			}
			LoadLayoutFromPath(item.Path);
		}

		private void LoadLayoutFromPath(string path)
		{
			try
			{
				var data = LayoutYaml.Load(path);
				_currentPath = path;
				LoadData(data, false);
				RefreshLayoutList();
				SetStatus("已打开 " + Path.GetFileName(path) + "。原按钮顺序和属性已保留。");
			}
			catch (Exception exception)
			{
				MessageBox.Show(this, "无法打开布局：\n" + exception.Message, "打开失败", MessageBoxButton.OK, MessageBoxImage.Error);
				RefreshLayoutList();
			}
		}

		private void LoadData(LayoutData data, bool dirty)
		{
			_layout = data;
			_layout.Buttons ??= new Dictionary<string, ButtonData>();
			_buttons.Clear();
			foreach (var pair in _layout.Buttons)
			{
				_buttons.Add(new EditorButtonItem { Name = pair.Key, Data = pair.Value ?? new ButtonData() });
			}

			_undo.Clear();
			_redo.Clear();
			_selectedIndex = _buttons.Count > 0 ? 0 : -1;
			LoadLayoutFields();
			RefreshAll();
			LoadButtonProperties();
			SetDirty(dirty);
			UpdateUndoRedoButtons();
		}

		private void OnNew(object sender, RoutedEventArgs e)
		{
			if (!ConfirmContinueWithUnsavedChanges())
			{
				return;
			}
			_currentPath = null;
			LoadData(CreateNewLayout(), true);
			RefreshLayoutList();
			SetStatus("已新建空白布局。点击“添加按钮”开始，保存时选择文件名。");
		}

		private void OnOpen(object sender, RoutedEventArgs e)
		{
			if (!ConfirmContinueWithUnsavedChanges())
			{
				return;
			}
			var dialog = new OpenFileDialog
			{
				Title = "打开 TabletFriend 布局",
				Filter = "YAML 布局 (*.yaml;*.yml)|*.yaml;*.yml|所有文件 (*.*)|*.*",
				InitialDirectory = AppState.LayoutsRoot,
				CheckFileExists = true
			};
			if (dialog.ShowDialog(this) == true)
			{
				LoadLayoutFromPath(dialog.FileName);
			}
		}

		private void OnOpenDirectory(object sender, RoutedEventArgs e)
		{
			Directory.CreateDirectory(AppState.LayoutsRoot);
			Process.Start(new ProcessStartInfo
			{
				FileName = "explorer.exe",
				Arguments = "\"" + AppState.LayoutsRoot + "\"",
				UseShellExecute = true
			});
		}

		private bool ConfirmContinueWithUnsavedChanges()
		{
			if (!_isDirty)
			{
				return true;
			}
			var result = MessageBox.Show(
				this,
				"当前布局有未保存的修改。是否先保存？\n\n是：保存后继续\n否：放弃修改\n取消：留在当前布局",
				"未保存的修改",
				MessageBoxButton.YesNoCancel,
				MessageBoxImage.Question
			);
			if (result == MessageBoxResult.Cancel)
			{
				return false;
			}
			if (result == MessageBoxResult.Yes)
			{
				return SaveCurrentLayout();
			}
			return true;
		}

		private void OnSave(object sender, RoutedEventArgs e)
		{
			SaveCurrentLayout();
		}

		private bool SaveCurrentLayout()
		{
			if (!CommitAllForms(false))
			{
				return false;
			}
			if (string.IsNullOrEmpty(_currentPath))
			{
				return SaveLayoutAs();
			}
			try
			{
				LayoutYaml.Save(_currentPath, BuildData());
				SetDirty(false);
				RefreshLayoutList();
				SetStatus("已保存到 " + _currentPath + "，原文件备份为 .bak。工具栏会自动刷新。");
				return true;
			}
			catch (Exception exception)
			{
				MessageBox.Show(this, "保存失败：\n" + exception.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
				return false;
			}
		}

		private void OnSaveAs(object sender, RoutedEventArgs e)
		{
			if (CommitAllForms(false))
			{
				SaveLayoutAs();
			}
		}

		private bool SaveLayoutAs()
		{
			var dialog = new SaveFileDialog
			{
				Title = "保存布局",
				Filter = "YAML 布局 (*.yaml)|*.yaml",
				DefaultExt = ".yaml",
				AddExtension = true,
				InitialDirectory = AppState.LayoutsRoot,
				FileName = string.IsNullOrEmpty(_currentPath) ? "my_layout.yaml" : Path.GetFileName(_currentPath),
				OverwritePrompt = true
			};
			if (dialog.ShowDialog(this) != true)
			{
				return false;
			}

			var oldPath = _currentPath;
			_currentPath = dialog.FileName;
			try
			{
				LayoutYaml.Save(_currentPath, BuildData());
				SetDirty(false);
				RefreshLayoutList();
				SetStatus("已另存为 " + _currentPath + "。工具栏会自动刷新布局列表。");
				return true;
			}
			catch (Exception exception)
			{
				_currentPath = oldPath;
				MessageBox.Show(this, "另存为失败：\n" + exception.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
				return false;
			}
		}

		private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
		{
			ClearResizeState();
			if (!ConfirmContinueWithUnsavedChanges())
			{
				e.Cancel = true;
			}
		}

		private void LoadLayoutFields()
		{
			_isLoading = true;
			LayoutWidthTextBox.Text = Math.Max(1, _layout.LayoutWidth).ToString(CultureInfo.InvariantCulture);
			ButtonSizeTextBox.Text = (_layout.ButtonSize ?? 32).ToString(CultureInfo.InvariantCulture);
			MarginTextBox.Text = (_layout.Margin ?? 8).ToString(CultureInfo.InvariantCulture);
			MinOpacityTextBox.Text = _layout.MinOpacity ?? "0.2";
			MaxOpacityTextBox.Text = _layout.MaxOpacity ?? "0.9";
			AppTextBox.Text = _layout.App ?? "";
			_isLoading = false;
		}

		private void OnApplyLayoutSettings(object sender, RoutedEventArgs e)
		{
			if (CommitLayoutSettings(true))
			{
				SetStatus("布局设置已应用。");
			}
		}

		private void OnApplyButtonProperties(object sender, RoutedEventArgs e)
		{
			if (CommitButtonProperties(true))
			{
				SetStatus("按钮属性已应用。可继续拖动调整顺序，或点击保存。");
			}
		}

		private bool CommitAllForms(bool refresh)
		{
			return CommitForms(true, true, refresh);
		}

		private bool CommitLayoutSettings(bool refresh)
		{
			return CommitForms(true, false, refresh);
		}

		private bool CommitButtonProperties(bool refresh)
		{
			return CommitForms(false, true, refresh);
		}

		private bool CommitForms(bool includeLayout, bool includeButton, bool refresh)
		{
			_isCapturingShortcut = false;
			ShortcutCaptureButton.Content = "录制快捷键";
			if (!TryReadLayoutSettings(out var layoutSettings))
			{
				return false;
			}
			ButtonData buttonData = null;
			if (includeButton && _selectedIndex >= 0 && _selectedIndex < _buttons.Count)
			{
				if (!TryReadButtonProperties(_buttons[_selectedIndex], out buttonData))
				{
					return false;
				}
			}

			var before = CreateSnapshot();
			if (includeLayout)
			{
				layoutSettings.ApplyTo(_layout);
			}
			if (buttonData != null)
			{
				_buttons[_selectedIndex].Data = buttonData;
			}
			var after = CreateSnapshot();

			if (!string.Equals(before, after, StringComparison.Ordinal))
			{
				PushUndoSnapshot(before);
				SetDirty(true);
			}
			if (refresh)
			{
				LoadLayoutFields();
				RefreshAll();
				LoadButtonProperties();
			}
			return true;
		}

		private bool TryReadLayoutSettings(out LayoutSettings settings)
		{
			settings = null;
			if (!TryReadPositiveInt(LayoutWidthTextBox, "每行最大格数", 1, 64, out var layoutWidth)
				|| !TryReadPositiveInt(ButtonSizeTextBox, "单元像素大小", 8, 512, out var buttonSize)
				|| !TryReadPositiveInt(MarginTextBox, "按钮间距", 0, 256, out var margin)
				|| !TryReadOpacity(MinOpacityTextBox, "最低不透明度", out var minOpacity)
				|| !TryReadOpacity(MaxOpacityTextBox, "最高不透明度", out var maxOpacity))
			{
				return false;
			}
			if (minOpacity > maxOpacity)
			{
				ShowValidationError(MinOpacityTextBox, "最低不透明度不能高于最高不透明度。");
				return false;
			}

			settings = new LayoutSettings
			{
				LayoutWidth = layoutWidth,
				ButtonSize = buttonSize,
				Margin = margin,
				MinOpacity = minOpacity.ToString("0.###", CultureInfo.InvariantCulture),
				MaxOpacity = maxOpacity.ToString("0.###", CultureInfo.InvariantCulture),
				App = NullIfWhiteSpace(AppTextBox.Text)
			};
			return true;
		}

		private bool TryReadButtonProperties(EditorButtonItem item, out ButtonData data)
		{
			data = null;
			if (!TryReadPositiveInt(WidthTextBox, "按钮宽度", 1, 64, out var width)
				|| !TryReadPositiveInt(HeightTextBox, "按钮高度", 1, 64, out var height)
				|| !TryReadPositiveInt(FontSizeTextBox, "字号", 0, 512, out var fontSize)
				|| !TryReadPositiveInt(FontWeightTextBox, "字重", 0, 999, out var fontWeight))
			{
				return false;
			}

			try
			{
				data = new ButtonData
				{
					Text = NullIfWhiteSpace(TextTextBox.Text),
					Icon = NullIfWhiteSpace(IconTextBox.Text),
					Size = width.ToString(CultureInfo.InvariantCulture) + "," + height.ToString(CultureInfo.InvariantCulture),
					Style = NullIfWhiteSpace(StyleComboBox.Text),
					Spacer = IsSpacerCheckBox.IsChecked == true,
					Font = NullIfWhiteSpace(FontTextBox.Text),
					FontSize = fontSize,
					FontWeight = fontWeight,
					Visibility = ParseEnum(VisibilityComboBox, ButtonVisibility.Always),
					IconStretch = ParseEnum(IconStretchComboBox, StretchData.None)
				};
				AssignAction(data);
				if (data.Spacer)
				{
					data.Action = null;
					data.Actions = null;
				}
				else
				{
					ValidateAction(data);
				}
				return true;
			}
			catch (Exception exception)
			{
				ShowValidationError(ActionValueTextBox, "动作格式无效：\n" + exception.Message + "\n\n示例：ctrl+z、toggle shift、cmd calc.exe；动作序列请每行填写一个动作。");
				return false;
			}
		}

		private void AssignAction(ButtonData data)
		{
			var type = GetSelectedTag(ActionTypeComboBox) ?? "key";
			var value = ActionValueTextBox.Text.Trim();
			if (type == "batch")
			{
				data.Action = null;
				data.Actions = ActionValueTextBox.Text
					.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
					.Select(x => x.Trim())
					.Where(x => x.Length > 0)
					.ToArray();
				if (data.Actions.Length == 0)
				{
					data.Actions = null;
				}
				return;
			}

			data.Actions = null;
			if (type == "hide" || type == "undock")
			{
				data.Action = type;
				return;
			}
			if (string.IsNullOrEmpty(value))
			{
				data.Action = null;
				return;
			}
			data.Action = type == "key" ? value : type + " " + value;
		}

		private static void ValidateAction(ButtonData data)
		{
			if (data.Actions != null && data.Actions.Length > 0)
			{
				var actions = ButtonActionResolver.Resolve(data.Actions);
				foreach (var action in actions)
				{
					action?.Dispose();
				}
				return;
			}
			var singleAction = ButtonActionResolver.Resolve(data.Action);
			singleAction?.Dispose();
		}

		private void LoadButtonProperties()
		{
			_isLoading = true;
			var hasSelection = _selectedIndex >= 0 && _selectedIndex < _buttons.Count;
			ButtonPropertiesPanel.IsEnabled = hasSelection;
			NoSelectionText.Visibility = hasSelection ? Visibility.Collapsed : Visibility.Visible;
			if (!hasSelection)
			{
				ButtonNameTextBox.Text = "";
				_isLoading = false;
				UpdateButtonsEnabled();
				return;
			}

			var item = _buttons[_selectedIndex];
			var data = item.Data;
			var size = item.GetSize();
			ButtonNameTextBox.Text = item.Name;
			IsSpacerCheckBox.IsChecked = data.Spacer;
			TextTextBox.Text = Localization.ButtonText(data.Text ?? "");
			IconTextBox.Text = data.Icon ?? "";
			WidthTextBox.Text = ((int)size.X).ToString(CultureInfo.InvariantCulture);
			HeightTextBox.Text = ((int)size.Y).ToString(CultureInfo.InvariantCulture);
			SizeSummaryText.Text = (int)size.X + " × " + (int)size.Y + " 格 —— 在预览里拖动右下角小方块修改";
			StyleComboBox.Text = data.Style ?? "";
			FontTextBox.Text = data.Font ?? "";
			FontSizeTextBox.Text = data.FontSize.ToString(CultureInfo.InvariantCulture);
			FontWeightTextBox.Text = data.FontWeight.ToString(CultureInfo.InvariantCulture);
			SelectComboBoxTag(VisibilityComboBox, data.Visibility.ToString().ToLowerInvariant());
			SelectComboBoxTag(IconStretchComboBox, data.IconStretch.ToString().ToLowerInvariant());
			LoadActionFields(data);
			_isLoading = false;
			UpdateActionControls();
			UpdateSpacerControls();
			UpdateButtonsEnabled();
		}

		private void LoadActionFields(ButtonData data)
		{
			if (data.Actions != null && data.Actions.Length > 0)
			{
				SelectComboBoxTag(ActionTypeComboBox, "batch");
				ActionValueTextBox.Text = string.Join(Environment.NewLine, data.Actions);
				return;
			}

			var action = data.Action ?? "";
			var prefixes = new[] { "toggle", "repeat", "hold", "release", "type", "cmd", "layout", "wait", "dock" };
			foreach (var prefix in prefixes)
			{
				if (action.StartsWith(prefix + " ", StringComparison.Ordinal))
				{
					SelectComboBoxTag(ActionTypeComboBox, prefix);
					ActionValueTextBox.Text = action.Substring(prefix.Length + 1);
					return;
				}
			}
			if (action == "hide" || action == "undock")
			{
				SelectComboBoxTag(ActionTypeComboBox, action);
				ActionValueTextBox.Text = "";
				return;
			}
			SelectComboBoxTag(ActionTypeComboBox, "key");
			ActionValueTextBox.Text = action;
		}

		private void OnActionTypeChanged(object sender, SelectionChangedEventArgs e)
		{
			if (!_isLoading)
			{
				UpdateActionControls();
			}
		}

		private void UpdateActionControls()
		{
			var type = GetSelectedTag(ActionTypeComboBox) ?? "key";
			ShortcutCaptureButton.Visibility = type == "key" ? Visibility.Visible : Visibility.Collapsed;
			ActionValueTextBox.AcceptsReturn = type == "batch";
			switch (type)
			{
				case "batch":
					ActionValueLabel.Text = "动作序列（每行一个，例如 ctrl+c、wait 100）";
					break;
				case "hide":
				case "undock":
					ActionValueLabel.Text = "此动作不需要参数";
					break;
				case "key":
					ActionValueLabel.Text = "按键组合，例如 ctrl+shift+z";
					break;
				default:
					ActionValueLabel.Text = "动作参数";
					break;
			}
		}

		private void OnSpacerChanged(object sender, RoutedEventArgs e)
		{
			if (!_isLoading)
			{
				UpdateSpacerControls();
			}
		}

		private void UpdateSpacerControls()
		{
			var isSpacer = IsSpacerCheckBox.IsChecked == true;
			ActionTypeComboBox.IsEnabled = !isSpacer;
			ActionValueTextBox.IsEnabled = !isSpacer;
			ShortcutCaptureButton.IsEnabled = !isSpacer;
		}

		private void OnCaptureShortcut(object sender, RoutedEventArgs e)
		{
			_isCapturingShortcut = !_isCapturingShortcut;
			ShortcutCaptureButton.Content = _isCapturingShortcut ? "请按下快捷键…（再次点击取消）" : "录制快捷键";
			if (_isCapturingShortcut)
			{
				ShortcutCaptureButton.Focus();
				SetStatus("请按下要录制的按键组合，例如 Ctrl+Shift+Z。再次点击按钮可取消。");
			}
			else
			{
				SetStatus("已取消快捷键录制。");
			}
		}

		private void OnPreviewKeyDown(object sender, KeyEventArgs e)
		{
			if (_isCapturingShortcut)
			{
				var key = e.Key == Key.System ? e.SystemKey : e.Key;
				if (IsModifierKey(key))
				{
					e.Handled = true;
					return;
				}

				var parts = new List<string>();
				if ((Keyboard.Modifiers & ModifierKeys.Control) != 0) parts.Add("ctrl");
				if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) parts.Add("alt");
				if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) parts.Add("shift");
				if ((Keyboard.Modifiers & ModifierKeys.Windows) != 0) parts.Add("win");
				parts.Add(KeyToActionName(key));
				ActionValueTextBox.Text = string.Join("+", parts);
				SelectComboBoxTag(ActionTypeComboBox, "key");
				_isCapturingShortcut = false;
				ShortcutCaptureButton.Content = "录制快捷键";
				SetStatus("已录制 " + ActionValueTextBox.Text + "。点击“应用按钮属性”确认。");
				e.Handled = true;
				return;
			}

			if ((Keyboard.Modifiers & ModifierKeys.Control) != 0 && e.Key == Key.S)
			{
				SaveCurrentLayout();
				e.Handled = true;
			}
		}

		private static bool IsModifierKey(Key key)
		{
			return key == Key.LeftCtrl || key == Key.RightCtrl
				|| key == Key.LeftShift || key == Key.RightShift
				|| key == Key.LeftAlt || key == Key.RightAlt
				|| key == Key.LWin || key == Key.RWin;
		}

		private static string KeyToActionName(Key key)
		{
			if (key >= Key.A && key <= Key.Z)
			{
				return key.ToString().ToLowerInvariant();
			}
			if (key >= Key.D0 && key <= Key.D9)
			{
				return ((int)(key - Key.D0)).ToString(CultureInfo.InvariantCulture);
			}
			if (key >= Key.F1 && key <= Key.F24)
			{
				return key.ToString().ToLowerInvariant();
			}
			if (key >= Key.NumPad0 && key <= Key.NumPad9)
			{
				return "num_pad" + ((int)(key - Key.NumPad0)).ToString(CultureInfo.InvariantCulture);
			}

			switch (key)
			{
				case Key.Return: return "enter";
				case Key.Back: return "backspace";
				case Key.Capital: return "caps_lock";
				case Key.Next: return "page_down";
				case Key.Prior: return "page_up";
				case Key.OemSemicolon: return "oem_semicolon";
				case Key.OemPlus: return "oemplus";
				case Key.OemComma: return "oemcomma";
				case Key.OemMinus: return "oem_minus";
				case Key.OemPeriod: return "oem_period";
				case Key.OemQuestion: return "oem_question";
				case Key.OemTilde: return "oemtilde";
				case Key.OemOpenBrackets: return "oem_open_brackets";
				case Key.OemCloseBrackets: return "oem_close_brackets";
				case Key.OemPipe: return "oem_pipe";
				case Key.OemQuotes: return "oem_quotes";
				case Key.OemBackslash: return "oem_backslash";
				default: return key.ToString().ToLowerInvariant();
			}
		}

		private void OnAddButton(object sender, RoutedEventArgs e)
		{
			if (!CommitAllForms(false))
			{
				return;
			}
			PushUndo();
			var item = new EditorButtonItem
			{
				Name = CreateUniqueName("button"),
				Data = new ButtonData
				{
					Text = "新按钮",
					Action = "ctrl+z",
					Size = "1,1",
					Style = "default"
				}
			};
			InsertItem(item);
			SetStatus("已添加按钮。请在右侧修改文字、快捷键和尺寸，然后应用属性。");
		}

		private void OnAddSpacer(object sender, RoutedEventArgs e)
		{
			if (!CommitAllForms(false))
			{
				return;
			}
			PushUndo();
			InsertItem(new EditorButtonItem
			{
				Name = CreateUniqueName("spacer"),
				Data = new ButtonData { Spacer = true, Size = "1,1" }
			});
			SetStatus("已添加空白占位，可拖动排序并调整宽高。");
		}

		private void OnUnifyButtonSizes(object sender, RoutedEventArgs e)
		{
			if (_buttons.Count == 0)
			{
				SetStatus("当前布局还没有按钮。");
				return;
			}
			var result = MessageBox.Show(
				this,
				"会把所有按钮（包括空白占位）统一成 1 × 1 格，让整条工具栏大小一致。\n\n可以用“撤销”恢复原来的尺寸，继续吗？",
				"统一按钮大小",
				MessageBoxButton.YesNo,
				MessageBoxImage.Question);
			if (result != MessageBoxResult.Yes)
			{
				return;
			}
			if (!CommitAllForms(false))
			{
				return;
			}
			PushUndo();
			foreach (var item in _buttons)
			{
				item.SetSize(1, 1);
			}
			SetDirty(true, "已把所有按钮统一为 1 × 1 格。");
			RefreshAll();
			LoadButtonProperties();
		}

		private void InsertItem(EditorButtonItem item)
		{
			var index = _selectedIndex >= 0 ? _selectedIndex + 1 : _buttons.Count;
			_buttons.Insert(index, item);
			_selectedIndex = index;
			SetDirty(true);
			RefreshAll();
			LoadButtonProperties();
		}

		private void OnDuplicate(object sender, RoutedEventArgs e)
		{
			if (_selectedIndex < 0 || !CommitAllForms(false))
			{
				return;
			}
			PushUndo();
			var source = _buttons[_selectedIndex];
			var copy = new EditorButtonItem
			{
				Name = CreateUniqueName(source.Name + "_copy"),
				Data = CloneButtonData(source.Data)
			};
			InsertItem(copy);
			SetStatus("已复制按钮。");
		}

		private void OnDelete(object sender, RoutedEventArgs e)
		{
			if (_selectedIndex < 0)
			{
				return;
			}
			PushUndo();
			_buttons.RemoveAt(_selectedIndex);
			_selectedIndex = Math.Min(_selectedIndex, _buttons.Count - 1);
			SetDirty(true);
			RefreshAll();
			LoadButtonProperties();
			SetStatus("已删除元素。误删时可点击“撤销”。");
		}

		private void OnMoveUp(object sender, RoutedEventArgs e)
		{
			MoveSelectedBy(-1);
		}

		private void OnMoveDown(object sender, RoutedEventArgs e)
		{
			MoveSelectedBy(1);
		}

		private void MoveSelectedBy(int offset)
		{
			if (_selectedIndex < 0 || !CommitAllForms(false))
			{
				return;
			}
			var target = _selectedIndex + offset;
			if (target < 0 || target >= _buttons.Count)
			{
				return;
			}
			PushUndo();
			var item = _buttons[_selectedIndex];
			_buttons.RemoveAt(_selectedIndex);
			_buttons.Insert(target, item);
			_selectedIndex = target;
			SetDirty(true);
			RefreshAll();
			LoadButtonProperties();
		}

		private string CreateUniqueName(string baseName)
		{
			var name = new string(baseName.Select(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_').ToArray());
			if (string.IsNullOrWhiteSpace(name))
			{
				name = "button";
			}
			var candidate = name;
			var suffix = 1;
			while (_buttons.Any(x => string.Equals(x.Name, candidate, StringComparison.OrdinalIgnoreCase)))
			{
				candidate = name + "_" + suffix.ToString(CultureInfo.InvariantCulture);
				suffix += 1;
			}
			return candidate;
		}

		private void RefreshAll()
		{
			RefreshButtonList();
			RenderPreview();
			UpdateButtonsEnabled();
		}

		private void RefreshButtonList()
		{
			_suppressListSelection = true;
			ButtonListBox.ItemsSource = _buttons.Select(x => new ButtonListItem
			{
				Name = x.Name,
				DisplayName = x.DisplayName
			}).ToList();
			ButtonListBox.SelectedIndex = _selectedIndex;
			_suppressListSelection = false;
		}

		private void OnButtonListSelectionChanged(object sender, SelectionChangedEventArgs e)
		{
			if (_suppressListSelection)
			{
				return;
			}
			if (SelectButton(ButtonListBox.SelectedIndex))
			{
				RefreshAll();
			}
		}

		private bool SelectButton(int index)
		{
			if (!_isLoading && index != _selectedIndex && _selectedIndex >= 0 && !CommitAllForms(false))
			{
				RefreshButtonList();
				UpdateSelectionVisuals();
				return false;
			}
			_selectedIndex = index >= 0 && index < _buttons.Count ? index : -1;
			_suppressListSelection = true;
			ButtonListBox.SelectedIndex = _selectedIndex;
			_suppressListSelection = false;
			LoadButtonProperties();
			UpdateButtonsEnabled();
			return true;
		}

		private void UpdateButtonsEnabled()
		{
			var hasSelection = _selectedIndex >= 0 && _selectedIndex < _buttons.Count;
			DuplicateButton.IsEnabled = hasSelection;
			DeleteButton.IsEnabled = hasSelection;
			MoveUpButton.IsEnabled = hasSelection && _selectedIndex > 0;
			MoveDownButton.IsEnabled = hasSelection && _selectedIndex < _buttons.Count - 1;
		}

		private void RenderPreview()
		{
			PreviewCanvas.Children.Clear();
			_cards.Clear();
			_cardBounds.Clear();

			var layoutWidth = Math.Max(1, _layout.LayoutWidth);
			var sizes = _buttons.Select(x => x.GetSize()).ToArray();
			var positions = Packer.Pack(sizes, layoutWidth);
			var packedSize = Packer.GetSize(positions, sizes);
			var columns = Math.Max(1, (int)packedSize.X);
			var rows = Math.Max(1, (int)packedSize.Y);
			PreviewCanvas.Width = columns * PreviewCellSize + PreviewGap * 2;
			PreviewCanvas.Height = rows * PreviewCellSize + PreviewGap * 2;
			PreviewSizeText.Text = ((int)packedSize.X) + " × " + ((int)packedSize.Y) + " 格 · " + _buttons.Count + " 个元素";

			DrawPreviewGrid(columns, rows);
			if (_buttons.Count == 0)
			{
				var hint = new TextBlock
				{
					Text = "点击左侧“添加按钮”开始设计",
					Foreground = new SolidColorBrush(Color.FromRgb(120, 131, 151)),
					FontSize = 16
				};
				Canvas.SetLeft(hint, 24);
				Canvas.SetTop(hint, 24);
				PreviewCanvas.Children.Add(hint);
				return;
			}

			for (var i = 0; i < _buttons.Count; i += 1)
			{
				var item = _buttons[i];
				var size = sizes[i];
				var position = positions[i];
				var left = PreviewGap + position.X * PreviewCellSize;
				var top = PreviewGap + position.Y * PreviewCellSize;
				var width = Math.Max(24, size.X * PreviewCellSize - PreviewGap);
				var height = Math.Max(24, size.Y * PreviewCellSize - PreviewGap);
				var card = CreatePreviewCard(item, i, width, height);
				Canvas.SetLeft(card, left);
				Canvas.SetTop(card, top);
				PreviewCanvas.Children.Add(card);
				_cards.Add(card);
				_cardBounds.Add(new Rect(left, top, width, height));
			}
			UpdateSelectionVisuals();
		}

		/// <summary>
		/// 拖动缩放时实时重排：让其他卡片、网格列数和画布大小跟着变，
		/// 而不是等松手后才跳一下。overrideIndex 的尺寸用拖动中的预览尺寸。
		/// </summary>
		private void RefreshPreviewLayout(int overrideIndex, Vector2 overrideSize)
		{
			var sizes = _buttons
				.Select((button, index) => index == overrideIndex ? overrideSize : button.GetSize())
				.ToArray();
			var positions = Packer.Pack(sizes, Math.Max(1, _layout.LayoutWidth));
			var packedSize = Packer.GetSize(positions, sizes);
			var columns = Math.Max(1, (int)packedSize.X);
			var rows = Math.Max(1, (int)packedSize.Y);

			PreviewCanvas.Width = columns * PreviewCellSize + PreviewGap * 2;
			PreviewCanvas.Height = rows * PreviewCellSize + PreviewGap * 2;
			PreviewSizeText.Text = ((int)packedSize.X) + " × " + ((int)packedSize.Y) + " 格 · " + _buttons.Count + " 个元素";

			for (var i = PreviewCanvas.Children.Count - 1; i >= 0; i -= 1)
			{
				if (PreviewCanvas.Children[i] is Line)
				{
					PreviewCanvas.Children.RemoveAt(i);
				}
			}
			DrawPreviewGrid(columns, rows);

			for (var i = 0; i < _cards.Count && i < sizes.Length; i += 1)
			{
				var card = _cards[i];
				var position = positions[i];
				var width = Math.Max(24, sizes[i].X * PreviewCellSize - PreviewGap);
				var height = Math.Max(24, sizes[i].Y * PreviewCellSize - PreviewGap);
				card.Width = width;
				card.Height = height;
				Canvas.SetLeft(card, PreviewGap + position.X * PreviewCellSize);
				Canvas.SetTop(card, PreviewGap + position.Y * PreviewCellSize);
				_cardBounds[i] = new Rect(
					Canvas.GetLeft(card),
					Canvas.GetTop(card),
					width,
					height);
			}

			UpdateSelectionVisuals();
			UpdateResizeBadge();
		}

		private void DrawPreviewGrid(int columns, int rows)
		{
			var brush = new SolidColorBrush(Color.FromRgb(215, 221, 232));
			for (var x = 0; x <= columns; x += 1)
			{
				var line = new Line
				{
					X1 = PreviewGap + x * PreviewCellSize,
					X2 = PreviewGap + x * PreviewCellSize,
					Y1 = PreviewGap,
					Y2 = PreviewGap + rows * PreviewCellSize,
					Stroke = brush,
					StrokeThickness = 1,
					Opacity = 0.55
				};
				Panel.SetZIndex(line, -1);
				PreviewCanvas.Children.Add(line);
			}
			for (var y = 0; y <= rows; y += 1)
			{
				var line = new Line
				{
					X1 = PreviewGap,
					X2 = PreviewGap + columns * PreviewCellSize,
					Y1 = PreviewGap + y * PreviewCellSize,
					Y2 = PreviewGap + y * PreviewCellSize,
					Stroke = brush,
					StrokeThickness = 1,
					Opacity = 0.55
				};
				Panel.SetZIndex(line, -1);
				PreviewCanvas.Children.Add(line);
			}
		}

		private Border CreatePreviewCard(EditorButtonItem item, int index, double width, double height)
		{
			var title = new TextBlock
			{
				Text = item.DisplayName,
				FontWeight = FontWeights.SemiBold,
				Foreground = new SolidColorBrush(Color.FromRgb(39, 52, 73)),
				TextWrapping = TextWrapping.Wrap,
				TextTrimming = TextTrimming.CharacterEllipsis,
				HorizontalAlignment = HorizontalAlignment.Center,
				TextAlignment = TextAlignment.Center,
				MaxHeight = 42
			};
			var subtitle = new TextBlock
			{
				Text = item.ActionSummary,
				FontSize = 10,
				Foreground = new SolidColorBrush(Color.FromRgb(105, 115, 134)),
				TextTrimming = TextTrimming.CharacterEllipsis,
				HorizontalAlignment = HorizontalAlignment.Center,
				Margin = new Thickness(0, 4, 0, 0)
			};
			var content = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(5, 2, 5, 2)
			};
			content.Children.Add(title);
			content.Children.Add(subtitle);

			var root = new Grid();
			root.Children.Add(content);

			// 右下角的缩放手柄。只有选中的卡片显示，避免误触。
			var grip = new Border
			{
				Width = 17,
				Height = 17,
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom,
				Background = new SolidColorBrush(Color.FromRgb(79, 70, 229)),
				CornerRadius = new CornerRadius(5, 0, 6, 0),
				Visibility = Visibility.Collapsed,
				IsHitTestVisible = false,
				ToolTip = "按住这里拖动，按整格调整按钮大小；按住 Shift 等比缩放。"
			};
			var gripLines = new System.Windows.Shapes.Path
			{
				Data = Geometry.Parse("M 9,3 L 3,9 M 13,7 L 7,13"),
				Stroke = Brushes.White,
				StrokeThickness = 1.5,
				StrokeStartLineCap = PenLineCap.Round,
				StrokeEndLineCap = PenLineCap.Round,
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			};
			grip.Child = gripLines;
			root.Children.Add(grip);

			var card = new Border
			{
				Width = width,
				Height = height,
				Tag = index,
				Child = root,
				CornerRadius = new CornerRadius(7),
				BorderThickness = new Thickness(item.Data.Spacer ? 2 : 1),
				Cursor = Cursors.Hand,
				ToolTip = item.Name + "\n" + item.ActionSummary + "\n拖动卡片调整顺序；拖动右下角小方块调整大小"
			};
			if (item.Data.Spacer)
			{
				card.BorderBrush = new SolidColorBrush(Color.FromRgb(148, 163, 184));
				card.Background = new SolidColorBrush(Color.FromRgb(226, 232, 240));
			}
			AttachCardInput(card, index);
			return card;
		}

		private void UpdateSelectionVisuals()
		{
			foreach (var card in _cards)
			{
				var index = (int)card.Tag;
				var selected = index == _selectedIndex;
				var spacer = _buttons[index].Data.Spacer;
				card.Background = new SolidColorBrush(selected
					? Color.FromRgb(238, 242, 255)
					: spacer ? Color.FromRgb(241, 245, 249) : Color.FromRgb(255, 255, 255));
				card.BorderBrush = new SolidColorBrush(selected
					? Color.FromRgb(79, 70, 229)
					: spacer ? Color.FromRgb(148, 163, 184) : Color.FromRgb(203, 213, 225));
				card.BorderThickness = new Thickness(selected || spacer ? 2 : 1);

				if (card.Child is Grid grid && grid.Children.Count > 1 && grid.Children[1] is Border grip)
				{
					grip.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
				}
			}
		}

		private void AttachCardInput(Border card, int index)
		{
			card.MouseLeftButtonDown += (sender, e) =>
			{
				if (!SelectButton(index))
				{
					e.Handled = true;
					return;
				}

				var edge = HitTestResizeEdge(card, e.GetPosition(card));
				if (edge != ResizeEdge.None)
				{
					StartResize(card, index, edge, e.GetPosition(PreviewCanvas));
				}
				else
				{
					StartDrag(card, index, e.GetPosition(PreviewCanvas));
				}
				card.CaptureMouse();
				e.Handled = true;
			};
			card.MouseMove += (sender, e) =>
			{
				if (ReferenceEquals(card, _resizeCard) && e.LeftButton == MouseButtonState.Pressed)
				{
					MoveResize(e.GetPosition(PreviewCanvas));
					e.Handled = true;
					return;
				}
				if (ReferenceEquals(card, _dragCard) && e.LeftButton == MouseButtonState.Pressed)
				{
					MoveDrag(e.GetPosition(PreviewCanvas));
					e.Handled = true;
					return;
				}
				card.Cursor = GetResizeCursor(card, e.GetPosition(card));
			};
			card.MouseLeftButtonUp += (sender, e) =>
			{
				if (ReferenceEquals(card, _resizeCard))
				{
					EndResize();
					e.Handled = true;
					return;
				}
				if (ReferenceEquals(card, _dragCard))
				{
					EndDrag(e.GetPosition(PreviewCanvas));
					e.Handled = true;
				}
			};

			card.PreviewTouchDown += (sender, e) =>
			{
				if (!SelectButton(index))
				{
					e.Handled = true;
					return;
				}

				var edge = HitTestResizeEdge(card, e.GetTouchPoint(card).Position);
				if (edge != ResizeEdge.None)
				{
					StartResize(card, index, edge, e.GetTouchPoint(PreviewCanvas).Position);
					_resizeTouchDevice = e.TouchDevice;
					e.TouchDevice.Capture(card);
					e.Handled = true;
					return;
				}

				StartDrag(card, index, e.GetTouchPoint(PreviewCanvas).Position);
				_dragTouchDevice = e.TouchDevice;
				e.TouchDevice.Capture(card);
				e.Handled = true;
			};
			card.PreviewTouchMove += (sender, e) =>
			{
				if (ReferenceEquals(card, _resizeCard) && ReferenceEquals(_resizeTouchDevice, e.TouchDevice))
				{
					MoveResize(e.GetTouchPoint(PreviewCanvas).Position);
					e.Handled = true;
					return;
				}
				if (ReferenceEquals(card, _dragCard) && ReferenceEquals(_dragTouchDevice, e.TouchDevice))
				{
					MoveDrag(e.GetTouchPoint(PreviewCanvas).Position);
					e.Handled = true;
				}
			};
			card.PreviewTouchUp += (sender, e) =>
			{
				if (ReferenceEquals(card, _resizeCard) && ReferenceEquals(_resizeTouchDevice, e.TouchDevice))
				{
					EndResize();
					e.Handled = true;
					return;
				}
				if (ReferenceEquals(card, _dragCard) && ReferenceEquals(_dragTouchDevice, e.TouchDevice))
				{
					EndDrag(e.GetTouchPoint(PreviewCanvas).Position);
					e.Handled = true;
				}
			};
		}

		private ResizeEdge HitTestResizeEdge(Border card, Point point)
		{
			if (_selectedIndex < 0 || (int)card.Tag != _selectedIndex)
			{
				return ResizeEdge.None;
			}

			const double edgeSize = 16;
			var right = point.X >= card.ActualWidth - edgeSize;
			var bottom = point.Y >= card.ActualHeight - edgeSize;
			if (right && bottom)
			{
				return ResizeEdge.BottomRight;
			}
			if (right)
			{
				return ResizeEdge.Right;
			}
			if (bottom)
			{
				return ResizeEdge.Bottom;
			}
			return ResizeEdge.None;
		}

		private Cursor GetResizeCursor(Border card, Point point)
		{
			switch (HitTestResizeEdge(card, point))
			{
				case ResizeEdge.BottomRight:
					return Cursors.SizeNWSE;
				case ResizeEdge.Right:
					return Cursors.SizeWE;
				case ResizeEdge.Bottom:
					return Cursors.SizeNS;
				default:
					return Cursors.Hand;
			}
		}

		private void StartResize(Border card, int index, ResizeEdge edge, Point position)
		{
			CancelDrag();
			_resizeCard = card;
			_resizeIndex = index;
			_resizeEdge = edge;
			_resizeStart = position;
			_resizeStartSize = _buttons[index].GetSize();
			_resizePreviewSize = _resizeStartSize;
			_resizeChanged = false;
			_resizeUndoPushed = false;
			card.Cursor = GetResizeCursor(card, new Point(card.ActualWidth, card.ActualHeight));
			CreateResizeBadge();
			SetStatus("拖动调整大小：按整格缩放，按住 Shift 可等比缩放。");
		}

		private void MoveResize(Point position)
		{
			if (_resizeCard == null || _resizeIndex < 0)
			{
				return;
			}

			var startWidth = (int)_resizeStartSize.X;
			var startHeight = (int)_resizeStartSize.Y;
			var deltaX = (int)Math.Round((position.X - _resizeStart.X) / PreviewCellSize);
			var deltaY = (int)Math.Round((position.Y - _resizeStart.Y) / PreviewCellSize);

			var width = startWidth;
			var height = startHeight;
			if (_resizeEdge == ResizeEdge.Right || _resizeEdge == ResizeEdge.BottomRight)
			{
				width = Math.Max(1, startWidth + deltaX);
			}
			if (_resizeEdge == ResizeEdge.Bottom || _resizeEdge == ResizeEdge.BottomRight)
			{
				height = Math.Max(1, startHeight + deltaY);
			}

			if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0 && _resizeEdge == ResizeEdge.BottomRight)
			{
				var scaleX = (double)width / startWidth;
				var scaleY = (double)height / startHeight;
				var scale = Math.Abs(scaleX - 1) >= Math.Abs(scaleY - 1) ? scaleX : scaleY;
				width = Math.Max(1, (int)Math.Round(startWidth * scale));
				height = Math.Max(1, (int)Math.Round(startHeight * scale));
			}

			width = Math.Min(64, width);
			height = Math.Min(64, height);

			if (width == (int)_resizePreviewSize.X && height == (int)_resizePreviewSize.Y)
			{
				return;
			}

			if (!_resizeUndoPushed)
			{
				PushUndo();
				_resizeUndoPushed = true;
			}

			_resizeChanged = true;
			_resizePreviewSize = new Vector2(width, height);
			RefreshPreviewLayout(_resizeIndex, _resizePreviewSize);
			UpdateResizeBadge();
			SetStatus("尺寸：" + width + " × " + height + " 格（松开生效，Shift 等比）。");
		}

		private void CreateResizeBadge()
		{
			_resizeBadge = new Border
			{
				Background = new SolidColorBrush(Color.FromRgb(49, 46, 129)),
				CornerRadius = new CornerRadius(4),
				Padding = new Thickness(7, 3, 7, 3),
				IsHitTestVisible = false,
				Child = new TextBlock
				{
					Foreground = Brushes.White,
					FontSize = 12,
					FontWeight = FontWeights.SemiBold
				}
			};
			Panel.SetZIndex(_resizeBadge, 2000);
			PreviewCanvas.Children.Add(_resizeBadge);
			UpdateResizeBadge();
		}

		private void UpdateResizeBadge()
		{
			if (_resizeBadge == null || _resizeCard == null)
			{
				return;
			}
			if (_resizeBadge.Child is TextBlock text)
			{
				text.Text = (int)_resizePreviewSize.X + " × " + (int)_resizePreviewSize.Y + " 格";
			}
			Canvas.SetLeft(_resizeBadge, Math.Max(PreviewGap, Canvas.GetLeft(_resizeCard) + _resizeCard.Width + 6));
			Canvas.SetTop(_resizeBadge, Math.Max(PreviewGap, Canvas.GetTop(_resizeCard) + _resizeCard.Height - 20));
		}

		private void EndResize()
		{
			if (_resizeCard == null)
			{
				return;
			}

			var index = _resizeIndex;
			var size = _resizePreviewSize;
			var changed = _resizeChanged;
			ClearResizeState();

			if (!changed || index < 0 || index >= _buttons.Count)
			{
				RefreshAll();
				return;
			}

			var width = (int)size.X;
			var height = (int)size.Y;
			_buttons[index].SetSize(width, height);
			WidthTextBox.Text = width.ToString(CultureInfo.InvariantCulture);
			HeightTextBox.Text = height.ToString(CultureInfo.InvariantCulture);
			SizeSummaryText.Text = width + " × " + height + " 格 —— 在预览里拖动右下角小方块修改";

			// 如果按钮比当前“每行最大格数”还宽，自动扩展列数，避免被挤出行外。
			if (width > _layout.LayoutWidth)
			{
				_layout.LayoutWidth = width;
				LayoutWidthTextBox.Text = width.ToString(CultureInfo.InvariantCulture);
			}

			SetDirty(true);
			RefreshAll();
			SetStatus("已调整为 " + width + " × " + height + " 格。点击保存后应用到工具栏。");
		}

		private void ClearResizeState()
		{
			if (_resizeCard != null)
			{
				if (ReferenceEquals(Mouse.Captured, _resizeCard))
				{
					_resizeCard.ReleaseMouseCapture();
				}
				_resizeCard.Cursor = Cursors.Hand;
			}
			if (_resizeTouchDevice != null)
			{
				_resizeTouchDevice.Capture(null);
			}
			if (_resizeBadge != null)
			{
				PreviewCanvas.Children.Remove(_resizeBadge);
			}
			_resizeCard = null;
			_resizeIndex = -1;
			_resizeEdge = ResizeEdge.None;
			_resizeChanged = false;
			_resizeUndoPushed = false;
			_resizeTouchDevice = null;
			_resizeBadge = null;
		}

		private void StartDrag(Border card, int index, Point position)
		{
			CancelDrag();
			_dragCard = card;
			_dragIndex = index;
			_dragStart = position;
			_dragging = false;
		}

		private void MoveDrag(Point position)
		{
			if (_dragCard == null || _dragIndex < 0)
			{
				return;
			}
			var delta = position - _dragStart;
			if (!_dragging && (Math.Abs(delta.X) > 4 || Math.Abs(delta.Y) > 4))
			{
				_dragging = true;
				_dragCard.Opacity = 0.78;
				Panel.SetZIndex(_dragCard, 1000);
			}
			if (!_dragging)
			{
				return;
			}
			_dragCard.RenderTransform = new TranslateTransform(delta.X, delta.Y);
			var gap = GetDropGap(position);
			SetStatus("松开以移动到" + DescribeDropGap(gap) + "。");
		}

		private void EndDrag(Point position)
		{
			if (_dragCard == null || _dragIndex < 0)
			{
				return;
			}
			var oldIndex = _dragIndex;
			var wasDragging = _dragging;
			var gap = GetDropGap(position);
			CancelDrag();
			if (!wasDragging)
			{
				RefreshAll();
				SetStatus("已选中 " + _buttons[oldIndex].DisplayName + "。拖动卡片可调整顺序。");
				return;
			}
			if (!CommitAllForms(false))
			{
				RefreshAll();
				return;
			}
			MoveButtonToGap(oldIndex, gap);
		}

		private void CancelDrag()
		{
			if (_dragCard != null)
			{
				if (ReferenceEquals(Mouse.Captured, _dragCard))
				{
					_dragCard.ReleaseMouseCapture();
				}
				_dragCard.RenderTransform = null;
				_dragCard.Opacity = 1;
				Panel.SetZIndex(_dragCard, 0);
			}
			if (_dragTouchDevice != null)
			{
				_dragTouchDevice.Capture(null);
			}
			_dragTouchDevice = null;
			_dragCard = null;
			_dragIndex = -1;
			_dragging = false;
		}

		private int GetDropGap(Point point)
		{
			if (_cardBounds.Count == 0)
			{
				return 0;
			}
			var nearest = 0;
			var nearestDistance = double.MaxValue;
			for (var i = 0; i < _cardBounds.Count; i += 1)
			{
				var distance = DistanceToRect(point, _cardBounds[i]);
				if (distance < nearestDistance)
				{
					nearestDistance = distance;
					nearest = i;
				}
			}
			var rect = _cardBounds[nearest];
			var after = point.Y > rect.Y + rect.Height / 2
				|| (point.Y >= rect.Y && point.Y <= rect.Bottom && point.X > rect.X + rect.Width / 2);
			return Math.Min(_buttons.Count, nearest + (after ? 1 : 0));
		}

		private static double DistanceToRect(Point point, Rect rect)
		{
			var dx = point.X < rect.X ? rect.X - point.X : point.X > rect.Right ? point.X - rect.Right : 0;
			var dy = point.Y < rect.Y ? rect.Y - point.Y : point.Y > rect.Bottom ? point.Y - rect.Bottom : 0;
			return dx * dx + dy * dy;
		}

		private string DescribeDropGap(int gap)
		{
			if (gap <= 0)
			{
				return "列表开头";
			}
			if (gap >= _buttons.Count)
			{
				return "列表末尾";
			}
			return "“" + _buttons[gap].DisplayName + "”之前";
		}

		private void MoveButtonToGap(int oldIndex, int gap)
		{
			var target = gap;
			if (target > oldIndex)
			{
				target -= 1;
			}
			target = Math.Max(0, Math.Min(_buttons.Count - 1, target));
			if (target == oldIndex)
			{
				RefreshAll();
				SetStatus("按钮位置未改变。");
				return;
			}

			PushUndo();
			var item = _buttons[oldIndex];
			_buttons.RemoveAt(oldIndex);
			_buttons.Insert(target, item);
			_selectedIndex = target;
			SetDirty(true);
			RefreshAll();
			LoadButtonProperties();
			SetStatus("已调整按钮顺序。点击保存后工具栏会使用新布局。");
		}

		private LayoutData BuildData()
		{
			var data = new LayoutData
			{
				LayoutWidth = _layout.LayoutWidth,
				ButtonSize = _layout.ButtonSize,
				Margin = _layout.Margin,
				MinOpacity = _layout.MinOpacity,
				MaxOpacity = _layout.MaxOpacity,
				App = _layout.App,
				Buttons = new Dictionary<string, ButtonData>()
			};
			foreach (var button in _buttons)
			{
				data.Buttons.Add(button.Name, button.Data);
			}
			return data;
		}

		private string CreateSnapshot()
		{
			return LayoutYaml.Serialize(BuildData());
		}

		private void PushUndo()
		{
			PushUndoSnapshot(CreateSnapshot());
		}

		private void PushUndoSnapshot(string snapshot)
		{
			_undo.Push(snapshot);
			if (_undo.Count > MaximumUndoSteps)
			{
				var items = _undo.Take(MaximumUndoSteps).Reverse().ToArray();
				_undo.Clear();
				foreach (var item in items)
				{
					_undo.Push(item);
				}
			}
			_redo.Clear();
			UpdateUndoRedoButtons();
		}

		private void OnUndo(object sender, RoutedEventArgs e)
		{
			if (!CommitAllForms(false) || _undo.Count == 0)
			{
				return;
			}
			var current = CreateSnapshot();
			var previous = _undo.Pop();
			_redo.Push(current);
			RestoreSnapshot(previous);
			SetDirty(true);
			SetStatus("已撤销一步。");
			UpdateUndoRedoButtons();
		}

		private void OnRedo(object sender, RoutedEventArgs e)
		{
			if (!CommitAllForms(false) || _redo.Count == 0)
			{
				return;
			}
			var current = CreateSnapshot();
			var next = _redo.Pop();
			_undo.Push(current);
			RestoreSnapshot(next);
			SetDirty(true);
			SetStatus("已重做一步。");
			UpdateUndoRedoButtons();
		}

		private void RestoreSnapshot(string snapshot)
		{
			_layout = LayoutYaml.Deserialize(snapshot);
			_buttons.Clear();
			foreach (var pair in _layout.Buttons)
			{
				_buttons.Add(new EditorButtonItem { Name = pair.Key, Data = pair.Value });
			}
			_selectedIndex = _buttons.Count == 0 ? -1 : Math.Max(0, Math.Min(_selectedIndex, _buttons.Count - 1));
			LoadLayoutFields();
			RefreshAll();
			LoadButtonProperties();
		}

		private void UpdateUndoRedoButtons()
		{
			UndoButton.IsEnabled = _undo.Count > 0;
			RedoButton.IsEnabled = _redo.Count > 0;
		}

		private void SetDirty(bool dirty, string status = null)
		{
			_isDirty = dirty;
			DirtyText.Text = dirty ? "● 未保存" : "";
			var name = string.IsNullOrEmpty(_currentPath) ? "未命名" : Path.GetFileNameWithoutExtension(_currentPath);
			Title = "TabletFriend 可视化布局编辑器 - " + name + (dirty ? " *" : "");
			if (status != null)
			{
				SetStatus(status);
			}
		}

		private void SetStatus(string text)
		{
			StatusText.Text = text;
		}

		private static ButtonData CloneButtonData(ButtonData source)
		{
			return new ButtonData
			{
				Action = source.Action,
				Actions = source.Actions?.ToArray(),
				Text = source.Text,
				Icon = source.Icon,
				IconStretch = source.IconStretch,
				Size = source.Size,
				Style = source.Style,
				Visibility = source.Visibility,
				Spacer = source.Spacer,
				Font = source.Font,
				FontSize = source.FontSize,
				FontWeight = source.FontWeight
			};
		}

		private static bool TryReadPositiveInt(TextBox textBox, string name, int minimum, int maximum, out int value)
		{
			if (!int.TryParse(textBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
				|| value < minimum || value > maximum)
			{
				ShowValidationError(textBox, name + "必须是 " + minimum + " 到 " + maximum + " 之间的整数。");
				return false;
			}
			return true;
		}

		private static bool TryReadOpacity(TextBox textBox, string name, out double value)
		{
			if ((!double.TryParse(textBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
				&& !double.TryParse(textBox.Text.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out value))
				|| value < 0 || value > 1)
			{
				ShowValidationError(textBox, name + "必须是 0 到 1 之间的数字，例如 0.9。");
				return false;
			}
			return true;
		}

		private static void ShowValidationError(Control control, string message)
		{
			MessageBox.Show(message, "请检查输入", MessageBoxButton.OK, MessageBoxImage.Warning);
			control.Focus();
		}

		private static string NullIfWhiteSpace(string value)
		{
			return string.IsNullOrWhiteSpace(value) ? null : value;
		}

		private static string GetSelectedTag(ComboBox comboBox)
		{
			return (comboBox.SelectedItem as ComboBoxItem)?.Tag as string;
		}

		private static void SelectComboBoxTag(ComboBox comboBox, string tag)
		{
			foreach (var item in comboBox.Items.OfType<ComboBoxItem>())
			{
				if (string.Equals(item.Tag as string, tag, StringComparison.OrdinalIgnoreCase))
				{
					comboBox.SelectedItem = item;
					return;
				}
			}
			comboBox.SelectedIndex = 0;
		}

		private static T ParseEnum<T>(ComboBox comboBox, T fallback) where T : struct
		{
			var tag = GetSelectedTag(comboBox);
			return Enum.TryParse<T>(tag, true, out var value) ? value : fallback;
		}

		private static bool PathsEqual(string left, string right)
		{
			if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
			{
				return false;
			}
			return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
		}

		private sealed class LayoutSettings
		{
			public int LayoutWidth;
			public int ButtonSize;
			public int Margin;
			public string MinOpacity;
			public string MaxOpacity;
			public string App;

			public void ApplyTo(LayoutData data)
			{
				data.LayoutWidth = LayoutWidth;
				data.ButtonSize = ButtonSize;
				data.Margin = Margin;
				data.MinOpacity = MinOpacity;
				data.MaxOpacity = MaxOpacity;
				data.App = App;
			}
		}

		private sealed class LayoutFileItem
		{
			public string Name { get; set; }
			public string Path { get; set; }
		}

		private sealed class ButtonListItem
		{
			public string Name { get; set; }
			public string DisplayName { get; set; }
		}

		private sealed class EditorButtonItem
		{
			public string Name { get; set; }
			public ButtonData Data { get; set; }

			public string DisplayName
			{
				get
				{
					if (Data.Spacer)
					{
						return "空白占位";
					}
					if (!string.IsNullOrWhiteSpace(Data.Text))
					{
						return Localization.ButtonText(Data.Text).Replace("\\n", " / ");
					}
					if (!string.IsNullOrWhiteSpace(Data.Icon))
					{
						return Data.Icon;
					}
					return Name;
				}
			}

			public string ActionSummary
			{
				get
				{
					if (Data.Spacer)
					{
						return (int)GetSize().X + " × " + (int)GetSize().Y + " 格";
					}
					if (Data.Actions != null && Data.Actions.Length > 0)
					{
						return Data.Actions.Length + " 个连续动作";
					}
					return string.IsNullOrWhiteSpace(Data.Action) ? "无动作" : Data.Action;
				}
			}

			public Vector2 GetSize()
			{
				if (!string.IsNullOrWhiteSpace(Data.Size))
				{
					var parts = Data.Size.Split(',');
					if (parts.Length == 2
						&& int.TryParse(parts[0].Trim(), out var width)
						&& int.TryParse(parts[1].Trim(), out var height)
						&& width > 0 && height > 0)
					{
						return new Vector2(Math.Min(width, 64), Math.Min(height, 64));
					}
				}
				return Vector2.One;
			}

			public void SetSize(int width, int height)
			{
				Data.Size = Math.Max(1, width) + "," + Math.Max(1, height);
			}
		}
	}
}
