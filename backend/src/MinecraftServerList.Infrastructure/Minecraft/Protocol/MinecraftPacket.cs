namespace MinecraftServerList.Infrastructure.Minecraft.Protocol;

internal sealed record MinecraftPacket(
    int Id,
    byte[] Payload);