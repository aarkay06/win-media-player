using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace MediaPlayer.Tests
{
    public class ThemeTests
    {
        [Fact]
        public void DarkAndLightThemes_HaveParity()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            
            // Navigate up from bin/Debug/net8.0-windows10.0.19041.0/ to solution folder
            string darkPath = Path.GetFullPath(Path.Combine(baseDir, "../../../../MediaPlayer.App/Themes/Dark.xaml"));
            string lightPath = Path.GetFullPath(Path.Combine(baseDir, "../../../../MediaPlayer.App/Themes/Light.xaml"));

            if (!File.Exists(darkPath))
            {
                // Fallback for different project structures or test runners
                darkPath = Path.GetFullPath(Path.Combine(baseDir, "../../MediaPlayer.App/Themes/Dark.xaml"));
                lightPath = Path.GetFullPath(Path.Combine(baseDir, "../../MediaPlayer.App/Themes/Light.xaml"));
            }

            Assert.True(File.Exists(darkPath), $"Dark theme not found at {darkPath}");
            Assert.True(File.Exists(lightPath), $"Light theme not found at {lightPath}");

            XDocument darkDoc = XDocument.Load(darkPath);
            XDocument lightDoc = XDocument.Load(lightPath);

            XNamespace xNamespace = "http://schemas.microsoft.com/winfx/2006/xaml";

            var darkKeys = darkDoc.Root?.Elements()
                .Select(e => e.Attribute(xNamespace + "Key")?.Value)
                .Where(v => v != null)
                .OrderBy(v => v)
                .ToList();

            var lightKeys = lightDoc.Root?.Elements()
                .Select(e => e.Attribute(xNamespace + "Key")?.Value)
                .Where(v => v != null)
                .OrderBy(v => v)
                .ToList();

            Assert.NotNull(darkKeys);
            Assert.NotNull(lightKeys);
            Assert.True(darkKeys.Count > 0, "No keys found in Dark.xaml");

            // Compare key lists
            Assert.Equal(darkKeys, lightKeys);
        }
    }
}
