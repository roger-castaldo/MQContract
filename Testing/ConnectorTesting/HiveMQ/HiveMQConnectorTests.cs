using ConnectorTesting;
using ConnectorTesting.Harnesses;
using MQContract.HiveMQ;
using MQContract.Interfaces.Service;

namespace HiveMQ;

[TestClass]
public class HiveMQConnectorTests : AConnectorTests
{
    private static HiveMQTestHarness? hiveMQTestHarness;

    [ClassInitialize]
    public static async Task Init(TestContext testContext)
    {
        hiveMQTestHarness = new();
        await hiveMQTestHarness.StartAsync();
    }

    [ClassCleanup]
    public static async Task Cleanup()
        => await (hiveMQTestHarness?.DisposeAsync()??ValueTask.CompletedTask);

    private static Connection GetConnection()
    {
        Assert.IsNotNull(hiveMQTestHarness);
        return new(new()
        {
            Host = hiveMQTestHarness.HostName,
            Port = hiveMQTestHarness.HostPort,
            CleanStart = false,
            ClientId = "TestClient"
        });
    }

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
        => ValueTask.FromResult<IMessageServiceConnection>(GetConnection());
}