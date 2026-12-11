using System;
using System.Drawing;
using System.Windows.Forms;

namespace FixMic
{
    internal sealed class FixMicWindow : Form
    {
        private static readonly Color Page = Color.FromArgb(244, 247, 251);
        private static readonly Color Ink = Color.FromArgb(24, 40, 65);
        private static readonly Color Muted = Color.FromArgb(70, 88, 109);
        private static readonly Color Accent = Color.FromArgb(29, 78, 184);
        private static readonly Color Green = Color.FromArgb(11, 104, 78);
        private readonly StartupTask startupTask;
        private readonly Label status;
        private readonly Label detail;
        private readonly Button toggle;
        private readonly CheckBox startup;
        private readonly Label startupStatus;
        private bool updatingStartup;

        internal event Action ToggleRequested;
        internal event Action QuitRequested;

        internal FixMicWindow(Icon icon, StartupTask startupTask)
        {
            this.startupTask = startupTask;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(396, 339);
            Font = new Font("Segoe UI", 10f);
            Text = "Fix Mic";
            Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Page;
            ForeColor = Ink;

            var card = new Panel { BackColor = Color.White, Bounds = new Rectangle(18, 18, 360, 156) };
            Controls.Add(card);
            card.Controls.Add(MakeLabel("Microfone padrão", 16, 12, 327, 22, Font, Muted));
            card.Controls.Add(MakeLabel("100%", 13, 32, 327, 65,
                new Font(Font.FontFamily, 34f, FontStyle.Bold), Ink));
            status = MakeLabel("", 16, 98, 327, 22, new Font(Font, FontStyle.Bold), Green);
            detail = MakeLabel("", 16, 124, 327, 22, new Font(Font.FontFamily, 9f), Muted);
            status.AccessibleName = "Estado do bloqueio";
            card.Controls.Add(status);
            card.Controls.Add(detail);

            toggle = new Button
            {
                Text = "Pausar bloqueio",
                Bounds = new Rectangle(18, 186, 360, 40),
                BackColor = Accent,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(Font, FontStyle.Bold)
            };
            toggle.FlatAppearance.BorderSize = 0;
            toggle.FlatAppearance.MouseOverBackColor = Color.FromArgb(24, 65, 153);
            toggle.Click += delegate { if (ToggleRequested != null) ToggleRequested(); };
            Controls.Add(toggle);

            startup = new CheckBox
            {
                Text = "Iniciar ao entrar no Windows",
                Bounds = new Rectangle(18, 240, 360, 26)
            };
            startup.CheckedChanged += ChangeStartup;
            Controls.Add(startup);
            startupStatus = MakeLabel("", 38, 267, 340, 20, new Font(Font.FontFamily, 9f), Muted);
            Controls.Add(startupStatus);

            Controls.Add(MakeLabel("Fechar recolhe para a bandeja.", 18, 304, 295, 22,
                new Font(Font.FontFamily, 9f), Muted));
            var quit = new Button
            {
                Text = "Sair",
                Bounds = new Rectangle(318, 300, 60, 27),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Ink,
                BackColor = Color.White
            };
            quit.FlatAppearance.BorderColor = Color.FromArgb(208, 217, 228);
            quit.Click += delegate { if (QuitRequested != null) QuitRequested(); };
            Controls.Add(quit);

            FormClosing += delegate(object sender, FormClosingEventArgs args)
            {
                if (args.CloseReason == CloseReason.UserClosing)
                {
                    args.Cancel = true;
                    Hide();
                }
            };
            ResumeLayout(false);
        }

        internal string ShowMicrophoneStatus(MicrophoneStatus state, int error)
        {
            status.ForeColor = state == MicrophoneStatus.Locked ? Green : Muted;
            toggle.Text = state == MicrophoneStatus.Paused ? "Ativar bloqueio" : "Pausar bloqueio";

            switch (state)
            {
                case MicrophoneStatus.Locked:
                    status.Text = "Bloqueio ativo";
                    detail.Text = "O nível de entrada está em 100%.";
                    break;
                case MicrophoneStatus.Paused:
                    status.Text = "Bloqueio pausado";
                    detail.Text = "O Windows pode voltar a alterar o nível.";
                    break;
                case MicrophoneStatus.NoDevice:
                    status.Text = "Aguardando microfone";
                    detail.Text = "Conecte ou selecione um microfone padrão.";
                    break;
                case MicrophoneStatus.Unavailable:
                    status.Text = "Falha ao fixar o nível";
                    detail.Text = error == 0 ? "Tentando aplicar 100% novamente."
                        : "Nova tentativa automática · erro " + error.ToString("X8");
                    break;
                default:
                    status.Text = "Verificando microfone";
                    detail.Text = "Buscando o dispositivo padrão do Windows.";
                    break;
            }

            return status.Text;
        }

        internal void RefreshStartup()
        {
            updatingStartup = true;
            try
            {
                startup.Checked = startupTask.IsEnabled();
                startupStatus.Text = startup.Checked ? "Ativo no Agendador de Tarefas." : "Início automático desativado.";
            }
            catch (Exception error)
            {
                startupStatus.Text = "Agendador indisponível · " + error.HResult.ToString("X8");
            }
            finally
            {
                updatingStartup = false;
            }
        }

        private void ChangeStartup(object sender, EventArgs args)
        {
            if (updatingStartup)
                return;

            bool requested = startup.Checked;
            try
            {
                startupTask.SetEnabled(requested);
                RefreshStartup();
            }
            catch (Exception error)
            {
                updatingStartup = true;
                startup.Checked = !requested;
                updatingStartup = false;
                startupStatus.Text = "Falha ao salvar o agendamento · " + error.HResult.ToString("X8");
            }
        }

        private static Label MakeLabel(string text, int x, int y, int width, int height, Font font, Color color)
        {
            return new Label
            {
                Text = text,
                Bounds = new Rectangle(x, y, width, height),
                Font = font,
                ForeColor = color,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }
    }
}
