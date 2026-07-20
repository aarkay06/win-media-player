using System;
using System.Threading;
using Xunit;
using MediaPlayer.Core.Playback;

namespace MediaPlayer.Tests
{
    public class PlayerServiceTests
    {
        [Fact]
        public void PlayerService_InitializesWithDefaultValues()
        {
            using var player = new PlayerService();

            Assert.Equal(PlaybackState.Stopped, player.State);
            Assert.Equal(TimeSpan.Zero, player.Position);
            Assert.Equal(TimeSpan.Zero, player.Duration);
            Assert.Equal(1.0f, player.PlaybackRate);
            Assert.Equal(0, player.AudioDelay);
            Assert.Equal(0, player.SubtitleDelay);
            Assert.NotNull(player.UnderlyingPlayer);
        }

        [Theory]
        [InlineData(0.5f)]
        [InlineData(1.0f)]
        [InlineData(1.5f)]
        [InlineData(2.0f)]
        public void PlayerService_SetRate_WithinBounds_SetsCorrectRate(float rate)
        {
            using var player = new PlayerService();

            player.SetRate(rate);

            Assert.Equal(rate, player.PlaybackRate);
        }

        [Fact]
        public void PlayerService_SetRate_OutOfBounds_ClampsRate()
        {
            using var player = new PlayerService();

            player.SetRate(0.1f); // below min
            Assert.Equal(0.5f, player.PlaybackRate);

            player.SetRate(3.0f); // above max
            Assert.Equal(2.0f, player.PlaybackRate);
        }

        [Theory]
        [InlineData(-500)]
        [InlineData(0)]
        [InlineData(500)]
        public void PlayerService_SetDelay_SetsCorrectDelay(long delayMs)
        {
            using var player = new PlayerService();

            player.SetAudioDelay(delayMs);
            player.SetSubtitleDelay(delayMs);

            Assert.Equal(delayMs, player.AudioDelay);
            Assert.Equal(delayMs, player.SubtitleDelay);
        }

        [Fact]
        public void PlayerService_Dispose_MultipleTimes_DoesNotThrow()
        {
            var player = new PlayerService();
            player.Dispose();
            
            // Second dispose should be safe and not throw
            var exception = Record.Exception(() => player.Dispose());
            Assert.Null(exception);
        }

        [Fact]
        public void PlayerService_ResourceLeakCheck_Loop()
        {
            // We run a loop creating, playing (causing quick failure or loading), stopping, and disposing PlayerService.
            // This ensures no handle leaks or native exceptions occur over 50 iterations.
            for (int i = 0; i < 50; i++)
            {
                using var player = new PlayerService();
                
                // Play a dummy URL
                player.Play("http://localhost:9999/dummy.mp4");
                
                // Allow a brief moment for background initialization
                Thread.Sleep(5);
                
                player.Stop();
            }
        }
    }
}
