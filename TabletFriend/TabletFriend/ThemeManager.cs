using System.Windows;
using TabletFriend.Models;
using WpfAppBar;

namespace TabletFriend
{
	public class ThemeManager
	{
		/// <summary>
		/// If all else fails, use this theme.
		/// </summary>
		private static ThemeModel _fallbackTheme = new ThemeModel();
		
		public ThemeManager()
		{
			EventBeacon.Subscribe(Events.FilesChanged, OnFilesChanged);
			EventBeacon.Subscribe(Events.ChangeTheme, OnChangeTheme);
		}


		private void OnFilesChanged(object[] args)
		{
			Application.Current.Dispatcher.Invoke(
				delegate
				{
					LoadTheme(AppState.CurrentThemeName);
				}
			);
		}

		private void OnChangeTheme(object[] obj)
		{
			var firstLoad = AppState.CurrentTheme == null;
			var path = (string)obj[0];

			LoadTheme(path);
			if (!firstLoad)
			{
				EventBeacon.SendEvent(Events.UpdateSettings);
			}
		}


		public void LoadTheme(string path)
		{
			if (AppState.Themes == null || AppState.Themes.Count == 0)
			{
				MessageBox.Show(
					"未找到任何主题！",
					"主题加载失败",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
				return;
			}
			if (!AppState.Themes.TryGetValue(path, out var theme))
			{
				if (AppState.Themes.ContainsKey("default"))
				{
					MessageBox.Show(
						"无法加载 '" + path + "'，将尝试使用默认主题。",
						"主题加载失败",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					theme = AppState.Themes["default"];
				}
				else
				{
					MessageBox.Show(
						"未找到默认主题！请确保存在有效的 'default.yaml' 主题文件。",
						"主题配置错误",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);

					theme = _fallbackTheme;
				}
			}

			if (theme == null)
			{
				return;
			}

			AppState.CurrentTheme = theme;
			AppState.CurrentThemeName = path;
		}

	}
}
