using ConnectorTesting;
using ConnectorTesting.Harnesses;
using MQContract.Interfaces.Service;
using MQContract.NATS;

namespace Nats;

[TestClass]
public class NatsConnectorTests : AConnectorTests
{
    private static NatsTestHarness? natsTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        natsTestHarness = new NatsTestHarness();
        await natsTestHarness.StartAsync();
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (natsTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
    {
        Assert.IsNotNull(natsTestHarness);
        return ValueTask.FromResult<IMessageServiceConnection>(new Connection(natsTestHarness.Options));
    }

}