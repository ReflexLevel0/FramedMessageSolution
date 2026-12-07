using System.Net;
using System.Net.Sockets;
using FramedMessageClient;

const string usageErrorString = "Usage: dotnet run [server IP] [server port] [input file]";
IPAddress? serverIp;
int serverPort;
string inputFile;

// Parsing console parameters
try
{
    if (args.Length != 3)
    {
        Console.Error.WriteLine(usageErrorString);
        return 1;
    }
    
    serverIp = (await Dns.GetHostAddressesAsync(args[0])).FirstOrDefault();
    serverPort = int.Parse(args[1]);
    inputFile = args[2];
}
catch
{
    Console.Error.WriteLine(usageErrorString);
    return 1;
}

// Setting up cancellation
var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

// Trying to connect to the server
Socket? socket = null;
int retryCounter = 0;
bool connectionFailed = false;
while (retryCounter < 10 && (connectionFailed || socket == null))
{
    try
    {
        connectionFailed = false;
        socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        await socket.ConnectAsync(serverIp.ToString(), serverPort, cts.Token);
    }
    catch
    {
        connectionFailed = true;
        retryCounter++;
        await Task.Delay(1000); // delaying connection retry by 1s
    }
}

// Exiting if connection to server failed
if (socket == null || connectionFailed)
{
    Console.WriteLine(socket?.ToString());
    Console.WriteLine(connectionFailed);
    Console.Error.WriteLine("Could not connect to server");
    return 1;
}

// Sending records to the server
try
{
    await using var fs = File.OpenRead(inputFile);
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
    socket.Close();
    Console.WriteLine("Cancellation requested, shutting down...");
    return 1;
}

return 0;