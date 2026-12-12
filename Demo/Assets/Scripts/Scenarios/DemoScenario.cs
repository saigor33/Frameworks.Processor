namespace Client.Processor.Demo
{
    public enum DemoExecutionMode
    {
        Processor,
        UnityCoroutine
    }

    public enum DemoScenario
    {
        Serial,
        Parallel,
        Exception,
        Abort,
        Cancel,
        Frame
    }
}
