using ConnectorTesting;
using ConnectorTesting.Harnesses;
using MQContract.Interfaces.Service;
using MQContract.Redis;
using StackExchange.Redis;

namespace Redis;

[TestClass]
public class RedisConnectorTests : AConnectorTests
{
    private static RedisTestHarness? redisTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        redisTestHarness = new RedisTestHarness();
        await redisTestHarness.StartAsync();
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (redisTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
    {
        Assert.IsNotNull(redisTestHarness);
        var conf = new ConfigurationOptions();
        conf.EndPoints.Add(redisTestHarness.Endpoints);
        return ValueTask.FromResult<IMessageServiceConnection>(new Connection(conf));
    }
}