namespace Frameworks.Processor
{
    public interface ICancellationToken
    {
        bool isCancelRequested { get; }
    }
}