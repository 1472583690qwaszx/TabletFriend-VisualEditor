using Microsoft.Win32;
using System;
using System.IO;

namespace TabletFriend
{
	public class AutostartManager
	{
		private const string _key = "TabletFriend";
		private const string _runKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

		private static readonly string _appPath =
			'"' + Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TabletFriend.exe") + '"';

		public static bool IsAutostartSet
		{
			get
			{
				try
				{
					using (var key = GetKey())
					{
						if (key == null)
						{
							return false;
						}
						return (string)key.GetValue(_key) == _appPath;
					}
				}
				catch (Exception ex)
				{
					App.Log("Autostart read failed: " + ex);
					return false;
				}
			}
		}

		public static void SetAutostart()
		{
			try
			{
				if (IsAutostartSet)
				{
					return;
				}
				using (var key = GetKey())
				{
					if (key == null)
					{
						App.Log("Autostart skipped: Run registry key not available.");
						return;
					}
					key.SetValue(_key, _appPath);
				}
			}
			catch (Exception ex)
			{
				// Registry permissions must never prevent the app from starting.
				App.Log("Autostart set failed: " + ex);
			}
		}

		public static void ResetAutostart()
		{
			try
			{
				if (!IsAutostartSet)
				{
					return;
				}
				using (var key = GetKey())
				{
					if (key == null)
					{
						return;
					}
					key.DeleteValue(_key, false);
				}
			}
			catch (Exception ex)
			{
				App.Log("Autostart reset failed: " + ex);
			}
		}

		private static RegistryKey GetKey() =>
			Registry.CurrentUser.OpenSubKey(_runKeyPath, true);
	}
}
