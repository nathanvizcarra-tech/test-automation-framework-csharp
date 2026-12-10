using NUnit.Framework;

// Test classes may run at the same time, as many as the suite's NumberOfTestWorkers; tests of one class run in turn
[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
