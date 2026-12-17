using System.Collections.Generic;
using NUnit.Framework;

namespace Vecerdi.Extensions.Logging.Tests;

[TestFixture]
public sealed class UnityLoggerOptionsTests {
    [TestCase(null, "My.Game.Audio.Mixer", "My.Game.Audio.Mixer")]
    [TestCase(1, "My.Game.Audio.Mixer", "Mixer")]
    [TestCase(2, "My.Game.Audio.Mixer", "Audio.Mixer")]
    [TestCase(10, "My.Game.Audio.Mixer", "My.Game.Audio.Mixer")]
    [TestCase(0, "My.Game.Audio.Mixer", "Mixer")]
    [TestCase(-3, "My.Game.Audio.Mixer", "Mixer")]
    [TestCase(1, "Mixer", "Mixer")]
    [TestCase(1, "My.Game.", "My.Game.")]
    [TestCase(1, "", "")]
    public void FormatCategory_KeepsRequestedTrailingSegments(int? segments, string category, string expected) {
        var options = new UnityLoggerOptions { CategorySegments = segments };

        Assert.That(options.FormatCategory(category), Is.EqualTo(expected));
    }

}
