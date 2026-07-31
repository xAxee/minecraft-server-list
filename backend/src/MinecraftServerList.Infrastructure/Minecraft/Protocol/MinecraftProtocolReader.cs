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

    public static async Task<MinecraftPacket> ReadPacketAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        var packetLength = await ReadVarIntAsync(stream, cancellationToken);
        if (packetLength < 0)
        {
            throw new InvalidDataException("Packet length cannot be negative.");
        }

        if (packetLength > MinecraftProtocolDefines.MaxPacketLength)
        {
            throw new InvalidDataException(
                $"Packet length exceeds the {MinecraftProtocolDefines.MaxPacketLength}-byte limit.");
        }

        var packetData = new byte[packetLength];
        await stream.ReadExactlyAsync(packetData, cancellationToken);

        var packetId = ReadVarInt(packetData, out var packetIdLength);
        return new MinecraftPacket(
            packetId,
            packetData.AsSpan(packetIdLength).ToArray());
    }

    private static int ReadVarInt(
        ReadOnlySpan<byte> buffer,
        out int bytesRead)
    {
        var value = 0;
        bytesRead = 0;

        for (var position = 0; position < 35; position += 7)
        {
            if (bytesRead >= buffer.Length)
            {
                throw new EndOfStreamException();
            }

            var current = buffer[bytesRead++];
            value |= (current & 0x7F) << position;

            if ((current & 0x80) == 0)
            {
                return value;
            }
        }

        throw new InvalidDataException("VarInt is too big.");
    }
}
