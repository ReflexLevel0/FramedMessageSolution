using System.Net.Sockets;
using System.Text;

namespace FramedMessageServer;

/// <summary>
/// Handles client connection
/// </summary>
public class ClientHandler
{
    private readonly int _clientId;
    private readonly Encoding _encoding;
    private readonly Socket _socketHandler;
 
    public ClientHandler(int clientId, Socket socketHandler)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _clientId = clientId;
        _encoding = Encoding.GetEncoding("iso-8859-2");
        _socketHandler = socketHandler;
    }
    
    /// <summary>
    /// Handles data from the client and writes the results to a file
    /// </summary>
    /// <param name="ct"></param>
    /// <exception cref="ObjectDisposedException"></exception>
    /// <exception cref="SocketException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    public async Task HandleClientAsync(CancellationToken ct = default)
    {
        await using var fs = File.OpenWrite($"sample-output-utf8-{_clientId}.txt"); 
        while (true)
        {
            byte[] recordBuffer = await GetRecordBytesFromSocketAsync(ct);

            if (recordBuffer.Length == 0)
            {
                break;
            }
            
            string isoString = _encoding.GetString(recordBuffer) + '\n';
            byte[] utfBytes = Encoding.UTF8.GetBytes(isoString);
            Console.Write($"{_clientId}: {isoString}");
            fs.Write(utfBytes);
        }
    }
    
    /// <summary>
    /// Reads and returns bytes for one record from the socket
    /// </summary>
    /// <param name="ct"></param>
    /// <returns>Bytes representing one record (or empty array if no bytes were received from the socket handler)</returns>
    private async Task<byte[]> GetRecordBytesFromSocketAsync(CancellationToken ct = default) {
        // Parsing record length bytes
        byte[] recordLengthBuffer = new byte[2];
        int recordLengthResponseLength = await _socketHandler.ReceiveAsync(recordLengthBuffer, SocketFlags.None, ct);

        if (recordLengthResponseLength == 0)
        {
            // TODO: done reading
            return [];
        }
    
        if (recordLengthResponseLength != 2)
        {
            // TODO: error
        }
    
        // Reading the payload from the stream
        int recordLength = recordLengthBuffer[0] * 256 + recordLengthBuffer[1];
        byte[] payloadBuffer = new byte[recordLength];
        int recordResponseLength = await _socketHandler.ReceiveAsync(payloadBuffer, SocketFlags.None, ct);
        if (recordResponseLength != recordLength)
        {
            // TODO: error
        }

        // Returning the whole record (including record length bytes and the payload)
        return [.. recordLengthBuffer, .. payloadBuffer];
    }
}