using System;
using System.IO;

namespace TabletFriend
{
	/// <summary>
	/// 便携版不做任何“安装到 AppData”的迁移。
	/// 旧版会在首次启动时询问是否复制到 AppData，然后杀掉当前进程；
	/// 在部分机器上复制或启动新进程失败时，表现就是托盘图标一闪就消失。
	/// 这里只记录“已首次启动”，程序始终在解压目录原地运行。
	/// </summary>
	public static class Installer
	{
		public static void TryInstall()
		{
			if (!AppState.Settings.FirstLaunch)
			{
				return;
			}

			AppState.Settings.FirstLaunch = false;
			try
			{
				AppState.Settings.Save();
				App.Log("首次启动标记已写入，使用便携模式（不迁移到 AppData）");
			}
			catch (Exception ex)
			{
				// 例如程序放在只读目录，写不了 settings.yaml，也不影响运行。
				App.Log("写入首次启动标记失败: " + ex);
			}
		}
	}
}
