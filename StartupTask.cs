using System;
using System.IO;
using System.Security.Principal;

namespace FixMic
{
    internal sealed class StartupTask
    {
        private const int TaskNotFound = unchecked((int)0x80070002);
        private const int LogonTrigger = 9;
        private const int ExecuteAction = 0;
        private const int CreateOrUpdate = 6;
        private const int InteractiveToken = 3;
        private readonly string executable;
        private readonly string userId;
        private readonly string taskName;

        internal StartupTask(string executable)
        {
            this.executable = executable;
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                userId = identity.User.Value;
                string account = identity.Name.Substring(identity.Name.LastIndexOf('\\') + 1);
                taskName = "Fix Mic (" + account + ")";
            }
        }

        internal bool IsEnabled()
        {
            dynamic service = Connect();
            dynamic task = FindTask(service.GetFolder(@"\"));
            if (task == null || !task.Enabled)
                return false;

            dynamic action = task.Definition.Actions.Item(1);
            return string.Equals((string)action.Path, executable, StringComparison.OrdinalIgnoreCase)
                && (string)action.Arguments == "--startup";
        }

        internal void SetEnabled(bool enabled)
        {
            dynamic service = Connect();
            dynamic folder = service.GetFolder(@"\");
            if (!enabled)
            {
                dynamic task = FindTask(folder);
                if (task != null)
                    task.Enabled = false;
                return;
            }

            dynamic definition = service.NewTask(0);
            definition.RegistrationInfo.Description = "Mantém o volume do microfone padrão em 100% após o login.";
            definition.RegistrationInfo.Author = "Fix Mic";
            definition.Principal.UserId = userId;
            definition.Principal.LogonType = InteractiveToken;
            definition.Settings.ExecutionTimeLimit = "PT0S";
            definition.Settings.DisallowStartIfOnBatteries = false;
            definition.Settings.StopIfGoingOnBatteries = false;

            dynamic trigger = definition.Triggers.Create(LogonTrigger);
            trigger.UserId = userId;

            dynamic action = definition.Actions.Create(ExecuteAction);
            action.Path = executable;
            action.Arguments = "--startup";
            action.WorkingDirectory = Path.GetDirectoryName(executable);
            folder.RegisterTaskDefinition(taskName, definition, CreateOrUpdate, userId,
                null, InteractiveToken, null);
        }

        private static object Connect()
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            service.Connect();
            return service;
        }

        private object FindTask(dynamic folder)
        {
            try
            {
                return folder.GetTask(taskName);
            }
            catch (Exception error)
            {
                if (error.HResult == TaskNotFound)
                    return null;
                throw;
            }
        }
    }
}
