using HHG.Messages.Runtime;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;

namespace HHG.Messages.Tests
{
    public class MessageTests
    {
        private class PingMessage { }

        private class OrderMessage { }

        private class SameOrderMessage { }

        private class CancellableMessage : ICancellable
        {
            public CancellationToken CancellationToken { get; } = new CancellationToken();
        }

        private class NumberRequest : IRequest<int>
        {
            public int Response { get; set; }
        }

        private class SumAggregate : IAggregate<int>
        {
            public int Aggregate(int a, int b) => a + b;
        }

        private class CountMessage { }

        private class UnsubscribeMessage { }

        private class DuplicateMessage { }

        private class FuncMessage { }

        private readonly List<Subscription> subscriptions = new List<Subscription>();

        [TearDown]
        public void TearDown()
        {
            foreach (Subscription subscription in subscriptions)
            {
                subscription.Dispose();
            }

            subscriptions.Clear();
        }

        private void Track(Subscription subscription) => subscriptions.Add(subscription);

        [Test]
        public void Broadcast_WithId_InvokesIdAndGlobalHandlers()
        {
            List<string> calls = new List<string>();
            Track(Message.Subscribe<PingMessage>(1, _ => calls.Add("id")));
            Track(Message.Subscribe<PingMessage>(_ => calls.Add("global")));

            Message.Publish(1, new PingMessage());

            CollectionAssert.AreEqual(new[] { "id", "global" }, calls);
        }

        [Test]
        public void Broadcast_WithIdAndNoIdHandlers_StillInvokesGlobalHandlers()
        {
            List<string> calls = new List<string>();
            Track(Message.Subscribe<PingMessage>(_ => calls.Add("global")));

            Message.Publish(2, new PingMessage());

            CollectionAssert.AreEqual(new[] { "global" }, calls);
        }

        [Test]
        public void BroadcastFunc_WithIdAndNoIdHandlers_ReturnsGlobalResults()
        {
            Track(Message.Subscribe<FuncMessage, int>(_ => 7));

            int[] results = Message.Publish<int>(2, new FuncMessage());

            CollectionAssert.AreEqual(new[] { 7 }, results);
        }

        [Test]
        public void Narrowcast_WithId_InvokesOnlyIdHandlers()
        {
            List<string> calls = new List<string>();
            Track(Message.Subscribe<PingMessage>(1, _ => calls.Add("id")));
            Track(Message.Subscribe<PingMessage>(_ => calls.Add("global")));

            Message.PublishTo(1, new PingMessage());

            CollectionAssert.AreEqual(new[] { "id" }, calls);
        }

        [Test]
        public void Publish_WithoutId_DoesNotInvokeIdHandlers()
        {
            List<string> calls = new List<string>();
            Track(Message.Subscribe<PingMessage>(1, _ => calls.Add("id")));
            Track(Message.Subscribe<PingMessage>(_ => calls.Add("global")));

            Message.Publish(new PingMessage());

            CollectionAssert.AreEqual(new[] { "global" }, calls);
        }

        [Test]
        public void Publish_InvokesHandlersInAscendingOrder()
        {
            List<int> calls = new List<int>();
            Track(Message.Subscribe<OrderMessage>(_ => calls.Add(2), 2));
            Track(Message.Subscribe<OrderMessage>(_ => calls.Add(0), 0));
            Track(Message.Subscribe<OrderMessage>(_ => calls.Add(1), 1));

            Message.Publish(new OrderMessage());

            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, calls);
        }

        [Test]
        public void Publish_WithEqualOrders_InvokesHandlersInSubscribeOrder()
        {
            List<int> calls = new List<int>();

            for (int i = 0; i < 20; i++)
            {
                int value = i;
                Track(Message.Subscribe<SameOrderMessage>(_ => calls.Add(value)));
            }

            Message.Publish(new SameOrderMessage());

            CollectionAssert.AreEqual(Enumerable.Range(0, 20), calls);
        }

        [Test]
        public void Cancel_StopsLaterHandlersAndRaisesCancelled()
        {
            List<int> calls = new List<int>();
            bool cancelled = false;
            bool completed = false;
            CancellableMessage message = new CancellableMessage();
            message.OnCancelled(() => cancelled = true);
            message.OnCompleted(() => completed = true);

            Track(Message.Subscribe<CancellableMessage>(msg =>
            {
                calls.Add(0);
                msg.Cancel();
            }, 0));
            Track(Message.Subscribe<CancellableMessage>(_ => calls.Add(1), 1));

            Message.Publish(message);

            CollectionAssert.AreEqual(new[] { 0 }, calls);
            Assert.IsTrue(cancelled);
            Assert.IsFalse(completed);
        }

        [Test]
        public void Publish_WithoutCancel_RaisesCompleted()
        {
            bool completed = false;
            CancellableMessage message = new CancellableMessage();
            message.OnCompleted(() => completed = true);
            Track(Message.Subscribe<CancellableMessage>(_ => { }));

            Message.Publish(message);

            Assert.IsTrue(completed);
        }

        [Test]
        public void Request_ReturnsResponseSetByHandler()
        {
            Track(Message.Subscribe<NumberRequest>(request => request.Response = 42));

            int response = Message.Publish(new NumberRequest());

            Assert.AreEqual(42, response);
        }

        [Test]
        public void Aggregate_CombinesHandlerResults()
        {
            Track(Message.Subscribe<SumAggregate, int>(_ => 1));
            Track(Message.Subscribe<SumAggregate, int>(_ => 2));
            Track(Message.Subscribe<SumAggregate, int>(_ => 3));

            int sum = Message.Publish(new SumAggregate());

            Assert.AreEqual(6, sum);
        }

        [Test]
        public void PublishFunc_WithIdAndNoGlobalHandlers_ReturnsIdResults()
        {
            Track(Message.Subscribe<FuncMessage, int>(1, _ => 5));

            int[] results = Message.Publish<int>(1, new FuncMessage());

            CollectionAssert.AreEqual(new[] { 5 }, results);
        }

        [Test]
        public void Subscribe_SameCallbackTwice_InvokesItOnce()
        {
            int count = 0;
            System.Action<DuplicateMessage> callback = _ => count++;
            Track(Message.Subscribe(callback));
            Track(Message.Subscribe(callback));

            Message.Publish(new DuplicateMessage());

            Assert.AreEqual(1, count);
        }

        [Test]
        public void Unsubscribe_StopsFurtherCalls()
        {
            int count = 0;
            System.Action<CountMessage> callback = _ => count++;
            Message.Subscribe(callback);

            Message.Publish(new CountMessage());
            Message.Unsubscribe(callback);
            Message.Publish(new CountMessage());

            Assert.AreEqual(1, count);
        }

        [Test]
        public void Unsubscribe_DuringPublish_KeepsOtherHandlersRunning()
        {
            List<string> calls = new List<string>();
            Subscription self = default;
            self = Message.Subscribe<UnsubscribeMessage>(_ =>
            {
                calls.Add("self");
                self.Dispose();
            }, 0);
            Track(Message.Subscribe<UnsubscribeMessage>(_ => calls.Add("other"), 1));

            Message.Publish(new UnsubscribeMessage());
            Message.Publish(new UnsubscribeMessage());

            CollectionAssert.AreEqual(new[] { "self", "other", "other" }, calls);
        }
    }
}
