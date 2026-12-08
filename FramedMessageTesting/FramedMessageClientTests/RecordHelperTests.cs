using FramedMessageClient;
using FramedMessageCommon.Exceptions;
using Moq;

namespace FramedMessageTesting.FramedMessageClientTests;

public class RecordHelperTests
{
    [Fact]
    public async Task GetRecordBytesFromStreamAsync_WhenValid_ReturnsRecordBytes()
    {
        // Arrange
        var stream = new MemoryStream();
        stream.Write([0, 3, 1, 2, 3]);
        stream.Position = 0;
        
        // Act
        byte[] result = await RecordHelper.GetRecordBytesFromStreamAsync(stream, CancellationToken.None);
        
        // Assert
        Assert.Equal(5, result.Length);
        Assert.True(result[0] == 0);
        Assert.True(result[1] == 3);
        Assert.True(result[2] == 1);
        Assert.True(result[3] == 2);
        Assert.True(result[4] == 3);
    }
    
    [Fact]
    public async Task GetRecordBytesFromStreamAsync_WhenStreamNull_ThrowsNullReferenceException()
    {
        // Arrange
        MemoryStream? stream = null;
        
        // Assert
        await Assert.ThrowsAsync<NullReferenceException>(async () =>
            await RecordHelper.GetRecordBytesFromStreamAsync(stream, CancellationToken.None));
    }
    
    [Fact]
    public async Task GetRecordBytesFromStreamAsync_WhenStreamFullyRead_ThrowsEndOfStreamException()
    {
        // Arrange
        var stream = new MemoryStream();
        stream.Write([0, 3, 1, 2, 3]);
        
        // Assert
        await Assert.ThrowsAsync<EndOfStreamException>(async () =>
            await RecordHelper.GetRecordBytesFromStreamAsync(stream, CancellationToken.None));
    }
    
    [Fact]
    public async Task GetRecordBytesFromStreamAsync_WhenOneLengthByte_ThrowsMalformedRecordException()
    {
        // Arrange
        var stream = new MemoryStream();
        stream.Write([2]);
        stream.Position = 0;
        
        // Assert
        await Assert.ThrowsAsync<MalformedRecordException>(async () =>
            await RecordHelper.GetRecordBytesFromStreamAsync(stream, CancellationToken.None));
    }
    
    [Fact]
    public async Task GetRecordBytesFromStreamAsync_WhenPayloadLengthIsZero_ThrowsMalformedRecordException()
    {
        // Arrange
        var stream = new MemoryStream();
        stream.Write([0, 0]);
        stream.Position = 0;
        
        // Assert
        await Assert.ThrowsAsync<MalformedRecordException>(async () =>
            await RecordHelper.GetRecordBytesFromStreamAsync(stream, CancellationToken.None));
    }
    
    [Fact]
    public async Task GetRecordBytesFromStreamAsync_WhenPayloadBytesMissing_ThrowsMalformedRecordException()
    {
        // Arrange
        var stream = new MemoryStream();
        stream.Write([0, 3, 1]); // payload length should be 3 but is only 1
        stream.Position = 0;
        
        // Assert
        await Assert.ThrowsAsync<MalformedRecordException>(async () =>
            await RecordHelper.GetRecordBytesFromStreamAsync(stream, CancellationToken.None));
    }
}