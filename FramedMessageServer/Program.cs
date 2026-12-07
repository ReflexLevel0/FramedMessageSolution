using System.Net;
using System.Net.Sockets;
using FramedMessageServer;

const string usageErrorString = "Usage: dotnet run [ip] [port] [max connections (optional)]";
const int maxConcurrentConnectionsDefault = 100;
using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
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
    socket.Bind(new IPEndPoint(ipAddress, port));
    socket.Listen(args.Length < 3 || string.IsNullOrEmpty(args[2]) ? maxConcurrentConnectionsDefault : int.Parse(args[2]));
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

// Handling clients
int clientId = 0;
try
{
    while (!cts.IsCancellationRequested)
    {
        var handler = await socket.AcceptAsync();
        int id = Interlocked.Increment(ref clientId);
        Console.WriteLine($"Handling client {id}");
        _ = Task.Run(async () =>
        {
            var clientHandler = new ClientHandler(id, handler);
            await clientHandler.HandleClientAsync(cts.Token);
        });
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Cancellation requested, shutting down...");
}
