namespace HHG.Messages.Runtime
{
    public interface ICancellable
    {
        CancellationToken CancellationToken { get; }

        void Cancel() => CancellationToken.Cancel();

        event System.Action Completed
        {
            add => CancellationToken.Completed += value;
            remove => CancellationToken.Completed -= value;
        }

        event System.Action Cancelled
        {
            add => CancellationToken.Cancelled += value;
            remove => CancellationToken.Cancelled -= value;
        }
    }

    // Extension method required since Unity does not
    // fully support default implementations just yet
    public static class CancellableExtensions
    {
        public static void Cancel(this ICancellable cancellable) => cancellable.Cancel();
        public static void OnCancelled(this ICancellable cancellable, System.Action action) => cancellable.Cancelled += action;
        public static void OnCompleted(this ICancellable cancellable, System.Action action) => cancellable.Completed += action;
    }
}