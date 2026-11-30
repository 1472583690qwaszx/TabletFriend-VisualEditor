using System;
using System.IO;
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

		public static void Log(string message)
		{
			var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine;
			try
			{
				File.AppendAllText(LogPath, line);
			}
			catch
			{
			}
			try
			{
				File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "startup.log"), line);
			}
			catch
			{
			}
		}

		protected override void OnStartup(StartupEventArgs e)
		{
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
			base.OnStartup(e);
			Log("OnStartup end");
		}
	}
}
