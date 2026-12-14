using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

// Compile in a disposable test install, never the distribution directory.
internal static class TestDesktop
{
    [STAThread]
    static int Main(string[] args)
    {
        string profile = Path.GetFullPath(args[0]);
        Directory.CreateDirectory(profile);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var app = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ClippedUp.exe"));
        var type = app.GetType("Studio", true);
        type.GetField("Data", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, profile);
        var studio = (Form)Activator.CreateInstance(type, true);
        studio.ShowInTaskbar = false;
        studio.WindowState = FormWindowState.Normal;
        studio.Opacity = 0;
        var view = studio.Controls.OfType<WebView2>().Single();
        var timeout = new Timer { Interval = 90000 };
        timeout.Tick += delegate { Console.Error.WriteLine("Desktop test timed out"); Environment.Exit(2); };
        timeout.Start();
        studio.Shown += async delegate {
            try
            {
                for (;;)
                {
                    await Task.Delay(250);
                    if (view.CoreWebView2 == null) continue;
                    string ready = await view.ExecuteScriptAsync("!!document.querySelector('#layoutsMenu [aria-pressed=true]')");
                    if (ready == "true") break;
                }
                Console.WriteLine("PASS: WebView2 loaded " + view.CoreWebView2.DocumentTitle);
                await view.ExecuteScriptAsync("const title = document.getElementById('projectTitleInput'); title.value = 'Close check'; title.dispatchEvent(new Event('input'));");
                studio.Close();
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); Environment.Exit(3); }
        };
        Application.Run(studio);
        if (!File.ReadAllText(Path.Combine(profile, "workspace_state", "project.json")).Contains("Close check"))
            throw new Exception("The last edit was not saved.");
        Console.WriteLine("PASS: last keystroke persisted on close.");
        return 0;
    }
}
