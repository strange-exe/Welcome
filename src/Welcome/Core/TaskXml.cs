using System.Xml.Linq;

namespace Welcome.Core;

/// <summary>Builds Task Scheduler XML for one trigger, so nothing stays running between greetings.
/// Schema: https://learn.microsoft.com/en-us/windows/win32/taskschd/task-scheduler-schema (element order matters).</summary>
public static class TaskXml
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    public static string TaskName(Trigger t) => t == Trigger.SignIn ? "Welcome greeting (sign-in)" : "Welcome greeting (unlock)";

    public static string Argument(Trigger t) => t == Trigger.SignIn ? "--show signin" : "--show unlock";

    public static string Build(string exePath, string userId, Trigger trigger)
    {
        if (trigger == Trigger.Preview) throw new ArgumentException("Preview has no scheduled task.", nameof(trigger));
        if (string.IsNullOrWhiteSpace(exePath)) throw new ArgumentException("No program path.", nameof(exePath));
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("No user.", nameof(userId));

        XElement triggerElement = trigger == Trigger.SignIn
            ? new XElement(Ns + "LogonTrigger",
                new XElement(Ns + "Enabled", "true"),
                new XElement(Ns + "UserId", userId))
            : new XElement(Ns + "SessionStateChangeTrigger",
                new XElement(Ns + "Enabled", "true"),
                new XElement(Ns + "UserId", userId),
                new XElement(Ns + "StateChange", "SessionUnlock"));

        // schtasks /XML reads the file as UTF-16, which is how Autostart writes it.
        var doc = new XDocument(new XDeclaration("1.0", "UTF-16", null),
            new XElement(Ns + "Task", new XAttribute("version", "1.2"),
                new XElement(Ns + "RegistrationInfo",
                    new XElement(Ns + "Description", "Shows a short full-screen greeting. Change it in Welcome's settings.")),
                new XElement(Ns + "Triggers", triggerElement),
                new XElement(Ns + "Principals",
                    new XElement(Ns + "Principal", new XAttribute("id", "Author"),
                        new XElement(Ns + "UserId", userId),
                        new XElement(Ns + "LogonType", "InteractiveToken"),
                        new XElement(Ns + "RunLevel", "LeastPrivilege"))),
                new XElement(Ns + "Settings",
                    new XElement(Ns + "MultipleInstancesPolicy", "IgnoreNew"),
                    new XElement(Ns + "DisallowStartIfOnBatteries", "false"),
                    new XElement(Ns + "StopIfGoingOnBatteries", "false"),
                    new XElement(Ns + "ExecutionTimeLimit", "PT1M"),
                    // 7 (the default) is below-normal CPU and I/O priority, which makes the animation stutter.
                    new XElement(Ns + "Priority", "4")),
                new XElement(Ns + "Actions", new XAttribute("Context", "Author"),
                    new XElement(Ns + "Exec",
                        new XElement(Ns + "Command", exePath),
                        new XElement(Ns + "Arguments", Argument(trigger))))));

        return doc.Declaration + doc.ToString();
    }
}
