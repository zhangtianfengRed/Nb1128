namespace BuildTool.Core
{
    internal interface IBuildStep
    {
        string Name { get; }
        bool IsEnabled(BuildContext context);
        StepResult Execute(BuildContext context);
    }
}

