using System;
using System.Drawing;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Fix Mic")]
[assembly: AssemblyProduct("Fix Mic")]
[assembly: AssemblyDescription("Bloqueio do microfone padrão em 100%")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace FixMic
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool fromStartup = args.Length == 1 && args[0] == "--startup";
            string instance;
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                instance = @"Local\FixMic." + identity.User.Value;

            using (var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, instance + ".Show"))
            using (var mutex = new Mutex(false, instance))
            {
                bool ownsMutex;
                try
                {
                    ownsMutex = mutex.WaitOne(0);
                }
                catch (AbandonedMutexException)
                {
                    ownsMutex = true;
                }

                if (!ownsMutex)
                {
                    if (!fromStartup)
                        showRequest.Set();
                    return;
                }

                try
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    using (var app = new FixMicContext(showRequest, icon, fromStartup))
                        Application.Run(app);
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }
        }
    }

    internal sealed class FixMicContext : ApplicationContext
    {
        private readonly MicrophoneLock microphone = new MicrophoneLock();
        private readonly EventWaitHandle showRequest;
        private readonly FixMicWindow window;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem toggle;
        private readonly System.Windows.Forms.Timer timer;
        private MicrophoneStatus lastStatus;
        private int lastError;

        internal FixMicContext(EventWaitHandle showRequest, Icon icon, bool fromStartup)
        {
            this.showRequest = showRequest;
            window = new FixMicWindow(icon, new StartupTask(Application.ExecutablePath));
            window.ToggleRequested += ToggleLock;
            window.QuitRequested += ExitThread;

            menu = new ContextMenuStrip();
            menu.Items.Add("Abrir Fix Mic", null, delegate { OpenWindow(); });
            toggle = (ToolStripMenuItem)menu.Items.Add("Pausar bloqueio", null, delegate { ToggleLock(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Sair", null, delegate { ExitThread(); });

            tray = new NotifyIcon { Icon = icon, Text = "Fix Mic", ContextMenuStrip = menu, Visible = true };
            tray.MouseDoubleClick += delegate { OpenWindow(); };

            microphone.SetActive(true);
            RefreshStatus();
            timer = new System.Windows.Forms.Timer { Interval = 125 };
            timer.Tick += delegate
            {
                if (showRequest.WaitOne(0))
                    OpenWindow();

                microphone.Check();
                if (lastStatus != microphone.Status || lastError != microphone.LastError)
                    RefreshStatus();
            };
            timer.Start();

            if (!fromStartup)
                OpenWindow();
        }

        private void OpenWindow()
        {
            if (!window.Visible)
            {
                window.RefreshStartup();
                window.Show();
            }

            window.Activate();
        }

        private void ToggleLock()
        {
            microphone.SetActive(!microphone.Active);
            microphone.Check();
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            lastStatus = microphone.Status;
            lastError = microphone.LastError;
            string title = window.ShowMicrophoneStatus(lastStatus, lastError);
            toggle.Text = microphone.Active ? "Pausar bloqueio" : "Ativar bloqueio";
            tray.Text = "Fix Mic · " + title;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                tray.Visible = false;
                tray.Dispose();
                menu.Dispose();
                window.Dispose();
                microphone.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
