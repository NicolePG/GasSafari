using GasSafari.Online;
using NUnit.Framework;

namespace GasSafari.Tests
{
    public sealed class OnlineRoomTests
    {
        [TestCase("Q5B28A", "Q5B28A")]
        [TestCase("  abcd42\r\n", "ABCD42")]
        [TestCase("a1b2c3", "A1B2C3")]
        [TestCase(null, null)]
        [TestCase("", null)]
        [TestCase("ABC12", null)]
        [TestCase("ABC1234", null)]
        [TestCase("ABC 12", null)]
        [TestCase("AB-123", null)]
        [TestCase("ABÑ123", null)]
        [TestCase("ABCDEſ", null)]
        public void NormalizesOnlySixAsciiLettersOrDigits(string input, string expected)
        {
            Assert.That(OnlineRoomCode.Normalize(input), Is.EqualTo(expected));
        }
    }
}
