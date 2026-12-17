namespace HHG.Messages.Runtime
{
    internal class Handler : System.IComparable<Handler>
    {
        public SubscriptionId SubscriptionId { get; private set; }

        private System.Delegate handler;
        private int sortOrder;

        public Handler(SubscriptionId subscriptionId, System.Delegate wrappedHandler, int order)
        {
            SubscriptionId = subscriptionId;
            handler = wrappedHandler;
            sortOrder = order;
        }

        public void InvokeAction(object message)
        {
            if (handler is System.Action action)
            {
                action();
            }
            else if (handler is System.Action<object> actionWithParam)
            {
                actionWithParam(message);
            }
        }

        public object InvokeFunc(object message)
        {
            if (handler is System.Func<object> func)
            {
                return func();
            }
            else if (handler is System.Func<object, object> funcWithParam)
            {
                return funcWithParam(message);
            }
            return default;
        }

        public int CompareTo(Handler other)
        {
            return sortOrder.CompareTo(other.sortOrder);
        }
    }
}