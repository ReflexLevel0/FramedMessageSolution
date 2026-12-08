using System.Net;
using System.Net.Sockets;
using FramedMessageServer.Context;

namespace FramedMessageServer;

/// <summary>
/// TCP server that accepts, parses and stores payment data from FramedServerClient
/// </summary>
public class MessageServer
{
    private readonly Socket _socket;
    private readonly IFramedMessageDbContext _dbContext;

    public MessageServer(IFramedMessageDbContext dbContext, IPAddress ipAddress, int port)
    {
        _dbContext = dbContext;
        _socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
        _socket.Bind(new IPEndPoint(ipAddress, port));
        _socket.Listen();
    }
        
    /// <summary>
    /// Starts the server and handles client connections in an infinite loop
    /// </summary>
    /// <param name="cts"></param>
    public async Task StartAsync(CancellationTokenSource? cts = null)
    {
        // Handling clients
        int clientId = 0;
        try
        {
            while (cts == null || !cts.IsCancellationRequested)
            {
                var handler = await _socket.AcceptAsync();
                int id = Interlocked.Increment(ref clientId);
                Console.WriteLine($"Handling client {id}");
                _ = Task.Run(async () =>
                {
                    await using var fs = File.OpenWrite($"sample-output-utf8-{id}.txt");
                    var clientHandler = new ClientHandler(id, handler, _dbContext);
                    await clientHandler.HandleClientAsync(fs, cts?.Token ?? CancellationToken.None);
                });
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Cancellation requested, shutting down...");
        }
    }
}