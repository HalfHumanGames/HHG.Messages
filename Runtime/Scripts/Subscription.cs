namespace HHG.Messages.Runtime
{
    public struct Subscription : System.IDisposable
    {
        internal readonly SubscriptionId subscriptionId;

        internal Subscription(SubscriptionId subscriptionId)
        {
            this.subscriptionId = subscriptionId;
        }

        public void Dispose()
        {
            Message.Unsubscribe(this);
        }
    }
}