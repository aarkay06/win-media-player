using System;
using System.IO;

namespace MediaPlayer.Core.Library
{
    public interface IMetadataService
    {
        (string Title, string Artist, string Album) NormalizeMetadata(string filePath, string? title, string? artist, string? album);
    }

    public class MetadataService : IMetadataService
    {
        public (string Title, string Artist, string Album) NormalizeMetadata(string filePath, string? title, string? artist, string? album)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

            string normalizedTitle = string.IsNullOrWhiteSpace(title)
                ? Path.GetFileNameWithoutExtension(filePath)
                : title.Trim();

            string normalizedArtist = string.IsNullOrWhiteSpace(artist)
                ? "Unknown Artist"
                : artist.Trim();

            string normalizedAlbum = string.IsNullOrWhiteSpace(album)
                ? "Unknown Album"
                : album.Trim();

            return (normalizedTitle, normalizedArtist, normalizedAlbum);
        }
    }
}
