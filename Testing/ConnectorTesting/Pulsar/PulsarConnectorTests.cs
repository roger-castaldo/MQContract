using ConnectorTesting;
using ConnectorTesting.Harnesses;
using DotPulsar;
using MQContract.ApachePulsar;
using MQContract.Interfaces.Service;

namespace Pulsar;

[TestClass]
public class PulsarConnectorTests : AConnectorTests
{
    private static PulsarTestHarness? pulsarTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        pulsarTestHarness = new PulsarTestHarness();
        await pulsarTestHarness.StartAsync();
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (pulsarTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
    {
        Assert.IsNotNull(pulsarTestHarness);
        var builder = PulsarClient.Builder()
            .ServiceUrl(new(pulsarTestHarness.BrokerAddress));
        return ValueTask.FromResult<IMessageServiceConnection>(new Connection(builder));
    }
}
