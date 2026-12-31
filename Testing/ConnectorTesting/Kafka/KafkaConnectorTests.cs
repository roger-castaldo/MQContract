using Confluent.Kafka;
using Confluent.Kafka.Admin;
using ConnectorTesting;
using ConnectorTesting.Harnesses;
using MQContract.Interfaces.Service;
using MQContract.Kafka;

namespace Kafka;

[TestClass]
public class KafkaConnectorTests : AConnectorTests
{
    private static readonly string[] RequiredTopics = new[]
    {
        "Announcement",
        "Prompt",
        "PromptResponse",
        BulkPubSubTopic
    };
    private static KafkaTestHarness? kafkaTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        kafkaTestHarness = new KafkaTestHarness();
        await kafkaTestHarness.StartAsync();
        var config = new AdminClientConfig()
        {
            BootstrapServers = kafkaTestHarness.BootstrapAddress
        };
        using var adminClient = new AdminClientBuilder(config).Build();
        foreach (var topic in RequiredTopics)
        {
            var ts = new TopicSpecification
            {
                Name = topic,
                NumPartitions = 1,
                ReplicationFactor = 1
            };
            try
            {
                // Confluent's CreateTopicsAsync accepts TopicSpecification collection
                await adminClient.CreateTopicsAsync([ts], new CreateTopicsOptions { RequestTimeout = TimeSpan.FromSeconds(30) });
            }
            catch (CreateTopicsException e)
            {
                // e.Results contains individual TopicResult with errors if creation fails for some topics
                foreach (var r in e.Results)
                {
                    if (r.Error.Code != ErrorCode.TopicAlreadyExists)
                    {
                        throw new Exception($"Failed to create topic {r.Topic}: {r.Error.Reason}");
                    }
                }
            }
        }
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (kafkaTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
    {
        Assert.IsNotNull(kafkaTestHarness);
        return ValueTask.FromResult<IMessageServiceConnection>(new Connection(new()
        {
            ClientId="TestPubSub",
            BootstrapServers = kafkaTestHarness.BootstrapAddress
        }));
    }
}