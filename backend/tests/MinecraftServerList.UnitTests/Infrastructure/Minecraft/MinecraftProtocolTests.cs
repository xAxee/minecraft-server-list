using MinecraftServerList.Infrastructure.Minecraft.Protocol;

namespace MinecraftServerList.UnitTests.Infrastructure.Minecraft;

public class MinecraftProtocolTests
{
    [Theory]
    [InlineData(0, new byte[] { 0x00 })]
    [InlineData(1, new byte[] { 0x01 })]
    [InlineData(2, new byte[] { 0x02 })]
    [InlineData(127, new byte[] { 0x7F })]
    [InlineData(128, new byte[] { 0x80, 0x01 })]
    [InlineData(255, new byte[] { 0xFF, 0x01 })]
    public void WriteVarInt_ShouldWriteExpectedBytes(
        int value,
        byte[] expected)
    {
        using var stream = new MemoryStream();

        MinecraftProtocolWriter.WriteVarInt(stream, value);

        Assert.Equal(expected, stream.ToArray());
    }

    [Theory]
    [InlineData(0, new byte[] { 0x00 })]
    [InlineData(1, new byte[] { 0x01 })]
    [InlineData(127, new byte[] { 0x7F })]
    [InlineData(128, new byte[] { 0x80, 0x01 })]
    [InlineData(255, new byte[] { 0xFF, 0x01 })]
    [InlineData(int.MaxValue, new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x07 })]
    [InlineData(-1, new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 0x0F })]
    public async Task ReadVarIntAsync_ShouldReadExpectedValue(
        int expected,
        byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);

        var value = await MinecraftProtocolReader.ReadVarIntAsync(stream);

        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("", new byte[] { 0x00 })]
    [InlineData("hello", new byte[] { 0x05, 0x68, 0x65, 0x6C, 0x6C, 0x6F })]
    [InlineData("żółw", new byte[] { 0x07, 0xC5, 0xBC, 0xC3, 0xB3, 0xC5, 0x82, 0x77 })]
    public void WriteString_ShouldWriteExpectedBytes(
        string value,
        byte[] expected)
    {
        using var stream = new MemoryStream();

        MinecraftProtocolWriter.WriteString(stream, value);

        Assert.Equal(expected, stream.ToArray());
    }

    [Theory]
    [InlineData("", new byte[] { 0x00 })]
    [InlineData("hello", new byte[] { 0x05, 0x68, 0x65, 0x6C, 0x6C, 0x6F })]
    [InlineData("żółw", new byte[] { 0x07, 0xC5, 0xBC, 0xC3, 0xB3, 0xC5, 0x82, 0x77 })]
    public async Task ReadStringAsync_ShouldReadExpectedValue(
        string expected,
        byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);

        var value = await MinecraftProtocolReader.ReadStringAsync(stream);

        Assert.Equal(expected, value);
    }

    [Fact]
    public async Task ReadVarIntAsync_WhenVarIntIsTooBig_ShouldThrow()
    {
        var bytes = new byte[]
        {
        0xFF,
        0xFF,
        0xFF,
        0xFF,
        0xFF,
        0x01
        };

        using var stream = new MemoryStream(bytes);

        await Assert.ThrowsAsync<InvalidDataException>(
            () => MinecraftProtocolReader.ReadVarIntAsync(stream));
    }

    [Fact]
    public async Task ReadVarIntAsync_WhenStreamEndsEarly_ShouldThrow()
    {
        using var stream = new MemoryStream(
            new byte[] { 0x80 });

        await Assert.ThrowsAsync<EndOfStreamException>(
            () => MinecraftProtocolReader.ReadVarIntAsync(stream));
    }

    [Theory]
    [InlineData(0, new byte[] { }, new byte[] { 0x01, 0x00 })]
    [InlineData(0, new byte[] { 0x01, 0x02 }, new byte[] { 0x03, 0x00, 0x01, 0x02 })]
    [InlineData(255, new byte[] { 0xAA, 0xBB }, new byte[] { 0x04, 0xFF, 0x01, 0xAA, 0xBB })]
    public void WritePacket_ShouldWriteExpectedBytes(
        int packetId,
        byte[] payload,
        byte[] expected)
    {
        using var stream = new MemoryStream();

        MinecraftProtocolWriter.WritePacket(stream, packetId, payload);

        Assert.Equal(expected, stream.ToArray());
    }

    [Theory]
    [InlineData(0, new byte[] { }, new byte[] { 0x01, 0x00 })]
    [InlineData(0, new byte[] { 0x01, 0x02 }, new byte[] { 0x03, 0x00, 0x01, 0x02 })]
    [InlineData(255, new byte[] { 0xAA, 0xBB }, new byte[] { 0x04, 0xFF, 0x01, 0xAA, 0xBB })]
    public async Task ReadPacketAsync_ShouldReadExpectedPacket(
        int expectedPacketId,
        byte[] expectedPayload,
        byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);

        var packet = await MinecraftProtocolReader.ReadPacketAsync(stream);

        Assert.Equal(expectedPacketId, packet.Id);
        Assert.Equal(expectedPayload, packet.Payload);
    }

    [Fact]
    public void WritePacket_WhenPacketExceedsLimit_ShouldThrow()
    {
        using var stream = new MemoryStream();
        var payload = new byte[MinecraftProtocolDefines.MaxPacketLength];

        Assert.Throws<ArgumentOutOfRangeException>(
            () => MinecraftProtocolWriter.WritePacket(stream, 0, payload));
    }

    [Fact]
    public async Task ReadPacketAsync_WhenPacketExceedsLimit_ShouldThrow()
    {
        using var stream = new MemoryStream(
            new byte[] { 0x80, 0x80, 0x80, 0x01 });

        await Assert.ThrowsAsync<InvalidDataException>(
            () => MinecraftProtocolReader.ReadPacketAsync(stream));
    }
}
