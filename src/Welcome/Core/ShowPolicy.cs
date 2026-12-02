namespace Welcome.Core;

public static class ShowPolicy
{
    /// <summary>Whether to greet now. Preview always shows; the others follow the user's switches and, for
    /// "once a day", the date of the last greeting (null when there has been none).</summary>
    public static bool ShouldShow(Settings settings, Trigger trigger, DateOnly? lastShown, DateOnly today)
    {
        var s = settings.Normalized();
        switch (trigger)
        {
            case Trigger.Preview: return true;
            case Trigger.SignIn when !s.OnSignIn: return false;
            case Trigger.Unlock when !s.OnUnlock: return false;
        }
        return s.Frequency == Frequency.EveryTime || lastShown != today;
    }
}
