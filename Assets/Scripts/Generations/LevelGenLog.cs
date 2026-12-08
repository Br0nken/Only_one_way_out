using System.Diagnostics;

/// <summary>
/// Логи генерации уровня. Компилятор полностью вырезает вызовы (вместе с вычислением строки
/// и аллокациями), пока в Player Settings -> Scripting Define Symbols не добавлен LEVELGEN_LOGS.
/// Debug.LogError остаётся обычным: ошибки нужны всегда.
/// </summary>
public static class LevelGenLog
{
    [Conditional("LEVELGEN_LOGS")]
    public static void Log(string message)
    {
        UnityEngine.Debug.Log(message);
    }

    [Conditional("LEVELGEN_LOGS")]
    public static void Log(string message, UnityEngine.Object context)
    {
        UnityEngine.Debug.Log(message, context);
    }

    [Conditional("LEVELGEN_LOGS")]
    public static void Warn(string message)
    {
        UnityEngine.Debug.LogWarning(message);
    }

    [Conditional("LEVELGEN_LOGS")]
    public static void Warn(string message, UnityEngine.Object context)
    {
        UnityEngine.Debug.LogWarning(message, context);
    }
}
