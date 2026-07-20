using System;
using System.Windows;
using Xunit;
using MediaPlayer.App.Views;

namespace MediaPlayer.Tests
{
    public class ViewTests
    {
        [Theory]
        [InlineData(1300.0, 32.0)]
        [InlineData(1000.0, 24.0)]
        [InlineData(800.0, 16.0)]
        public void WidthToPaddingConverter_ReturnsCorrectPadding(double width, double expectedPadding)
        {
            var converter = new WidthToPaddingConverter();
            var result = converter.Convert(width, typeof(Thickness), null!, System.Globalization.CultureInfo.InvariantCulture);
            
            Assert.IsType<Thickness>(result);
            var thickness = (Thickness)result;
            Assert.Equal(expectedPadding, thickness.Left);
            Assert.Equal(expectedPadding, thickness.Top);
            Assert.Equal(expectedPadding, thickness.Right);
            Assert.Equal(0, thickness.Bottom);
        }

        [Theory]
        [InlineData(5000L, "0:05")]
        [InlineData(65000L, "1:05")]
        [InlineData(3665000L, "1:01:05")]
        public void MillisecondsToTimecodeConverter_ReturnsFormattedString(long ms, string expected)
        {
            var converter = new MillisecondsToTimecodeConverter();
            var result = converter.Convert(ms, typeof(string), null!, System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(expected, result);
        }
    }
}
