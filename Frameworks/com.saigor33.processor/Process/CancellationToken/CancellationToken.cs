namespace saigor33.Processor
{
    public class CancellationToken : ICancellationToken
    {
        public bool isCancelRequested { get; private set; }

        public void RequestCancel()
        {
            isCancelRequested = true;
        }
    }
}