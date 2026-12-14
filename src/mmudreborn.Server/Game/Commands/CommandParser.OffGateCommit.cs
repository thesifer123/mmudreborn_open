namespace mmudreborn.Server;

// A command routed off the world gate because it waits on typed input (REROLL / SUICIDE's password) takes the gate
// itself for the part that changes the world, as TRAIN STATS's commit does (CharacterCreation.TrainAsync).
public partial class CommandParser
{
    /// <summary>Set by GameSession while an off-gate command runs, so its handler knows to take the gate. Elsewhere
    /// (tests, or a caller already holding the gate) it is false and the body just runs.</summary>
    internal bool RunningOffGate { get; set; }

    private async Task RunUnderWorldGateAsync(string label, Func<Task> body)
    {
        if (!RunningOffGate)
        {
            await body();
            return;
        }

        await _world.WorldStateGate.WaitAsync();
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        mmudreborn.Game.GameDiagnostics.MarkGateAcquired(label);
        try
        {
            await body();
        }
        finally
        {
            mmudreborn.Game.GameDiagnostics.RecordGateHold(label, started);
            mmudreborn.Game.GameDiagnostics.MarkGateReleased();
            _world.WorldStateGate.Release();
        }
    }
}
