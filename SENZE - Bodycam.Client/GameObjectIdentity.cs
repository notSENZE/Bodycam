using Il2CppInterop.Runtime.InteropTypes;

namespace SenzeBodycam;

internal static class GameObjectIdentity
{
    internal static bool Same(object left, object right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        return left is Il2CppObjectBase nativeLeft
            && right is Il2CppObjectBase nativeRight
            && nativeLeft.Pointer == nativeRight.Pointer;
    }
}
