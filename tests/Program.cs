using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

using Loupedeck.T3CodePlugin.T3;

var failed = 0;
void Check(String name, Object expected, Object actual)
{
    var ok = Equals(expected, actual);
    failed += ok ? 0 : 1;
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}" + (ok ? "" : $": expected {expected}, got {actual}"));
}

var start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
ThreadView Thread(String id, ThreadState state, Int32 created = 0, Int32 updated = 0) =>
    new(id, id, "", state, start.AddMinutes(updated), CreatedAt: start.AddMinutes(created));
String Order(params ThreadView[] threads) => String.Join(" ", ThreadModel.Sort(threads).Select(t => t.Id));

Check("threads that need the user come before working ones", "ask failed done work idle", Order(
    Thread("idle", ThreadState.Idle, updated: 9), Thread("work", ThreadState.Running, updated: 8), Thread("done", ThreadState.Done),
    Thread("failed", ThreadState.Failed), Thread("ask", ThreadState.NeedsYou)));
Check("an update does not move a working thread", "new old", Order(
    Thread("old", ThreadState.Running, created: 1, updated: 99), Thread("new", ThreadState.Running, created: 2, updated: 3)));
Check("the newest result comes first", "late early", Order(
    Thread("early", ThreadState.Done, created: 5, updated: 6), Thread("late", ThreadState.Done, created: 1, updated: 7)));

using var json = JsonDocument.Parse("""[{"threadId":"a","status":"running","createdAt":"2026-01-01T00:05:00Z","updatedAt":"2026-01-01T00:09:00Z"}]""");
Check("createdAt is read from T3", start.AddMinutes(5),
    ThreadModel.Parse(json.RootElement, new Dictionary<String, String>(), new HashSet<String>()).Single().CreatedAt);

String Covered(Int32 pressed, Int32 count) =>
    String.Join(" ", Enumerable.Range(1, 27).Where(k => PullRequestLayout.Covers(k, PullRequestLayout.BackKey(pressed), count)));
Check("thread 2 uses page 1 only", "1 2 3", Covered(2, 1));
Check("pull requests that do not fit continue on the next page", "1 2 3 4 5", Covered(2, 4));
Check("thread 5 uses its own page", "4 5 6 7 8 9 10 11", Covered(5, 1));
Check("thread 11 uses its own page", "4 5 6 7 8 9 10 11", Covered(11, 7));
Check("the first pull request follows Back", 0, PullRequestLayout.IndexFor(5, PullRequestLayout.BackKey(5)));

var unread = new UnreadList(_ => { });
ThreadState Shown(ThreadView t) => unread.Apply(new[] { t }).Single().State;
Check("a thread first seen finished counts as read", ThreadState.Idle, Shown(Thread("x", ThreadState.Done, updated: 1)));
Check("a new result is unread", ThreadState.Done, Shown(Thread("x", ThreadState.Done, updated: 2)));
unread.MarkRead(Thread("x", ThreadState.Done, updated: 2));
Check("opening it marks it read", ThreadState.Idle, Shown(Thread("x", ThreadState.Done, updated: 2)));

return failed == 0 ? 0 : 1;
