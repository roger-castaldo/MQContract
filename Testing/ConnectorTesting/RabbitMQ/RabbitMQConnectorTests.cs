using ConnectorTesting;
using ConnectorTesting.Harnesses;
using MQContract.Interfaces.Service;
using MQContract.RabbitMQ;
using RabbitMQ.Client;

namespace RabbitMQ;

[TestClass]
public class RabbitMQConnectorTests : AConnectorTests
{
    private static readonly string[] RequiredTopics = new[]
    {
        "Announcement",
        "Prompt",
        BulkPubSubTopic
    };
    private static RabbitMQTestHarness? rabbitMQTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        rabbitMQTestHarness = new RabbitMQTestHarness();
        await rabbitMQTestHarness.StartAsync();
        await using var serviceConnection = GetConnection();
        foreach (var topic in RequiredTopics)
            await serviceConnection.ExchangeDeclareAsync(topic, ExchangeType.Fanout);
    }

    private static Connection GetConnection()
    {
        Assert.IsNotNull(rabbitMQTestHarness);
        var factory = new ConnectionFactory()
        {
            ClientProvidedName = "TestConnection",
            Uri = new Uri(rabbitMQTestHarness.ConnectionString)
        };
        return new(factory);
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (rabbitMQTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
        => ValueTask.FromResult<IMessageServiceConnection>(GetConnection());
}