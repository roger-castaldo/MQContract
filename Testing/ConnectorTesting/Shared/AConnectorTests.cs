using ConnectorTesting.Messages;
using MQContract;
using MQContract.Interfaces;
using MQContract.Interfaces.Service;
using MQContract.Messages;

namespace ConnectorTesting;

#pragma warning disable MSTEST0085 // '[TestClass]' should not be applied to abstract classes
[TestClass]
#pragma warning restore MSTEST0085 // '[TestClass]' should not be applied to abstract classes
public abstract class AConnectorTests 
{
    public TestContext TestContext { get; set; }

    protected abstract ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken);

    #region helpers
    private static async Task<IContractedConnection> CreateContractConnectionAsync(IMessageServiceConnection messageServiceConnection)
    {
        var contractConnection = await ContractConnection.Instance(messageServiceConnection)
            .RegisterMessageContextAsync(new TestMessageContext());
        Assert.IsNotNull(contractConnection);
        return contractConnection;
    }
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(100);
    private static async Task<bool> WaitForCount<T>(IEnumerable<T> values, int count, TimeSpan maxTime, CancellationToken token)
            where T : class
    {
        var task = new Task(() =>
        {
            while (values.Count()<count && !token.IsCancellationRequested)
                Task.Delay(Delay, token).Wait();
        });
        task.Start();
        return (await Task.WhenAny(task, Task.Delay(maxTime, token))) == task || values.Count()>=count;
    }

    private static async Task Cleanup(IContractedConnection contractConnection, ISubscription? subscription = null)
    {
        if (subscription!=null)
        {
            await subscription.EndAsync();
            await subscription.DisposeAsync();
        }
        await contractConnection.CloseAsync();
        await contractConnection.DisposeAsync();
    }
    #endregion

    private static readonly IEnumerable<TransmissionMessage<Announcement>> TestAnnouncements = [
        new (new Announcement("Hello World!"), Header: new MessageHeader([new("test-key1", "test-value1")])),
        new (new Announcement("Welcome to Pub/Sub testing."), Header: new MessageHeader([new("test-key2", "test-value2")])),
        new (new Announcement("This is a test message."), Header: new MessageHeader([new("test-key3", "test-value3")])),
        new (new Announcement("MQContract is great for messaging!"), Header: new MessageHeader([new("test-key4", "test-value4")])),
        new (new Announcement("Testing message delivery and error handling."), Header: new MessageHeader([new("test-key5", "test-value5")]))
    ];

    [TestMethod]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task TestPubSub()
    {
        var token = TestContext.CancellationToken;
        token.ThrowIfCancellationRequested();
        var receivedMessages = new List<IReceivedMessage<Announcement>>();
        var errors = new List<Exception>();
        var contractConnection = await CreateContractConnectionAsync(await ProduceConnectionAsync(token));

        Assert.IsNotNull(contractConnection);

        var subscription = await contractConnection.SubscribeAsync<Announcement>(async message =>
        {
            receivedMessages.Add(message);
            await Task.CompletedTask;
        }, error =>
        {
            errors.Add(error);
        },
        group: "TestGroup",
        cancellationToken: token);

        Assert.IsNotNull(subscription);

        await Task.Delay(TimeSpan.FromSeconds(30), token);

        var results = new List<TransmissionResult>();

        foreach (var message in TestAnnouncements)
        {
            var result = await contractConnection.PublishAsync<Announcement>(message, cancellationToken: token);
            results.Add(result);
        }

        Assert.IsTrue(results.All(r => !r.IsError), message: $"Publish failed {results.First(r => r.IsError).Error}");

        var success = await WaitForCount(receivedMessages, TestAnnouncements.Count(), TimeSpan.FromMinutes(2), token);

        await Cleanup(contractConnection, subscription);

        Assert.IsTrue(success);

        Assert.HasCount(TestAnnouncements.Count(), receivedMessages);
        Assert.IsEmpty(errors, message: $"Unexpected errors occurred: {string.Join(", ", errors.Select(e => e.Message))}");
        foreach (var message in TestAnnouncements)
        {
            var receivedMessage = receivedMessages.FirstOrDefault(m => Equals(m.Message.Message, message.Message.Message));
            Assert.IsNotNull(receivedMessage);
            Assert.AreEqual(message.Message.Message, receivedMessage.Message.Message);
            Assert.AreEqual(message.Header!.Count, receivedMessage.Headers.Count);
            Assert.IsTrue(message.Header.AsEnumerable().All(h => Equals(h.Value, receivedMessage.Headers[h.Key])));
        }
    }

    protected const string BulkPubSubTopic = "BulkAnnouncement";

    [TestMethod]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task TestBulkPubSub()
    {
        var token = TestContext.CancellationToken;
        token.ThrowIfCancellationRequested();

        var receivedMessages = new List<IReceivedMessage<Announcement>>();
        var errors = new List<Exception>();
        var contractConnection = await CreateContractConnectionAsync(await ProduceConnectionAsync(token));

        var subscription = await contractConnection.SubscribeAsync<Announcement>(async message =>
        {
            receivedMessages.Add(message);
            await Task.CompletedTask;
        }, error =>
        {
            errors.Add(error);
        },
        group: "TestBulkGroup",
        channel: BulkPubSubTopic,
        cancellationToken: token);

        Assert.IsNotNull(subscription);

        await Task.Delay(TimeSpan.FromSeconds(30), token);

        var results = await contractConnection.BulkPublishAsync(TestAnnouncements, channel: BulkPubSubTopic, cancellationToken: token);

        Assert.IsTrue(results.All(r => !r.IsError), message: $"Publish failed {results.First(r => r.IsError).Error}");

        var success = await WaitForCount(receivedMessages, TestAnnouncements.Count(), TimeSpan.FromMinutes(2), token);

        await Cleanup(contractConnection, subscription);

        Assert.IsTrue(success);

        Assert.HasCount(TestAnnouncements.Count(), receivedMessages);
        Assert.IsEmpty(errors, message: $"Unexpected errors occurred: {string.Join(", ", errors.Select(e => e.Message))}");
        foreach (var message in TestAnnouncements)
        {
            var receivedMessage = receivedMessages.FirstOrDefault(m => Equals(m.Message.Message, message.Message.Message));
            Assert.IsNotNull(receivedMessage);
            Assert.AreEqual(message.Message.Message, receivedMessage.Message.Message);
            Assert.AreEqual(message.Header!.Count, receivedMessage.Headers.Count);
            Assert.IsTrue(message.Header.AsEnumerable().All(h => Equals(h.Value, receivedMessage.Headers[h.Key])));
        }
    }

    private static readonly IEnumerable<TransmissionMessage<Prompt>> TestPrompts = [
        new (new Prompt("Bob","Loblaw"), Header: new MessageHeader([new("test-key1", "test-value1")])),
        new (new Prompt("Fred","Flintstone"), Header: new MessageHeader([new("test-key2", "test-value2")])),
        new (new Prompt("Barney","Rubble"), Header: new MessageHeader([new("test-key3", "test-value3")]))
    ];

    [TestMethod]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task TestQueryResponse()
    {
        var token = TestContext.CancellationToken;
        token.ThrowIfCancellationRequested();

        var receivedMessages = new List<IReceivedMessage<Prompt>>();
        var errors = new List<Exception>();
        var contractConnection = await CreateContractConnectionAsync(await ProduceConnectionAsync(token));

        var subscription = await contractConnection.SubscribeQueryAsyncResponseAsync<Prompt, Reply>(async message =>
        {
            receivedMessages.Add(message);
            return new(new($"Greeting {message.Message.FirstName} {message.Message.LastName}"), message.Headers.AsEnumerable().Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)));
        }, error =>
        {
            errors.Add(error);
        },
        group: "TestQueryGroup",
        cancellationToken: token);

        Assert.IsNotNull(subscription);

        await Task.Delay(TimeSpan.FromSeconds(30), token);

        var results = new List<QueryResult<Reply>>();

        foreach (var message in TestPrompts)
            results.Add(await contractConnection.QueryAsync<Prompt, Reply>(message, timeout: TimeSpan.FromMinutes(1), cancellationToken: token));

        await Cleanup(contractConnection, subscription);

        Assert.IsTrue(results.All(r => !r.IsError));

        Assert.HasCount(TestPrompts.Count(), receivedMessages);
        Assert.HasCount(TestPrompts.Count(), results);
        Assert.IsEmpty(errors, message: $"Unexpected errors occurred: {string.Join(", ", errors.Select(e => e.Message))}");
        foreach (var message in TestPrompts)
        {
            var receivedMessage = receivedMessages.FirstOrDefault(m => Equals(m.Message, message.Message));
            Assert.IsNotNull(receivedMessage);
            Assert.AreEqual(message.Message, receivedMessage.Message);
            Assert.AreEqual(message.Header!.Count, receivedMessage.Headers.Count);
            Assert.IsTrue(message.Header.AsEnumerable().All(h => Equals(h.Value, receivedMessage.Headers[h.Key])));
        }

        for (var x = 0; x<results.Count; x++)
        {
            var result = results[x];
            var message = TestPrompts.ElementAt(x);
            Assert.AreEqual($"Greeting {message.Message.FirstName} {message.Message.LastName}", result.Result?.Greeting);
            Assert.AreEqual(message.Header!.Count, result.Header.Count);
            Assert.IsTrue(message.Header.AsEnumerable().All(h => Equals(h.Value, result.Header[h.Key])));
        }
    }

    [TestMethod]
    [Timeout(300_000, CooperativeCancellation = true)]
    public async Task TestPing()
    {
        var token = TestContext.CancellationToken;
        token.ThrowIfCancellationRequested();

        var contractConnection = await CreateContractConnectionAsync(await ProduceConnectionAsync(token));

        await Task.Delay(TimeSpan.FromSeconds(30), token);

        var result1 = await contractConnection.PingAsync();

        Assert.IsNotNull(result1);

        await Task.Delay(TimeSpan.FromMinutes(1), token);

        var result2 = await contractConnection.PingAsync();

        Assert.IsNotNull(result2);

        Assert.AreNotEqual(result1, result2);

        await Cleanup(contractConnection);
    }
}
