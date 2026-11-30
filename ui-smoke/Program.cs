using System;
using System.IO;
using System.Windows.Threading;
using TabletFriend;
using TabletFriend.Editor;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var logPath = Environment.GetEnvironmentVariable("UI_SMOKE_LOG")
            ?? Path.Combine(AppContext.BaseDirectory, "ui-smoke.log");
        void L(string message)
        {
            File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine);
        }

        try
        {
            L("UI smoke start");
            var app = new App();
            app.InitializeComponent();
            L("App resources loaded");

            var editor = new LayoutEditorWindow();
            L("LayoutEditorWindow constructed");
            editor.Show();
            L("LayoutEditorWindow shown");

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (sender, args) =>
            {
                timer.Stop();
                L("UI-SMOKE-OK");
                Environment.Exit(0);
            };
            timer.Start();
            Dispatcher.Run();
        }
        catch (Exception ex)
        {
            L("UI-SMOKE-FAIL: " + ex);
            Environment.Exit(2);
        }
    }
}
