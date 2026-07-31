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
}
