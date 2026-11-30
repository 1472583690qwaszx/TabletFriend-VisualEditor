using System.IO;
using System.Windows;

namespace TabletFriend
{
	public class FileManager
	{
		private FileSystemWatcher _watcher;

		public FileManager()
		{
			try
			{
				_watcher = new FileSystemWatcher();
				_watcher.Path = AppState.FilesRoot;
				_watcher.NotifyFilter = NotifyFilters.FileName
					| NotifyFilters.DirectoryName
					| NotifyFilters.Attributes
					| NotifyFilters.Size
					| NotifyFilters.LastWrite
					| NotifyFilters.LastAccess
					| NotifyFilters.CreationTime
					| NotifyFilters.Security;


				_watcher.Changed += OnChanged;
				_watcher.Created += OnChanged;
				_watcher.Deleted += OnChanged;
				_watcher.EnableRaisingEvents = true;
				_watcher.IncludeSubdirectories = true;

				RefreshLists();
				App.Log("FileManager started");
			}
			catch (System.Exception ex)
			{
				App.Log("FileManager failed: " + ex);
				MessageBox.Show(
					"无法读取 files 文件夹：" + System.Environment.NewLine + System.Environment.NewLine
					+ ex.Message + System.Environment.NewLine + System.Environment.NewLine
					+ "请确认已完整解压压缩包，files 文件夹必须和 TabletFriend.exe 在同一目录。",
					"文件缺失",
					MessageBoxButton.OK,
					MessageBoxImage.Error
				);
			}
		}


		private void OnChanged(object sender, FileSystemEventArgs args)
		{
			RefreshLists();
			EventBeacon.SendEvent(Events.FilesChanged, sender, args);
		}


		private void RefreshLists()
		{
			Application.Current.Dispatcher.Invoke(
				delegate
				{
					var layouts = Importer.ImportLayouts();
					if (AppState.Layouts == null || layouts.Count > 0)
					{
						AppState.Layouts = layouts;
					}
					var themes = Importer.ImportThemes();
					if (AppState.Themes == null || themes.Count > 0)
					{
						AppState.Themes = themes;
					}
				}
			);
			EventBeacon.SendEvent(Events.UpdateThemeList);
			EventBeacon.SendEvent(Events.UpdateLayoutList);
		}
	}
}
