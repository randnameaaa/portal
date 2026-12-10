using UnityEngine;

/// <summary>
/// 关卡存档点：跨场景重载（按 R）保留，静态字段不随场景销毁。
/// 目前两个存档点：走廊起点（默认，无存档）、第一关入口。
/// </summary>
public static class CheckpointState
{
    public static bool HasSave;
    public static Vector3 Position;
    public static float Yaw;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        HasSave = false;
        Position = Vector3.zero;
        Yaw = 0f;
    }

    public static void Save(Vector3 position, float yaw)
    {
        HasSave = true;
        Position = position;
        Yaw = yaw;
    }
}
