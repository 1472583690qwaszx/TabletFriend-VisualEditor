using System;
using System.Timers;
using System.Windows;

namespace TabletFriend.TabletMode
{
	public static class ToolbarAutohider
	{
		private static Timer _timer;

		static ToolbarAutohider()
		{
			_timer = new Timer(1000);
			_timer.AutoReset = true;
			_timer.Start();
			_timer.Elapsed += OnElapsed;
		}

		private static bool _firstRun = true;
		private static bool _oldValue = false;


		private static void OnElapsed(object sender, ElapsedEventArgs e)
		{
			try
			{
				var tabletMode = TabletModeDetector.IsTabletMode;

				// 关键：启动后的第一次检查只记录当前状态，不再“立刻最小化”。
				// 旧逻辑会在启动约 1 秒后把工具栏隐藏，用户看到的就是窗口一闪，
				// 然后以为程序退出了。
				if (_firstRun)
				{
					_firstRun = false;
					_oldValue = tabletMode;
					App.Log("Autohide first check: tabletMode=" + tabletMode + " (no window change)");
					return;
				}

				if (tabletMode == _oldValue)
				{
					return;
				}
				_oldValue = tabletMode;

				var app = Application.Current;
				if (app == null)
				{
					return;
				}
				app.Dispatcher.Invoke(
					() =>
					{
						if (!AppState.Settings.ToolbarAutohideEnabled)
						{
							return;
						}
						if (tabletMode)
						{
							EventBeacon.SendEvent(Events.Maximize);
						}
						else
						{
							EventBeacon.SendEvent(Events.Minimize);
						}
					}
				);
			}
			catch (Exception ex)
			{
				// 定时器回调里的异常不能被吞掉后继续抛到线程池，否则会直接结束进程。
				App.Log("Autohide timer failed: " + ex);
			}
		}

		public static void StopWatching()
		{
			_timer.Stop();
		}
		public static void StartWatching()
		{
			_timer.Start();
		}
	}
}
