using Dalamud.Game.Text;

namespace FreeCompanyHideSpecifcLoginLogout;

internal enum ExtendedChatType : ushort
{
    FreeCompanyLoginLogout = 70,
}

internal static class ExtendedChatTypeExtensions
{
    private const ushort Lower7BitMask = 0x7F;

    internal static bool IsFreeCompanyLoginLogout(this XivChatType type)
    {
        var rawType = (ushort)type;
        var normalized = (ushort)(rawType & Lower7BitMask);
        return normalized == (ushort)ExtendedChatType.FreeCompanyLoginLogout;
    }
}
