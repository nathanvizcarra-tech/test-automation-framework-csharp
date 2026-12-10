using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using NUnit.Framework.Internal.Commands;
using TestAutomation.Core.Helpers;

namespace TestAutomation.Core.Testing;

/// <summary>
/// Runs a failed test again, up to <c>maxRetry</c> times (a run parameter, 0 by default), and reports the last
/// result. NUnit's own <c>[Retry]</c> takes a fixed number only.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RetryFailedAttribute : NUnitAttribute, IRepeatTest
{
    public TestCommand Wrap(TestCommand command) => new RetryCommand(command);

    private sealed class RetryCommand(TestCommand innerCommand) : DelegatingTestCommand(innerCommand)
    {
        private static readonly LogHelper Logger = LogHelper.For<RetryFailedAttribute>();

        public override TestResult Execute(TestExecutionContext context)
        {
            int maxRetry = ParameterHelper.GetInt(Constants.MaxRetry, 0);
            for (int retry = 0; ; retry++)
            {
                try
                {
                    context.CurrentResult = innerCommand.Execute(context);
                }
                catch (Exception e)
                {
                    context.CurrentResult.RecordException(e);
                }
                if (context.CurrentResult.ResultState.Status != TestStatus.Failed || retry >= maxRetry)
                {
                    return context.CurrentResult;
                }
                string failure = context.CurrentResult.Message ?? "";
                context.CurrentResult = context.CurrentTest.MakeTestResult();
                context.CurrentRepeatCount++;
                Logger.Warn("Retry {Retry}/{MaxRetry} after: {Failure:l}", retry + 1, maxRetry, failure);
            }
        }
    }
}
