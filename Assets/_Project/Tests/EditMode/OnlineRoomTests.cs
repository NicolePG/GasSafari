using System;
using System.Collections;
using System.Net.Sockets;
using System.Threading.Tasks;
using GasSafari.Online;
using NUnit.Framework;
using UnityEngine.TestTools;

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

        [UnityTest]
        public IEnumerator DnsFailureShowsRetryAndRepeatsOnlyTheRequest()
        {
            int requests = 0;
            int notices = 0;
            var retry = LobbyDnsRetry.RunAsync(() => ++requests == 1
                ? Task.FromException<int>(new InvalidOperationException("Cannot resolve destination host"))
                : Task.FromResult(42), () => notices++);
            while (!retry.IsCompleted)
                yield return null;
            var answer = retry.GetAwaiter().GetResult();
            Assert.That(answer, Is.EqualTo(42));
            Assert.That(requests, Is.EqualTo(2));
            Assert.That(notices, Is.EqualTo(1));
        }

        [Test]
        public void ClassifiesNestedDnsFailuresAndPassesThroughOtherErrors()
        {
            var dnsError = new InvalidOperationException("Lobby error", new SocketException((int)SocketError.HostNotFound));
            Assert.That(LobbyDnsRetry.IsResolutionFailure(dnsError), Is.True);
            Assert.That(LobbyDnsRetry.IsResolutionFailure(new TimeoutException()), Is.False);
        }
    }
}
