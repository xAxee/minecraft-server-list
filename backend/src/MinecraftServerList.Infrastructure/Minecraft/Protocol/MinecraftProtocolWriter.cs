namespace MinecraftServerList.Infrastructure.Minecraft.Protocol;

internal static class MinecraftProtocolWriter
{
    public static void WriteVarInt(
        Stream stream,
        int value)
    {
        Span<byte> buffer = stackalloc byte[5];
        var remaining = (uint)value;
        var length = 0;

        do
        {
            var current = (byte)(remaining & 0x7F);
            remaining >>= 7;

            if (remaining != 0)
            {
                current |= 0x80;
            }

            buffer[length++] = current;
        }
        while (remaining != 0);

        stream.Write(buffer[..length]);
    }

    public static void WriteString(
        Stream stream,
        string value)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(value);
        WriteVarInt(stream, bytes.Length);
        stream.Write(bytes);
    }

    public static void WritePacket(
        Stream stream,
        int packetId,
        ReadOnlySpan<byte> payload)
    {
        Span<byte> packetIdBuffer = stackalloc byte[5];
        var packetIdLength = EncodeVarInt(packetIdBuffer, packetId);

        Span<byte> header = stackalloc byte[10];
        var packetLength = checked(packetIdLength + payload.Length);
        if (packetLength > MinecraftProtocolDefines.MaxPacketLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(payload),
                $"Packet length exceeds the {MinecraftProtocolDefines.MaxPacketLength}-byte limit.");
        }

        var packetLengthLength = EncodeVarInt(header, packetLength);
        packetIdBuffer[..packetIdLength].CopyTo(header[packetLengthLength..]);

        stream.Write(header[..(packetLengthLength + packetIdLength)]);
        stream.Write(payload);
    }

    private static int EncodeVarInt(
        Span<byte> buffer,
        int value)
    {
        var remaining = (uint)value;
        var length = 0;

        do
        {
            var current = (byte)(remaining & 0x7F);
            remaining >>= 7;

            if (remaining != 0)
            {
                current |= 0x80;
            }

            buffer[length++] = current;
        }
        while (remaining != 0);

        return length;
    }
}
