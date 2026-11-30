using System.Security.Cryptography;

namespace SmartProcure.Domain.Common;

/// <summary>
/// GUIDs whose last six bytes carry a millisecond timestamp. SQL Server sorts uniqueidentifier
/// by those bytes first, so inserts land at the end of the clustered index (no page splits).
/// </summary>
public static class SequentialGuid
{
    private static long _lastTimestamp;
    private static readonly Lock Gate = new();

    public static Guid NewGuid()
    {
        long timestamp;
        lock (Gate)
        {
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (timestamp <= _lastTimestamp)
            {
                timestamp = _lastTimestamp + 1; // keep strictly increasing within one process
            }
            _lastTimestamp = timestamp;
        }

        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes[..10]);

        // Bytes 10..15 form SQL Server's most significant sort group, compared left to right.
        bytes[10] = (byte)(timestamp >> 40);
        bytes[11] = (byte)(timestamp >> 32);
        bytes[12] = (byte)(timestamp >> 24);
        bytes[13] = (byte)(timestamp >> 16);
        bytes[14] = (byte)(timestamp >> 8);
        bytes[15] = (byte)timestamp;

        return new Guid(bytes);
    }
}
