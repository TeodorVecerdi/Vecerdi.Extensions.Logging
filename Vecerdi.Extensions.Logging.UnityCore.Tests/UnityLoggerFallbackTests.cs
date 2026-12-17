#if VELOG_UNITY_CORE_SUPPORT
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using NUnit.Framework;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Logging;

namespace Vecerdi.Extensions.Logging.UnityCore.Tests;

/// <summary>
/// Covers what this assembly adds when UnityCore is installed: the Unity console as the place
/// <see cref="Loggers"/> writes to while no factory has been handed over.
/// </summary>
[TestFixture]
public sealed class UnityLoggerFallbackTests {
    private readonly List<(LogType Type, string Message, string StackTrace)> m_Entries = [];

    [SetUp]
    public void SetUp() {
        m_Entries.Clear();
        Application.logMessageReceived += OnLog;
    }

    [TearDown]
    public void TearDown() {
        Application.logMessageReceived -= OnLog;
    }

    private void OnLog(string message, string stackTrace, LogType type) => m_Entries.Add((type, message, stackTrace));

    [Test]
    public void StaticLoggers_SurviveTheFactoryBeingDisposed_ByFallingBackOnTheConsole() {
        var logger = Loggers.For("Test.Static.Disposed");
        var factory = LoggerFactory.Create(builder => builder.AddUnityLogging(o => o.EnableColoredOutput = false));

        try {
            Loggers.Initialize(factory);
            logger.LogInformation("through the container");
            factory.Dispose();

            // The host disposed its container without calling Initialize(null) first (MediaVault does exactly
            // this while play mode is exiting). Logging must not throw, and must land via the fallback.
            Assert.DoesNotThrow(() => Loggers.For("Test.Static.Disposed.Fresh").LogInformation("after dispose"));
            Assert.DoesNotThrow(() => logger.LogWarning("after dispose, cached logger"));
        } finally {
            Loggers.Initialize(null);
        }

        Assert.That(m_Entries, Has.Count.EqualTo(3));
        Assert.That(m_Entries[1].Message, Does.EndWith("after dispose"));
        Assert.That(m_Entries[2].Message, Does.EndWith("after dispose, cached logger"));
    }

    [Test]
    public void StaticLoggers_FollowInitialize_AndGoBackToTheConsoleAtInformation() {
        var logger = Loggers.For("Test.Static.Category");
        var factory = LoggerFactory.Create(builder => {
            builder.SetMinimumLevel(LogLevel.Trace);
            builder.AddUnityLogging(o => {
                o.EnableColoredOutput = false;
                o.CategorySegments = null;
            });
        });

        try {
            Loggers.Initialize(factory);
            logger.LogDebug("routed");

            Assert.That(m_Entries, Has.Count.EqualTo(1), "Debug is below the fallback's Information floor, so this proves the container factory is in use");
            Assert.That(m_Entries[0].Message, Is.EqualTo("[Debug, Test.Static.Category] routed"));
        } finally {
            Loggers.Initialize(null);
        }

        logger.LogDebug("dropped by the fallback");
        Assert.That(m_Entries, Has.Count.EqualTo(1));
    }
}
#endif
