using System.Net;
using FramedMessageServer;
using FramedMessageServer.Context;

const string usageErrorString = "Usage: dotnet run [ip] [port]";
IPAddress ipAddress;
int port;

// Parsing console parameters
try
{
    if (args.Length < 2)
    {
        Console.Error.WriteLine(usageErrorString + args.Length);
        return;
    }

    ipAddress = IPAddress.Parse(args[0]);
    port = int.Parse(args[1]);
}
catch(Exception e)
{
    Console.WriteLine(args[0]);
    Console.Error.WriteLine(usageErrorString + args.Length + e.Message);
    return;
}

Console.WriteLine($"Listening on {ipAddress}:{port}");

// Setting up cancellation
var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

// Starting the server
var server = new MessageServer(new FramedMessageDbContext(), ipAddress, port);
await server.StartAsync(cts);
