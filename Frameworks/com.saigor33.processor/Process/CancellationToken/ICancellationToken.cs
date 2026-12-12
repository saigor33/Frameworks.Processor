namespace saigor33.Processor
{
    public interface ICancellationToken
    {
        bool isCancelRequested { get; }
    }
}