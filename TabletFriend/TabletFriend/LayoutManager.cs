using System;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Printing;
using System.Windows;
using TabletFriend.Actions;
using TabletFriend.Models;
using WindowsInput.Events;
using WpfAppBar;

namespace TabletFriend
{
	public class LayoutManager
	{
		private static LayoutModel _fallbackLayout = new LayoutModel()
		{
			Buttons = {
				new ButtonModel()
				{
					Text = "错误",
					Action = new KeyAction(KeyCode.N),
					Size = new Vector2(4, 2)
				}
			}
		};


		public LayoutLoadResult LastLoadResult;

		public LayoutManager()
		{
			EventBeacon.Subscribe(Events.FilesChanged, OnFilesChanged);
			EventBeacon.Subscribe(Events.ChangeLayout, OnChangeLayout);
		}


		private void OnFilesChanged(object[] args)
		{
			Application.Current.Dispatcher.Invoke(
				delegate
				{
					// Full reload every time.
					LoadLayout(AppState.CurrentLayoutName);
					LastLoadResult = LayoutLoadResult.RequiresRedock;
				}
			);
		}

		private void OnChangeLayout(object[] obj)
		{
			var firstLoad = AppState.CurrentLayout == null;
			var path = (string)obj[0];

			var isManual = true;
			if (obj.Length > 1)
			{
				var method = (LayoutChangeMethod)obj[1];
				if (method == LayoutChangeMethod.Automatic)
				{
					isManual = false;
				}
			}

			if (isManual)
			{
				AppState.LastManuallySetLayout = path;
			}

			LoadLayout(path);
			if (firstLoad)
			{
				LastLoadResult = LayoutLoadResult.RequiresRedock;
			}

			if (!firstLoad)
			{
				EventBeacon.SendEvent(Events.UpdateSettings);
			}
		}


		public void LoadLayout(string path)
		{
			Debug.WriteLine("正在加载布局 " + path);

			LastLoadResult = LayoutLoadResult.Default;

			if (AppState.Layouts == null || AppState.Layouts.Count == 0)
			{
				MessageBox.Show(
					"未找到任何布局！",
					"布局加载失败",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
				return;
			}
			if (!AppState.Layouts.TryGetValue(path, out var layout))
			{
				if (AppState.Layouts.ContainsKey("default"))
				{
					MessageBox.Show(
						"无法加载 '" + path + "'，将尝试使用默认布局。",
						"布局加载失败",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					layout = AppState.Layouts["default"];
				}
				else
				{
					MessageBox.Show(
						"未找到默认布局！请确保存在有效的 'default.yaml' 布局文件。",
						"布局配置错误",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					layout = _fallbackLayout;
				}
			}

			if (AppState.CurrentLayout != null)
			{
				AppState.CurrentLayout.Dispose();
			}

			if (layout == null)// || layout == AppState.CurrentLayout)
			{
				return;
			}

			if (AppState.CurrentLayout != null && !AppState.CurrentLayout.IsSameWidth(layout))
			{
				LastLoadResult = LayoutLoadResult.RequiresRedock;
			}
			AppState.CurrentLayout = layout;
			//UiFactory.CreateUi(AppState.CurrentLayout, _window);
			AppState.CurrentLayoutName = Path.GetFileNameWithoutExtension(path);
			EventBeacon.SendEvent(Events.DockingChanged, AppState.Settings.DockingMode);
		}

	}

	public enum LayoutLoadResult
	{
		Default,
		RequiresRedock,
	}
}
