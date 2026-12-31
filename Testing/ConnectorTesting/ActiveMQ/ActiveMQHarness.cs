using ConnectorTesting.Harnesses;
using DotNet.Testcontainers.Containers;
using System.Security.Cryptography;
using Testcontainers.ActiveMq;

namespace ActiveMQ;

internal class ActiveMQTestHarness : AServiceHarness
{
    const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    private static string RandomString(int length)
    {
        return new string(Enumerable.Range(0, length)
            .Select(_ => chars[RandomNumberGenerator.GetInt32(chars.Length)]).ToArray());
    }


    private static readonly string username = RandomString(10);

    private static readonly string password = RandomString(10);

    protected override IContainer Build()
        => new ArtemisBuilder("apache/activemq-artemis:latest")
        .WithUsername(username)
        .WithPassword(password)
            .Build();

    protected override void PostStart(IContainer container)
    {
        var artemisUri = new Uri(((ArtemisContainer)container).GetBrokerAddress());
        BrokerAddress = $"amqp://{artemisUri.Host}:{artemisUri.Port}";
    }

    public string BrokerAddress { get; private set; } = default!;
    public string UserName => username;
    public string Password => password;
}
