namespace MinecraftServerList.Infrastructure.Minecraft.Protocol;

internal static class MinecraftProtocolReader
{
    public static async Task<int> ReadVarIntAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        var value = 0;
        var buffer = new byte[1];

        for (var position = 0; position < 35; position += 7)
        {
            var bytesRead = await stream.ReadAsync(buffer, cancellationToken);
            if (bytesRead == 0)
            {
                throw new EndOfStreamException();
            }

            var current = buffer[0];
            value |= (current & 0x7F) << position;

            if ((current & 0x80) == 0)
            {
                return value;
            }
        }

        throw new InvalidDataException("VarInt is too big.");
    }

    public static async Task<string> ReadStringAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        var length = await ReadVarIntAsync(stream, cancellationToken);
        if (length < 0)
        {
            throw new InvalidDataException("String length cannot be negative.");
        }

        var buffer = new byte[length];
        await stream.ReadExactlyAsync(buffer, cancellationToken);
        return System.Text.Encoding.UTF8.GetString(buffer);
    }
}
