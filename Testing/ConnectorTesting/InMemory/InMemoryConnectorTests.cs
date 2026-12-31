using ConnectorTesting;
using MQContract.InMemory;
using MQContract.Interfaces.Service;

namespace InMemory;

[TestClass]
public class InMemoryConnectorTests : AConnectorTests
{
    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
        => ValueTask.FromResult<IMessageServiceConnection>(new Connection());
}