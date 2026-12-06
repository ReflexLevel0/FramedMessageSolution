using System.Net;
using System.Net.Sockets;

CancellationToken cancellationToken = default;
var port = 12000;
var ipAddress = IPAddress.Parse("127.0.0.1");


using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
await socket.ConnectAsync(ipAddress.ToString(), port, cancellationToken);
var recordLengthBuffer = new byte[2];
using (var fs = File.OpenRead("sample-input-ascii.bin"))
{
    while (await fs.ReadAsync(recordLengthBuffer, 0, 2) > 0)
    {
        int bytesSent = 0;
        while (bytesSent < recordLengthBuffer.Length)
        {
            bytesSent += await socket.SendAsync(recordLengthBuffer.AsMemory(bytesSent), SocketFlags.None);
        }
        
        int recordLength = recordLengthBuffer[0] * 256 + recordLengthBuffer[1];
        var recordBuffer = new byte[recordLength];
        await fs.ReadExactlyAsync(recordBuffer);
        
        bytesSent = 0;
        while (bytesSent < recordBuffer.Length)
        {
            bytesSent += await socket.SendAsync(recordBuffer.AsMemory(bytesSent), SocketFlags.None);
        }
    }
}
