using System.Net;
using System.Net.Sockets;
using FramedMessageClient;

const string usageErrorString = "Usage: dotnet run [server IP] [server port]";
IPAddress ipAddress;
int port;

// Parsing console parameters
try
{
    if (args.Length != 2)
    {
        Console.Error.WriteLine(usageErrorString);
        return;
    }

    ipAddress = IPAddress.Parse(args[0]);
    port = int.Parse(args[1]);
}
catch
{
    Console.Error.WriteLine(usageErrorString);
    return;
}

// Setting up cancellation
var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

try
{
    using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
    await socket.ConnectAsync(ipAddress.ToString(), port, cts.Token);
    await using var fs = File.OpenRead("sample-input-ascii.bin");
    while (!cts.IsCancellationRequested)
    {
        try
        {
            // Reading a record from the file stream
            byte[] record = await RecordHelper.GetRecordBytesFromStreamAsync(fs, cts.Token);

            // Sending record bytes to the server
            int bytesSent = 0;
            while (bytesSent < record.Length)
            {
                bytesSent += await socket.SendAsync(record.AsMemory(bytesSent), SocketFlags.None);
            }
        }
        catch (EndOfStreamException)
        {
            break;
        }
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Cancellation requested, shutting down...");
}