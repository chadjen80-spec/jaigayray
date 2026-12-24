namespace Mercurialz
{
    /// <summary>Legal state changes. Kept pure so tests can check fairness rules without a scene.</summary>
    public static class SuspectTransitions
    {
        public static bool CanTransition(SuspectState from, SuspectState to)
        {
            if (from == to) return false;
            switch (to)
            {
                case SuspectState.Idle:
                case SuspectState.Wander:
                case SuspectState.Interact:
                    return from <= SuspectState.Suspicious;
                case SuspectState.Suspicious: return from <= SuspectState.Interact;
                case SuspectState.Alert: return from <= SuspectState.Suspicious;
                case SuspectState.Flee: return from == SuspectState.Alert || from == SuspectState.Hide;
                case SuspectState.Hide: return from == SuspectState.Flee;
                case SuspectState.Surrender: return from == SuspectState.Flee || from == SuspectState.Hide;
                case SuspectState.Intercepted: return from == SuspectState.Surrender;
                case SuspectState.CaseCompleted: return from == SuspectState.Intercepted;
                default: return false;
            }
        }
    }
}
