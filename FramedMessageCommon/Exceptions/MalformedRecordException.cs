namespace FramedMessageCommon.Exceptions;

public class MalformedRecordException(string? message = null) : Exception($"Malformed record${(message == null ? "" : $" {message}")}")
{
    
}