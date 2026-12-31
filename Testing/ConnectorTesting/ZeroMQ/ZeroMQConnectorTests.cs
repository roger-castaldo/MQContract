
using ConnectorTesting;
using MQContract.Interfaces.Service;
using MQContract.ZeroMQ;
using System.Security.Cryptography;

namespace ZeroMQ;

[TestClass]
public class ZeroMQConnectorTests : AConnectorTests
{
    private int BindServer(Connection connection)
    {
        var pubPort = RandomNumberGenerator.GetInt32(10000, 11000);
        while (true)
        {
            try
            {
                connection.BindAsServer($"tcp://localhost:{pubPort}");
                break;
            }
            catch (Exception)
            {
                pubPort = RandomNumberGenerator.GetInt32(10000, 11000);
            }
        }
        return pubPort;
    }

    private static void BindInbox(Connection connection)
    {
        var inboxPort = RandomNumberGenerator.GetInt32(11001, 12000);
        while (true)
        {
            try
            {
                connection.BindInboxAddress($"tcp://localhost:{inboxPort}");
                break;
            }
            catch (Exception)
            {
                inboxPort = RandomNumberGenerator.GetInt32(10000, 11000);
            }
        }
    }

    protected override ValueTask<IMessageServiceConnection> ProduceConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new Connection();
        var pubPort = BindServer(connection);
        connection.ConnectToServer($"tcp://localhost:{pubPort}");
        BindInbox(connection);
        return ValueTask.FromResult<IMessageServiceConnection>(connection);
    }
}
