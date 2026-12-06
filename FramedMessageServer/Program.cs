using System.Net;
using System.Net.Sockets;
using FramedMessageServer;


var port = 12000;
var ipAddress = IPAddress.Parse("127.0.0.1");
using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
socket.Bind(new IPEndPoint(ipAddress, port));
socket.Listen(100);
Console.WriteLine($"Listening on {ipAddress}:{port}");

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

int clientId = 0;

try
{
    while (!cts.IsCancellationRequested)
    {
        var handler = await socket.AcceptAsync();
        int id = Interlocked.Increment(ref clientId);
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
