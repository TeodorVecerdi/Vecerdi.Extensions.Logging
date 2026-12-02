using Microsoft.Extensions.Logging;
using Unity.Scripting.LifecycleManagement;
using Vecerdi.Extensions.UnityCore.Logging;

namespace Vecerdi.Extensions.Logging;

/// <summary>
/// Loggers for code that lives outside a container: static classes, editor scripts, and anything
/// that runs before the container is built. This is <see cref="Loggers"/> with Unity's fallback
/// installed: until <see cref="Initialize"/> hands over an <see cref="ILoggerFactory"/>, loggers
/// write to the Unity console (Information and above); afterwards every logger obtained here or from
/// <see cref="Loggers"/>, including ones already stored in static fields, forwards to the provided
/// factory. If that factory is disposed before <see cref="Initialize"/> is called with <c>null</c>,
/// the loggers fall back on their own.
/// </summary>
/// <remarks>
/// Engine-free code logs through <see cref="Loggers"/> and never names this class, so the fallback is
/// installed from here as early as Unity runs our code. What such code logs before that is kept by
/// <see cref="Loggers"/> and reaches the console once the fallback is in.
/// </remarks>
[NoAutoStaticsCleanup]
public static class UnityLoggers {
    private static readonly Lazy<ILoggerFactory> s_Fallback = new(() => LoggerFactory.Create(builder => {
        builder.SetMinimumLevel(LogLevel.Information);
        builder.AddUnityLogging();
    }));

    // One delegate instance, so installing again is recognised as the same provider and changes nothing.
    private static readonly Func<ILoggerFactory> s_FallbackProvider = static () => s_Fallback.Value;

    // Any use of this class installs the fallback too, whichever comes first.
    static UnityLoggers() => InstallFallback();

    /// <summary>
    /// Routes all loggers to <paramref name="factory"/>, or back to the built-in fallback when
    /// <c>null</c> (e.g. when leaving play mode with domain reload disabled).
    /// </summary>
    public static void Initialize(ILoggerFactory? factory) => Loggers.Initialize(factory);

    /// <summary>A logger whose category is <typeparamref name="T"/>'s full name, as <c>ILogger&lt;T&gt;</c> would name it.</summary>
    public static ILogger<T> For<T>() => Loggers.For<T>();

    /// <summary>A logger for an explicit category.</summary>
    public static ILogger For(string categoryName) => Loggers.For(categoryName);

    /// <inheritdoc cref="Loggers.CategoryName"/>
    internal static string CategoryName(Type type) => Loggers.CategoryName(type);

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    private static void InstallFallback() => Loggers.SetFallback(s_FallbackProvider);
}
