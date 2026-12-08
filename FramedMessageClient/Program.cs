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

// Starting the client
Socket? socket = null;
try
{
    var client = new MessageClient();
    Console.WriteLine("Connecting to server");
    socket = await client.ConnectToServerAsync(serverIp, serverPort, cts.Token);
    Console.WriteLine("Connected to server");
    await using var fs = File.OpenRead(inputFile);
    Console.WriteLine("Sending file data");
    await client.TransmitStreamAsync(socket, fs, cts);
    Console.WriteLine("Data sent");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Cancellation requested, shutting down...");
    return 1;
}
catch (Exception ex)
{
    Console.WriteLine($"Exception occured: {ex.Message}");
    return 1;
}
finally
{
    socket?.Close();
}

return 0;