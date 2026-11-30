using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace TabletFriend
{
	/// <summary>
	/// Interaction logic for App.xaml
	/// </summary>
	public partial class App : Application
	{
		public static readonly string LogPath =
			Path.Combine(Path.GetTempPath(), "TabletFriend-startup.log");

		private static readonly string _localLogPath =
			Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				"TabletFriend",
				"startup.log"
			);

		/// <summary>
		/// 本次启动前没有 settings.yaml，说明是第一次运行。
		/// 用于显示托盘气泡提示，而不是弹一个阻塞启动的欢迎对话框。
		/// </summary>
		public static bool IsFirstRun = true;

		public static void Log(string message)
		{
			var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine;
			WriteLog(LogPath, line);
			WriteLog(Path.Combine(AppContext.BaseDirectory, "startup.log"), line);
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(_localLogPath));
				WriteLog(_localLogPath, line);
			}
			catch
			{
			}
		}

		private static void WriteLog(string path, string line)
		{
			try
			{
				File.AppendAllText(path, line);
			}
			catch
			{
			}
		}

		protected override void OnStartup(StartupEventArgs e)
		{
			IsFirstRun = !File.Exists(Settings.SettingsPath);

			AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
			{
				try
				{
					Log("AppDomain.UnhandledException: " + args.ExceptionObject);
					MessageBox.Show(
						"程序启动失败：" + Environment.NewLine + Environment.NewLine
						+ args.ExceptionObject + Environment.NewLine + Environment.NewLine
						+ "详细日志：" + LogPath,
						"TabletFriend 错误",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
				}
				catch
				{
				}
			};

			DispatcherUnhandledException += (sender, args) =>
			{
				try
				{
					Log("DispatcherUnhandledException: " + args.Exception);
					MessageBox.Show(
						"程序运行出错：" + Environment.NewLine + Environment.NewLine
						+ args.Exception.Message + Environment.NewLine + Environment.NewLine
						+ "详细日志：" + LogPath,
						"TabletFriend 错误",
						MessageBoxButton.OK,
						MessageBoxImage.Error
					);
					args.Handled = true;
				}
				catch
				{
				}
			};

			TaskScheduler.UnobservedTaskException += (sender, args) =>
			{
				Log("UnobservedTaskException: " + args.Exception);
				args.SetObserved();
			};

			Log("OnStartup begin");
			Log("Version: " + Assembly.GetExecutingAssembly().GetName().Version);
			Log("OS: " + Environment.OSVersion);
			Log("BaseDirectory: " + AppContext.BaseDirectory);
			Log("FirstRun: " + IsFirstRun);

			base.OnStartup(e);
			Log("OnStartup end");
		}
	}
}
