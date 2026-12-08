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
    private readonly IFramedMessageDbContext _dbContext;
 
    public ClientHandler(int clientId, Socket socketHandler, IFramedMessageDbContext dbContext)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _clientId = clientId;
        _encoding = Encoding.GetEncoding("iso-8859-2");
        _socketHandler = socketHandler;
        _dbContext = dbContext;
    }
    
    /// <summary>
    /// Handles data from the client and writes the results to a file
    /// </summary>
    /// <param name="outputFileStream">Output stream to which client data is written to</param>
    /// <param name="ct"></param>
    /// <exception cref="ObjectDisposedException"></exception>
    /// <exception cref="SocketException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    public async Task HandleClientAsync(FileStream outputFileStream, CancellationToken ct = default)
    {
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
            
            await _dbContext.Transactions.AddAsync(new Transaction()
            {
                TransactionType = transactionType,
                TransactionId = transactionId,
                Amount = amount,
                Currency = currency
            }, ct);
            
            byte[] utfBytes = Encoding.UTF8.GetBytes(isoString + '\n');
            outputFileStream.Write(utfBytes);
        }

        try
        {
            await _dbContext.SaveChangesAsync(ct);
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
    /// <exception cref="MalformedRecordException"></exception>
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