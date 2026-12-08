using System.Net;
using System.Net.Sockets;

namespace FramedMessageClient;

/// <summary>
/// Client that sends payment data to a TCP server
/// </summary>
public class MessageClient
{
    /// <summary>
    /// Connects to the FramedMessageServer through TCP and returns the socket 
    /// </summary>
    /// <param name="serverIp">IP address of the server</param>
    /// <param name="serverPort">Port the server is listening to</param>
    /// <param name="ct"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public async Task<Socket> ConnectToServerAsync(IPAddress serverIp, int serverPort,  CancellationToken ct = default)
    {
        Socket? socket = null;
        int retryCounter = 0;
        bool connectionFailed = false;
        
        // Connecting to the server
        while (retryCounter < 10 && (connectionFailed || socket == null))
        {
            try
            {
                connectionFailed = false;
                socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
                await socket.ConnectAsync(serverIp.ToString(), serverPort, ct);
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
            throw new Exception("Coult not connect to server");
        }

        return socket;
    }

    /// <summary>
    /// Transmits data record by record from the stream to the server socket
    /// </summary>
    /// <param name="socket">Socket to which the data is sent to</param>
    /// <param name="stream">Stream which is being parsed and sent to the server</param>
    /// <param name="cts"></param>
    public async Task TransmitStreamAsync(Socket socket, Stream stream, CancellationTokenSource? cts = null)
    {
        while (cts == null || !cts.IsCancellationRequested)
        {
            try
            {
                // Reading a record from the file stream
                byte[] record = await RecordHelper.GetRecordBytesFromStreamAsync(stream, cts?.Token ?? CancellationToken.None);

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
}