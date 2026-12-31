using ConnectorTesting;
using ConnectorTesting.Harnesses;
using MQContract.ActiveMQ;
using MQContract.Interfaces.Service;

namespace ActiveMQ;

[TestClass]
public class ActiveMQConnectorTests : AConnectorTests
{
    private static ActiveMQTestHarness? activeMQTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        activeMQTestHarness = new ActiveMQTestHarness();
        await activeMQTestHarness.StartAsync();
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (activeMQTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
    {
        Assert.IsNotNull(activeMQTestHarness);
        return ValueTask.FromResult<IMessageServiceConnection>(new Connection(new Uri(activeMQTestHarness.BrokerAddress), activeMQTestHarness.UserName, activeMQTestHarness.Password));
    }
}
