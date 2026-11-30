using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using TabletFriend.Docking;
using TabletFriend.TabletMode;
using WpfAppBar;

namespace TabletFriend
{
	public class TrayManager
	{
		private TaskbarIcon _icon;
		private MenuItem _autostartMenuItem;
		private MenuItem _autoUpdateMenuItem;
		private MenuItem _autohideMenuItem;
		private MenuItem _perAppLayoutsMenuItem;
		private readonly string _iconPathBlack = AppState.CurrentDirectory + "/files/icons/tray/tray_black.ico";
		private readonly string _iconPathWhite = AppState.CurrentDirectory + "/files/icons/tray/tray_white.ico";
		private readonly MainWindow _window;
		private readonly LayoutListManager _layoutList;
		private readonly ThemeListManager _themeList;
		private Editor.LayoutEditorWindow _layoutEditor;

		private AppFocusMonitor _focusMonitor;
		private MenuItem _focusedApp;
		public TrayManager(MainWindow window, LayoutListManager layoutList, ThemeListManager themeList, AppFocusMonitor focusMonitor)
		{
			_window = window;
			_layoutList = layoutList;
			_themeList = themeList;
			_focusMonitor = focusMonitor;

			_icon = new TaskbarIcon();
			_icon.ToolTipText = "TabletFriend 中文可视化版";

			try
			{
				// 先用彩色的应用图标：它在浅色和深色任务栏上都看得见。
				// 旧的纯黑/纯白图标在对应背景下几乎“透明”，用户会以为程序没启动。
				var appIconPath = Path.Combine(AppState.CurrentDirectory, "logo.ico");
				if (File.Exists(appIconPath))
				{
					_icon.Icon = new Icon(appIconPath);
					App.Log("Tray icon: logo.ico");
				}
				else if (_isLightTheme)
				{
					_icon.Icon = new Icon(_iconPathBlack);
					App.Log("Tray icon: tray_black.ico");
				}
				else
				{
					_icon.Icon = new Icon(_iconPathWhite);
					App.Log("Tray icon: tray_white.ico");
				}
			}
			catch (Exception ex)
			{
				App.Log("Tray icon load failed: " + ex);
				_icon.Icon = SystemIcons.Application;
			}

			_icon.Visibility = Visibility.Visible;
			_icon.ContextMenu = new ContextMenu();
			_icon.TrayLeftMouseDown += MouseDown;

			if (App.IsFirstRun)
			{
				try
				{
					_icon.ShowBalloonTip(
						"TabletFriend 已启动",
						"工具栏已显示。点击右下角托盘图标可以隐藏或重新显示工具栏；如果看不到图标，请点任务栏的 ^ 展开隐藏图标。",
						BalloonIcon.Info
					);
				}
				catch (Exception ex)
				{
					App.Log("Balloon tip failed: " + ex);
				}
			}

			CreateMenu();
			App.Log("TrayManager initialized");

			EventBeacon.Subscribe(Events.ChangeLayout, OnUpdateLayoutList);
			EventBeacon.Subscribe(Events.FilesChanged, OnUpdateLayoutList);
		}

		private void MouseDown(object sender, RoutedEventArgs e)
		{
			EventBeacon.SendEvent(Events.ToggleMinimize);
		}

		private void OnUpdateLayoutList(object[] obj = null)
		{
			// Secondary quick access context menu.
			Application.Current.Dispatcher.Invoke(
				() =>
				{
					_icon.ContextMenu.Items.Clear();
					_icon.ContextMenu = new ContextMenu();
					CreateMenu();
				}
			);
		}

		private void CreateMenu()
		{
			_icon.ContextMenu.Items.Add(_layoutList.CloneMenu());
			_icon.ContextMenu.Items.Add(_themeList.CloneMenu());

			DockingMenuFactory.CreateDockingMenu(_icon.ContextMenu);

			var settings = new MenuItem() { Header = "设置" };

			if (AppState.Settings.AddToAutostart)
			{
				_autostartMenuItem = AddSubmenuItem(settings, "取消开机自动启动", OnAutostartToggle);
			}
			else
			{
				_autostartMenuItem = AddSubmenuItem(settings, "开机自动启动", OnAutostartToggle);
			}

			if (AppState.Settings.UpdateCheckingEnabled)
			{
				_autoUpdateMenuItem = AddSubmenuItem(settings, "关闭更新检查", OnAutoUpdateToggle);
			}
			else
			{
				_autoUpdateMenuItem = AddSubmenuItem(settings, "开启更新检查", OnAutoUpdateToggle);
			}

			if (AppState.Settings.ToolbarAutohideEnabled)
			{
				_autohideMenuItem = AddSubmenuItem(settings, "关闭工具栏自动隐藏", OnAutohideToggle);
				ToolbarAutohider.StartWatching();
			}
			else
			{
				_autohideMenuItem = AddSubmenuItem(settings, "开启工具栏自动隐藏", OnAutohideToggle);
				ToolbarAutohider.StopWatching();
			}

			if (AppState.Settings.PerAppLayoutsEnabled)
			{
				_perAppLayoutsMenuItem = AddSubmenuItem(settings, "关闭按应用切换布局", OnPerAppLayoutsToggle);
			}
			else
			{
				_perAppLayoutsMenuItem = AddSubmenuItem(settings, "开启按应用切换布局", OnPerAppLayoutsToggle);
			}

			AddSubmenuItem(settings, "可视化布局编辑器…", OnOpenLayoutEditor);
			AddSubmenuItem(settings, "打开文件目录…", OnOpenLayoutsDirectory);
			_focusedApp = AddSubmenuItem(settings, "当前应用：无");
			if (_focusMonitor != null)
			{
				_focusMonitor.OnAppChanged += OnAppChanged;
			}
			_icon.ContextMenu.Items.Add(settings);

			_icon.ContextMenu.Items.Add(new Separator());
			AddMenuItem("关于", OnAbout);
			AddMenuItem("退出", OnQuit);
		}

		private void OnAppChanged(string app)
		{
			_focusedApp.Dispatcher.Invoke(
				() =>
				{
					_focusedApp.Header = "当前应用：" + app;
				}
			);
		}

		private void OnAutostartToggle(object sender, RoutedEventArgs e)
		{
			AppState.Settings.AddToAutostart = !AppState.Settings.AddToAutostart;

			if (AppState.Settings.AddToAutostart)
			{
				AutostartManager.SetAutostart();
				_autostartMenuItem.Header = "取消开机自动启动";
			}
			else
			{
				AutostartManager.ResetAutostart();
				_autostartMenuItem.Header = "开机自动启动";
			}
			EventBeacon.SendEvent(Events.UpdateSettings);
		}

		private void OnAutoUpdateToggle(object sender, RoutedEventArgs e)
		{
			AppState.Settings.UpdateCheckingEnabled = !AppState.Settings.UpdateCheckingEnabled;

			if (AppState.Settings.UpdateCheckingEnabled)
			{
				_autoUpdateMenuItem.Header = "关闭更新检查";
			}
			else
			{
				_autoUpdateMenuItem.Header = "开启更新检查";
			}
			EventBeacon.SendEvent(Events.UpdateSettings);
		}

		private void OnAutohideToggle(object sender, RoutedEventArgs e)
		{
			AppState.Settings.ToolbarAutohideEnabled = !AppState.Settings.ToolbarAutohideEnabled;

			if (AppState.Settings.ToolbarAutohideEnabled)
			{
				_autohideMenuItem.Header = "关闭工具栏自动隐藏";
				ToolbarAutohider.StartWatching();
			}
			else
			{
				_autohideMenuItem.Header = "开启工具栏自动隐藏";
				ToolbarAutohider.StopWatching();
			}
			EventBeacon.SendEvent(Events.UpdateSettings);
		}

		private void OnPerAppLayoutsToggle(object sender, RoutedEventArgs e)
		{
			AppState.Settings.PerAppLayoutsEnabled = !AppState.Settings.PerAppLayoutsEnabled;

			if (AppState.Settings.PerAppLayoutsEnabled)
			{
				_perAppLayoutsMenuItem.Header = "关闭按应用切换布局";
			}
			else
			{
				_perAppLayoutsMenuItem.Header = "开启按应用切换布局";
			}
			EventBeacon.SendEvent(Events.UpdateSettings);
		}


		private void OnAbout(object sender, RoutedEventArgs e)
		{
			var startInfo = new ProcessStartInfo()
			{
				FileName = "https://github.com/1472583690qwaszx/TabletFriend-VisualEditor",
				UseShellExecute = true,
			};
			Process.Start(startInfo);
		}

		private MenuItem AddMenuItem(string header, RoutedEventHandler click = null)
		{
			var item = new MenuItem() { Header = header };
			if (click != null)
			{
				item.Click += click;
			}
			else
			{
				item.IsEnabled = false;
			}
			_icon.ContextMenu.Items.Add(item);
			return item;
		}

		private MenuItem AddSubmenuItem(MenuItem menu, string header, RoutedEventHandler click = null)
		{
			var item = new MenuItem() { Header = header };
			if (click != null)
			{
				item.Click += click;
			}
			else
			{
				item.IsEnabled = false;
			}
			menu.Items.Add(item);
			return item;
		}

		private void OnOpenLayoutEditor(object sender, RoutedEventArgs e)
		{
			if (_layoutEditor == null || !_layoutEditor.IsLoaded)
			{
				_layoutEditor = new Editor.LayoutEditorWindow();
				_layoutEditor.Closed += (s, args) => _layoutEditor = null;
				_layoutEditor.Show();
			}
			else
			{
				if (_layoutEditor.WindowState == WindowState.Minimized)
				{
					_layoutEditor.WindowState = WindowState.Normal;
				}
				_layoutEditor.Activate();
			}
		}


		private void OnOpenLayoutsDirectory(object sender, RoutedEventArgs e)
		{
			var startInfo = new ProcessStartInfo()
			{
				Arguments = Path.Combine(AppState.CurrentDirectory, "files"),
				FileName = "explorer.exe"
			};
			Process.Start(startInfo);
		}


		private void OnQuit(object sender, RoutedEventArgs e)
		{
			var editor = _layoutEditor;
			if (editor != null && editor.IsLoaded)
			{
				editor.Close();
				if (editor.IsLoaded)
				{
					// Closing was cancelled by the editor's unsaved-changes prompt.
					return;
				}
			}
			AppBarFunctions.SetAppBar(_window, DockingMode.None);
			_icon.Dispose();
			EventBeacon.SendEvent(Events.UpdateSettings);
			Process.GetCurrentProcess().Kill();
		}

		private bool _isLightTheme
		{
			get
			{
				var key = Registry.GetValue(
					@"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", 
					"SystemUsesLightTheme", 
					0
				);
				return !(key == null || (int)key == 0);
			}
		}

	}
}
