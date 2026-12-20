namespace Rewired;

/// <summary>
/// 编译期最小存根，仅供无游戏目录的 CI 构建使用；运行时由游戏本体 Rewired_Core.dll 提供。
/// </summary>
public static class ReInput
{
    public static bool isReady => throw null;
    public static PlayerHelper players => throw null;

    public class PlayerHelper
    {
        public Player GetPlayer(int playerId) => throw null;
    }
}

public class Player
{
    public bool GetButton(int actionId) => throw null;
    public bool GetButtonDown(int actionId) => throw null;
}
