#if VELOG_UNITY_CORE_SUPPORT
using System;
using Microsoft.Extensions.Logging;
using Unity.Scripting.LifecycleManagement;
using Vecerdi.Extensions.UnityCore.Logging;

namespace Vecerdi.Extensions.Logging.UnityCore;

/// <summary>
/// Makes the Unity console the place <see cref="Loggers"/> writes to while no host has handed over an
/// <see cref="ILoggerFactory"/> (Information and above). <see cref="Loggers"/> is where code outside a container
/// gets its loggers, engine-free code included, and it cannot name Unity; this installs Unity's side of it, as
/// early as the editor and the player run our code.
/// </summary>
/// <remarks>
/// What is logged before that is kept by <see cref="Loggers"/> and reaches the console once this has run.
/// </remarks>
[NoAutoStaticsCleanup]
internal static class UnityLoggerFallback {
    private static readonly Lazy<ILoggerFactory> s_Factory = new(() => LoggerFactory.Create(builder => {
        builder.SetMinimumLevel(LogLevel.Information);
        builder.AddUnityLogging();
    }));

    // One delegate instance, so installing again is recognised as the same provider and changes nothing.
    private static readonly Func<ILoggerFactory> s_Provider = static () => s_Factory.Value;

    // In the editor, when its code loads, so that edit-mode code logs too; in both, before the first scene.
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    private static void Install() => Loggers.SetFallback(s_Provider);
}
#endif
