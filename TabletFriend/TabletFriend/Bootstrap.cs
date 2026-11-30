using System.Runtime.CompilerServices;

namespace TabletFriend
{
	/// <summary>
	/// 在任何 WPF 代码之前先写一行日志。
	/// 如果连这行都没有，说明问题发生在 .NET 运行时加载/单文件解压阶段，
	/// 而不是应用代码里。
	/// </summary>
	internal static class Bootstrap
	{
		[ModuleInitializer]
		internal static void Initialize()
		{
			App.Log("Module initializer");
		}
	}
}
