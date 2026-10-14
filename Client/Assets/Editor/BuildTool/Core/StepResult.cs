using System;

namespace BuildTool.Core
{
    internal sealed class StepResult
    {
        internal string StepName { get; }
        internal bool Succeeded { get; }
        internal BuildErrorCode ErrorCode { get; }
        internal string Message { get; }
        internal TimeSpan Duration { get; }

        internal StepResult(string stepName, bool succeeded, BuildErrorCode errorCode, string message, TimeSpan duration)
        {
            StepName = stepName;
            Succeeded = succeeded;
            ErrorCode = errorCode;
            Message = message;
            Duration = duration;
        }

        internal static StepResult Success(string stepName, TimeSpan duration, string message = "")
            => new StepResult(stepName, true, BuildErrorCode.Succeeded, message, duration);

        internal static StepResult Fail(string stepName, BuildErrorCode errorCode, TimeSpan duration, string message)
            => new StepResult(stepName, false, errorCode, message, duration);
    }
}

