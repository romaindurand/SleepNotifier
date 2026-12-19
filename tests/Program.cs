using System;
using SleepNotifier;

var tracker = new SleepTracker<int>();

Check(!tracker.Update(Array.Empty<int>()), "An empty world produces no update.");
Check(tracker.Update(new[] { 1, 2 }), "Two arrivals in one sample produce an update.");
Check(tracker.JustEntered(1) && tracker.JustEntered(2), "Both new sleepers are announced.");
Check(!tracker.Update(new[] { 2, 1 }), "A stable set produces no update.");
Check(!tracker.JustEntered(1) && !tracker.JustEntered(2), "Sleeping players are announced once.");
Check(tracker.Update(new[] { 2, 3 }), "One departure and one arrival produce an update at the same count.");
Check(tracker.JustEntered(3) && !tracker.JustEntered(2), "Only the new sleeper is announced.");
Check(tracker.Update(new[] { 2 }), "A departure refreshes clients.");
Check(!tracker.JustEntered(2), "The remaining sleeper keeps the previous announcement.");
Check(tracker.Update(Array.Empty<int>()), "Clients are updated when the last sleeper leaves.");
Check(tracker.Update(new[] { 2 }) && tracker.JustEntered(2), "Getting back into bed produces a new announcement.");
tracker.Reset();
Check(tracker.Update(new[] { 2 }) && tracker.JustEntered(2), "A new session starts with an empty set.");

Console.WriteLine("12 sleep tracker checks passed.");

static void Check(bool success, string scenario)
{
    if (!success)
        throw new InvalidOperationException(scenario);
}
