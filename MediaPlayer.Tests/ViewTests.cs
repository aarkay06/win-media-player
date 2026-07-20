using System;
using System.Windows;
using Xunit;
using MediaPlayer.App.Views;

namespace MediaPlayer.Tests
{
    public class ViewTests
    {
        [Theory]
        [InlineData(1920.0, 32)]
        [InlineData(1280.0, 32)]
        [InlineData(1279.0, 24)]
        [InlineData(1000.0, 24)]
        [InlineData(960.0, 24)]
        [InlineData(959.0, 16)]
        [InlineData(800.0, 16)]
        [InlineData(0.0, 16)]
        public void WidthToPaddingConverter_ReturnsCorrectThickness(double width, double expectedPadding)
        {
            var converter = new WidthToPaddingConverter();
            var result = converter.Convert(width, typeof(Thickness), null!, null!);

            Assert.IsType<Thickness>(result);
            var thickness = (Thickness)result;

            Assert.Equal(expectedPadding, thickness.Left);
            Assert.Equal(expectedPadding, thickness.Top);
            Assert.Equal(expectedPadding, thickness.Right);
            Assert.Equal(0.0, thickness.Bottom);
        }

        [Fact]
        public void WidthToPaddingConverter_InvalidInput_ReturnsDefaultThickness()
        {
            var converter = new WidthToPaddingConverter();
            var result = converter.Convert("invalid", typeof(Thickness), null!, null!);

            Assert.IsType<Thickness>(result);
            var thickness = (Thickness)result;

            Assert.Equal(24.0, thickness.Left);
            Assert.Equal(24.0, thickness.Top);
            Assert.Equal(24.0, thickness.Right);
            Assert.Equal(0.0, thickness.Bottom);
        }

        [Theory]
        // Hours > 0: h:mm:ss
        [InlineData(3661000L, "1:01:01")] // 1h 1m 1s
        [InlineData(3600000L, "1:00:00")] // 1h
        // Hours == 0: m:ss
        [InlineData(61000L, "1:01")]     // 1m 1s
        [InlineData(5000L, "0:05")]      // 5s
        [InlineData(0L, "0:00")]         // 0s
        public void MillisecondsToTimecodeConverter_LongInput_ReturnsFormattedString(long ms, string expectedTimecode)
        {
            var converter = new MillisecondsToTimecodeConverter();
            var result = converter.Convert(ms, typeof(string), null!, null!);

            Assert.IsType<string>(result);
            Assert.Equal(expectedTimecode, (string)result);
        }

        [Theory]
        [InlineData(3661000, "1:01:01")]
        [InlineData(61000, "1:01")]
        [InlineData(0, "0:00")]
        public void MillisecondsToTimecodeConverter_IntInput_ReturnsFormattedString(int ms, string expectedTimecode)
        {
            var converter = new MillisecondsToTimecodeConverter();
            var result = converter.Convert(ms, typeof(string), null!, null!);

            Assert.IsType<string>(result);
            Assert.Equal(expectedTimecode, (string)result);
        }

        [Fact]
        public void MillisecondsToTimecodeConverter_InvalidInput_ReturnsFallback()
        {
            var converter = new MillisecondsToTimecodeConverter();
            var result = converter.Convert("invalid", typeof(string), null!, null!);

            Assert.IsType<string>(result);
            Assert.Equal("0:00", (string)result);
        }
    }
}
