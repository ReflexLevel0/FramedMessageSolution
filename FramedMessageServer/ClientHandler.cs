using System.Globalization;
using System.Net.Sockets;
using System.Text;
using FramedMessageCommon.Exceptions;
using FramedMessageServer.Context;
using FramedMessageServer.Entities;
using Microsoft.EntityFrameworkCore;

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
        await using var db = new FramedMessageDbContext();
        while (true)
        {
            byte[] recordBuffer = await GetPayloadBytesFromSocketAsync(ct);

            if (recordBuffer.Length == 0)
            {
                break;
            }
            
            string isoString = _encoding.GetString(recordBuffer);
            Console.WriteLine($"{_clientId}: {isoString}");
            
            string[] recordParts = isoString.Split("|");
            if (recordParts.Length != 4)
            {
                if (recordParts.Length != 1)
                {
                    throw new MalformedRecordException($"Invalid record: {isoString}");
                }
                continue;
            }
            
            string transactionType = recordParts[0];
            string transactionId = recordParts[1];
            if (!decimal.TryParse(recordParts[2], CultureInfo.InvariantCulture, out decimal amount))
            {
                throw new MalformedRecordException($"Invalid record amount: {recordParts[2]}");
            }
            string currency = recordParts[3];
            
            await db.Transactions.AddAsync(new Transaction()
            {
                TransactionType = transactionType,
                TransactionId = transactionId,
                Amount = amount,
                Currency = currency
            }, ct);
            
            byte[] utfBytes = Encoding.UTF8.GetBytes(isoString + '\n');
            fs.Write(utfBytes);
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync($"Client {_clientId} update failed: {ex.InnerException?.Message}", ct);
            throw;
        }
        
        Console.WriteLine($"Client {_clientId} data fully read");
    }
    
    /// <summary>
    /// Reads and returns payload bytes for a record from the socket
    /// </summary>
    /// <param name="ct"></param>
    /// <returns>Payload bytes from one record (or empty array if no bytes were received from the socket handler)</returns>
    private async Task<byte[]> GetPayloadBytesFromSocketAsync(CancellationToken ct = default) {
        // Parsing record length bytes
        byte[] recordLengthBuffer = new byte[2];
        int recordLengthResponseLength = await _socketHandler.ReceiveAsync(recordLengthBuffer, SocketFlags.None, ct);

        if (recordLengthResponseLength == 0)
        {
            return [];
        }
    
        if (recordLengthResponseLength != 2)
        {
            throw new MalformedRecordException("Less then 2 length bytes");
        }
    
        // Reading the payload from the stream
        int recordLength = recordLengthBuffer[0] * 256 + recordLengthBuffer[1];
        byte[] payloadBuffer = new byte[recordLength];
        int recordResponseLength = await _socketHandler.ReceiveAsync(payloadBuffer, SocketFlags.None, ct);
        if (recordResponseLength != recordLength)
        {
            throw new MalformedRecordException($"Expected payload of {recordLength} bytes but received {recordResponseLength} bytes");
        }

        // Returning the whole record (including record length bytes and the payload)
        return payloadBuffer;
    }
}