using System;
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
        studio.FormClosing += (s,e) => Console.WriteLine("Closing. Deferred=" + e.Cancel);
        studio.FormClosed += (s,e) => Console.WriteLine("Closed");
        var diagnostics = new Timer { Interval = 2000 };
        diagnostics.Tick += delegate {
            foreach (string field in new[] {"url","closing","closed","saving","started","embedded"})
            {
                object value = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(studio);
                Console.Write(field + "=" + value + " ");
            }
            Console.WriteLine();
        };
        diagnostics.Start();
        var timeout = new Timer { Interval = 90000 };
        timeout.Tick += delegate {
            Console.Error.WriteLine("Desktop test timed out. " + (view.CoreWebView2 == null ?
                studio.Controls.OfType<Label>().Single().Text : view.CoreWebView2.DocumentTitle));
            Environment.Exit(2);
        };
        timeout.Start();
        studio.Shown += async delegate {
            try
            {
                for (int pass = 0; ; pass++)
                {
                    await Task.Delay(250);
                    if (pass % 40 == 0)
                    {
                        Console.WriteLine("Window status: " + studio.Controls.OfType<Label>().Single().Text);
                        if (view.CoreWebView2 != null)
                            Console.WriteLine(await view.ExecuteScriptAsync("JSON.stringify([document.readyState, document.title, document.querySelector('#toast')?.textContent])"));
                    }
                    if (view.CoreWebView2 == null) continue;
                    string ready = await view.ExecuteScriptAsync("!!document.querySelector('#layoutsMenu [aria-pressed=true]')");
                    if (ready == "true") break;
                }
                Console.WriteLine("PASS: WebView2 loaded " + view.CoreWebView2.DocumentTitle);
                view.CoreWebView2.WebMessageReceived += (s,e) => Console.WriteLine("Reply: " + e.Source + " " + e.WebMessageAsJson);
                await view.ExecuteScriptAsync("const title = document.getElementById('projectTitleInput'); title.value = 'Close check'; title.dispatchEvent(new Event('input'));");
                await Task.Yield();
                Console.WriteLine("Closing window");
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
