using System.Net;
using System.Net.Sockets;
using System.Text;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
var encoding = Encoding.GetEncoding("iso-8859-2");
var port = 12000;
var ipAddress = IPAddress.Parse("127.0.0.1");
using var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
socket.Bind(new IPEndPoint(ipAddress, port));
socket.Listen(100);
Console.WriteLine($"Listening on {ipAddress}:{port}");

var handler = await socket.AcceptAsync();
await using var fs = File.OpenWrite("sample-output-utf8.txt"); 
while (true)
{
    var recordLengthBuffer = new byte[2];
    var recordLengthResponseLength = await handler.ReceiveAsync(recordLengthBuffer, SocketFlags.None);

    if (recordLengthResponseLength == 0)
    {
        // TODO: done reading
        break;
    }
    
    if (recordLengthResponseLength != 2)
    {
        // TODO: error
        break;
    }
    
    int recordLength = recordLengthBuffer[0] * 256 + recordLengthBuffer[1];
    var recordBuffer = new byte[recordLength];
    int recordResponseLength = await handler.ReceiveAsync(recordBuffer);
    if (recordResponseLength != recordLength)
    {
        // TODO: error
        break;
    }

    var isoString = encoding.GetString(recordBuffer) + '\n';
    var utfBytes = Encoding.UTF8.GetBytes(isoString);
    fs.Write(utfBytes);
}