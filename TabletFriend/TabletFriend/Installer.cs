using System;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace TabletFriend
{
	public static class Installer
	{
		private static readonly string _preferredDirectory =
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TabletFriend");

		public static void TryInstall()
		{
			if (!AppState.Settings.FirstLaunch)
			{
				return;
			}
			if (AppState.CurrentDirectory.TrimEnd('\\') == _preferredDirectory.TrimEnd('\\'))
			{
				return;
			}
			var result = MessageBox.Show(
				"欢迎使用 TabletFriend 中文版！使用说明请查看 https://github.com/1472583690qwaszx/TabletFriend-VisualEditor#readme 。是否将程序移动到 AppData 目录？",
				"欢迎使用",
				MessageBoxButton.YesNo,
				MessageBoxImage.Question
			);
			if (result == MessageBoxResult.Yes)
			{
				try
				{
					if (Directory.Exists(_preferredDirectory))
					{
						MessageBox.Show(
							"检测到另一个 TabletFriend 版本，'files' 目录将被覆盖。" +
							"旧版本的布局、主题和图标会移动到 'files.backup'。" +
							Environment.NewLine +
							"注意：如果从 1.0 升级到 2.0，布局和主题结构已发生变化。" +
							"自定义布局可能需要手动迁移，说明请查看 https://github.com/1472583690qwaszx/TabletFriend-VisualEditor#readme 。",
							"版本更新",
							MessageBoxButton.OK
						);
						if (Directory.Exists(Path.Combine(_preferredDirectory, "files")))
						{
							DirectoryCopy(
								Path.Combine(_preferredDirectory, "files"),
								Path.Combine(_preferredDirectory, "files.backup")
							);
						}
					}
					DirectoryCopy(AppState.CurrentDirectory, _preferredDirectory, "*.dll");
					DirectoryCopy(AppState.CurrentDirectory, _preferredDirectory, "*.exe");
					DirectoryCopy(AppState.CurrentDirectory, _preferredDirectory, "*.json");
					Process.Start(Path.Combine(_preferredDirectory, "TabletFriend.exe"));
				}
				catch (Exception e)
				{
					MessageBox.Show(
						"复制文件失败：'" + e.Message + "'。请关闭其他 TabletFriend 实例后重试。",
						"操作失败",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
				}
				Process.GetCurrentProcess().Kill();
				Environment.Exit(0);
			}
		}


		private static void DirectoryCopy(string sourceDirName, string destDirName, string pattern = "*.*")
		{
			// Get the subdirectories for the specified directory.
			DirectoryInfo dir = new DirectoryInfo(sourceDirName);

			if (!dir.Exists)
			{
				throw new DirectoryNotFoundException(
					"源目录不存在或无法访问："
					+ sourceDirName);
			}

			DirectoryInfo[] dirs = dir.GetDirectories();

			// If the destination directory doesn't exist, create it.       
			Directory.CreateDirectory(destDirName);

			// Get the files in the directory and copy them to the new location.
			FileInfo[] files = dir.GetFiles(pattern);
			foreach (FileInfo file in files)
			{
				string tempPath = Path.Combine(destDirName, file.Name);
				file.CopyTo(tempPath, true);
			}


			foreach (DirectoryInfo subdir in dirs)
			{
				string tempPath = Path.Combine(destDirName, subdir.Name);
				DirectoryCopy(subdir.FullName, tempPath);
			}
		}
	}
}
