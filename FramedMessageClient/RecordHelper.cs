using FramedMessageCommon.Exceptions;
using Microsoft.VisualBasic.FileIO;

namespace FramedMessageClient;

public static class RecordHelper
{
    /// <summary>
    /// Reads and returns bytes for one record from the stream
    /// </summary>
    /// <param name="stream">Stream the bytes are being read from</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Bytes representing one record</returns>
    /// <exception cref="EndOfStreamException"></exception>
    /// <exception cref="OperationCanceledException"></exception>
    /// <exception cref="MalformedRecordException"></exception>
    public static async Task<byte[]> GetRecordBytesFromStreamAsync(Stream stream, CancellationToken cancellationToken = default) {
        if (stream.Position >= stream.Length)
        {
            throw new EndOfStreamException();
        }
        
        // Parsing record length bytes
        byte[] recordLengthBuffer = new byte[2];
        try
        {
            await stream.ReadExactlyAsync(recordLengthBuffer, cancellationToken);
        }
        catch(EndOfStreamException)
        {
            throw new MalformedRecordException();
        }
        int recordLength = recordLengthBuffer[0] * 256 + recordLengthBuffer[1];
        if (recordLength < 1 || recordLength > 4096)
        {
            throw new MalformedLineException($"Record length ({recordLength}) out of bounds: [0, 4096]");
        }
        
        // Reading the payload from the stream
        byte[] payloadBuffer = new byte[recordLength];
        try
        {
            await stream.ReadExactlyAsync(payloadBuffer, cancellationToken);
        }
        catch (EndOfStreamException)
        {
            throw new MalformedRecordException("Reached end of stream before reading the entire payload");
        }

        // Returning the whole record (including record length bytes and the payload)
        return [.. recordLengthBuffer, .. payloadBuffer];
    }
}