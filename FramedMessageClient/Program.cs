using System.Net;
using System.Net.Sockets;
using FramedMessageClient;
using FramedMessageCommon;

CancellationToken cancellationToken = default;
var port = 12000;
var ipAddress = IPAddress.Parse("127.0.0.1");

using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
await socket.ConnectAsync(ipAddress.ToString(), port, cancellationToken);
await using var fs = File.OpenRead("sample-input-ascii.bin");
while (true)
{
    try
    {
        // Reading a record from the file stream
        byte[] record = await RecordHelper.GetRecordBytesFromStreamAsync(fs, cancellationToken);
        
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