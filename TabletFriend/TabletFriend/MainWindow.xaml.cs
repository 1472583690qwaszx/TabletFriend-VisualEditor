using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using TabletFriend.Docking;
using TabletFriend.TabletMode;
using WpfAppBar;

namespace TabletFriend
{
	/// <summary>
	/// Interaction logic for MainWindow.xaml
	/// </summary>
	public partial class MainWindow : Window, INotifyPropertyChanged
	{
		private LayoutManager _layout;
		private ThemeManager _theme;
		private LayoutListManager _layoutList;
		private ThemeListManager _themeList;
		private AutomaticLayoutSwitcher _layoutSwitcher;
		private TrayManager _tray;
		private FileManager _file;

		public event PropertyChangedEventHandler PropertyChanged;

		private void OnPropertyChanged(string property)
		{
			// i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev i hate bizdev
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
		}

		public MainWindow()
		{
			App.Log("MainWindow ctor begin");

			AppFocusMonitor focusMonitor = null;
			try
			{
				// Has to be at the very top or else it hangs on startup.
				focusMonitor = new AppFocusMonitor();
				App.Log("AppFocusMonitor created");
			}
			catch (Exception ex)
			{
				App.Log("AppFocusMonitor failed: " + ex);
			}

			SystemEvents.DisplaySettingsChanged += OnSizeChanged;

			Directory.SetCurrentDirectory(AppState.CurrentDirectory);
			App.Log("Current directory: " + AppState.CurrentDirectory);

			Topmost = true;
			InitializeComponent();
			App.Log("InitializeComponent done");
			MouseDown += OnMouseDown;

			try
			{
				_file = new FileManager();
				App.Log("FileManager created");
			}
			catch (Exception ex)
			{
				App.Log("FileManager failed: " + ex);
				MessageBox.Show(
					"无法读取 files 文件夹：" + Environment.NewLine + Environment.NewLine
					+ ex.Message + Environment.NewLine + Environment.NewLine
					+ "请确认已完整解压压缩包，files 文件夹必须和 TabletFriend.exe 在同一目录。",
					"文件缺失",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
			}

			try
			{
				ToggleManager.Init();
				App.Log("ToggleManager.Init done");
			}
			catch (Exception ex)
			{
				App.Log("ToggleManager.Init failed: " + ex);
			}

			_theme = new ThemeManager();
			_layout = new LayoutManager();
			App.Log("Theme and layout managers created");

			try
			{
				Settings.Load();
				App.Log("Settings.Load done");
			}
			catch (Exception ex)
			{
				App.Log("Settings.Load failed: " + ex);
				AppState.Settings = new Settings();
			}

			try
			{
				Installer.TryInstall();
				App.Log("Installer done");
			}
			catch (Exception ex)
			{
				App.Log("Installer failed: " + ex);
			}

			_ = UpdateChecker.Check();
			App.Log("UpdateChecker started");


			_layoutList = new LayoutListManager();
			_themeList = new ThemeListManager();
			ContextMenu = new System.Windows.Controls.ContextMenu();
			App.Log("Menu managers created");

			OnUpdateLayoutList();
			App.Log("OnUpdateLayoutList done");

			if (focusMonitor != null)
			{
				_layoutSwitcher = new AutomaticLayoutSwitcher(focusMonitor);
				App.Log("AutomaticLayoutSwitcher created");
			}

			_tray = new TrayManager(this, _layoutList, _themeList, focusMonitor);
			App.Log("TrayManager created");

			try
			{
				if (AppState.Settings.AddToAutostart)
				{
					AutostartManager.SetAutostart();
				}
				else
				{
					AutostartManager.ResetAutostart();
				}
				App.Log("Autostart done");
			}
			catch (Exception ex)
			{
				App.Log("Autostart failed: " + ex);
			}

			
			EventBeacon.Subscribe(Events.ToggleMinimize, OnToggleMinimize);
			EventBeacon.Subscribe(Events.Maximize, OnMaximize);
			EventBeacon.Subscribe(Events.Minimize, OnMinimize);
			EventBeacon.Subscribe(Events.UpdateLayoutList, OnUpdateLayoutList);
			EventBeacon.Subscribe(Events.ChangeLayout, OnUpdateLayoutList);
			EventBeacon.Subscribe(Events.DockingChanged, OnDockingChanged);

			try
			{
				// 启动后直接显示工具栏。旧版依赖托盘图标唤出，
				// 如果托盘图标被 Windows 收进“隐藏的图标”，用户就会以为什么都没发生。
				Visibility = Visibility.Visible;
				App.Log("Toolbar shown");
			}
			catch (Exception ex)
			{
				App.Log("Show toolbar failed: " + ex);
			}

			App.Log("MainWindow ctor end");
		}


		private void OnSizeChanged(object sender, EventArgs eventArgs)
		{
			UiFactory.CreateUi(AppState.CurrentLayout, this);
		}


		private double _maxOpacity;
		public double MaxOpacity
		{
			get => _maxOpacity;
			set
			{
				_maxOpacity = value;
				OnPropertyChanged(nameof(MaxOpacity));
			}
		}


		private double _minOpacity;
		public double MinOpacity
		{
			get => _minOpacity;
			set
			{
				_minOpacity = value;
				OnPropertyChanged(nameof(MinOpacity));
			}
		}


		private void OnUpdateLayoutList(object[] obj = null)
		{
			// Secondary quick access context menu.
			Application.Current.Dispatcher.Invoke(
				() =>
				{
					ContextMenu.Items.Clear();
					DockingMenuFactory.CreateDockingMenu(ContextMenu);

					ContextMenu.Items.Add(new Separator());
					var items = _layoutList.GetClonedItems();
					foreach (var item in items)
					{
						ContextMenu.Items.Add(item);
					}
				}
			);
		}

		private void OnMouseDown(object sender, MouseButtonEventArgs e)
		{
			if (
				e.ChangedButton == MouseButton.Left
				&& AppState.Settings.DockingMode == DockingMode.None
			)
			{
				DragMove();
			}
		}

		private void OnDockingChanged(params object[] args)
		{
			var side = (DockingMode)args[0];

			if (side != DockingMode.None && side != AppState.Settings.DockingMode)
			{
				AppBarFunctions.SetAppBar(this, DockingMode.None);
			}
			
			AppState.Settings.DockingMode = side;

			UiFactory.CreateUi(AppState.CurrentLayout, this);
			
			if (Visibility == Visibility.Visible)
			{
				AppBarFunctions.SetAppBar(this, side, _layout.LastLoadResult == LayoutLoadResult.RequiresRedock);
			}

			if (side != DockingMode.None)
			{
				MinOpacity = AppState.CurrentLayout.MaxOpacity;
				MaxOpacity = AppState.CurrentLayout.MaxOpacity;
				BeginAnimation(OpacityProperty, null);
				Opacity = AppState.CurrentLayout.MaxOpacity;
			}
			else
			{
				MinOpacity = AppState.CurrentLayout.MinOpacity;
				MaxOpacity = AppState.CurrentLayout.MaxOpacity;
				BeginAnimation(OpacityProperty, null);
				Opacity = AppState.CurrentLayout.MaxOpacity;
				BeginAnimation(OpacityProperty, FadeOut);
			}


			EventBeacon.SendEvent(Events.UpdateSettings);
		}


		protected override void OnSourceInitialized(EventArgs e)
		{
			base.OnSourceInitialized(e);

			// Makes it so the window doesn't hold focus.
			var helper = new WindowInteropHelper(this);
			SetWindowLong(
				helper.Handle,
				GWL_EXSTYLE,
				GetWindowLong(helper.Handle, GWL_EXSTYLE) | WS_EX_NOACTIVATE
			);

			EventBeacon.SendEvent(Events.DockingChanged, AppState.Settings.DockingMode);
		}

		private static bool _firstToggle = true;

		private void OnToggleMinimize(object[] obj)
		{
			// Regular minimize doesn't work without the taskbar icon.
			// The window just derps out and stays at the bottom left corner.
			// There are workarounds, but they make an icon flash in the taskbar
			// for a split second. This is the best solution I found.
			if (Visibility == Visibility.Collapsed || Visibility == Visibility.Hidden)
			{
				Visibility = Visibility.Visible;
				if (!_firstToggle)
				{				
					AppBarFunctions.SetAppBar(this, AppState.Settings.DockingMode);
				}
				else
				{
					// On first launch the toolbar spergs out. This seems to fix it. Maybe. Mostly. :(
					Thread.Sleep(500);
					AppBarFunctions.SetAppBar(this, AppState.Settings.DockingMode);
					Thread.Sleep(100);
					AppBarFunctions.SetAppBar(this, DockingMode.None);
					Thread.Sleep(100);
					AppBarFunctions.SetAppBar(this, AppState.Settings.DockingMode);
					_firstToggle = false;
				}
			}
			else
			{
				AppBarFunctions.SetAppBar(this, DockingMode.None);
				Visibility = Visibility.Hidden;
			}
		}

		private void OnMinimize(object[] obj)
		{
			if (Visibility == Visibility.Visible)
			{
				AppBarFunctions.SetAppBar(this, DockingMode.None);
				Visibility = Visibility.Hidden;
			}
		}

		private void OnMaximize(object[] obj)
		{
			if (Visibility == Visibility.Collapsed || Visibility == Visibility.Hidden)
			{
				Visibility = Visibility.Visible;
				AppBarFunctions.SetAppBar(this, AppState.Settings.DockingMode);
			}
		}


		private const int GWL_EXSTYLE = -20;
		private const int WS_EX_NOACTIVATE = 0x08000000;

		[DllImport("user32.dll")]
		public static extern IntPtr SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

		[DllImport("user32.dll")]
		public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
	}
}
