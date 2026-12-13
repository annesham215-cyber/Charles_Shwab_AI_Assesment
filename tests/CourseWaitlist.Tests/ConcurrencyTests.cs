using CourseWaitlist;
using Xunit;
using static CourseWaitlist.Tests.TestSupport;

namespace CourseWaitlist.Tests;

public class ConcurrencyTests
{
    [Fact]
    public void ParallelEnrollments_NeverExceedCapacity_AndEveryoneIsPlacedExactlyOnce()
    {
        const int capacity = 10, learners = 200;
        var ids = Enumerable.Range(1, learners).Select(i => $"learner{i}").ToList();
        var (svc, _) = Create(capacity, ids);

        var results = new System.Collections.Concurrent.ConcurrentBag<EnrollResult>();
        Parallel.ForEach(ids, new ParallelOptions { MaxDegreeOfParallelism = 32 },
            id => results.Add(svc.Enroll(id)));

        var snap = svc.GetSnapshot();
        Assert.Equal(capacity, snap.Enrolled.Count);
        Assert.Equal(learners - capacity, snap.Waitlist.Count);
        Assert.Equal(capacity, results.Count(r => r.Status == EnrollStatus.Enrolled));
        Assert.Equal(learners - capacity, results.Count(r => r.Status == EnrollStatus.Waitlisted));
        AssertInvariants(snap);
    }

    [Fact]
    public void ContendedEnrollments_ReleasedTogether_NeverOverfillSeats()
    {
        // Many short rounds, with all threads released at the same instant, to maximise contention
        // on the check-capacity-then-add step. Probabilistic by nature: a failure proves a race,
        // a pass is evidence (not proof) that the lock works.
        const int rounds = 300, threads = 16, capacity = 3;
        for (var round = 0; round < rounds; round++)
        {
            var ids = Enumerable.Range(1, threads).Select(i => $"r{round}-learner{i}").ToList();
            var (svc, _) = Create(capacity, ids);
            using var start = new ManualResetEventSlim(false);

            var tasks = ids.Select(id => Task.Factory.StartNew(() =>
            {
                start.Wait();
                return svc.Enroll(id);
            }, TaskCreationOptions.LongRunning)).ToArray();

            start.Set();
            Task.WaitAll(tasks);

            var snap = svc.GetSnapshot();
            Assert.Equal(capacity, snap.Enrolled.Count);
            Assert.Equal(threads - capacity, snap.Waitlist.Count);
            AssertInvariants(snap);
        }
    }

    [Fact]
    public void ParallelDuplicateEnrollments_OfOneLearner_CreateExactlyOneRecord()
    {
        var (svc, _) = Create(1, new[] { "ana" });

        Parallel.For(0, 100, _ => svc.Enroll("ana"));

        var snap = svc.GetSnapshot();
        Assert.Equal(new[] { "ana" }, snap.Enrolled);
        Assert.Empty(snap.Waitlist);
    }

    [Fact]
    public void ParallelDrops_IncludingRepeats_PromoteExactlyTheFrontOfTheQueue()
    {
        const int capacity = 10, learners = 100;
        var ids = Enumerable.Range(1, learners).Select(i => $"learner{i}").ToList();
        var (svc, _) = Create(capacity, ids);
        Parallel.ForEach(ids, id => svc.Enroll(id));

        var before = svc.GetSnapshot();
        var expectedPromoted = before.Waitlist.Take(capacity).ToList();

        // Every enrolled learner is dropped twice, all concurrently.
        var drops = before.Enrolled.Concat(before.Enrolled).ToList();
        var results = new System.Collections.Concurrent.ConcurrentBag<DropResult>();
        Parallel.ForEach(drops, new ParallelOptions { MaxDegreeOfParallelism = 32 },
            id => results.Add(svc.Drop(id)));

        Assert.Equal(capacity, results.Count(r => r.Status == DropStatus.Dropped));
        Assert.Equal(capacity, results.Count(r => r.Status == DropStatus.AlreadyDropped));

        var after = svc.GetSnapshot();
        Assert.Equal(expectedPromoted.OrderBy(x => x, StringComparer.OrdinalIgnoreCase), after.Enrolled);
        Assert.Equal(before.Waitlist.Skip(capacity), after.Waitlist);   // FIFO order of the rest untouched
        AssertInvariants(after);
    }
}
