using System.Collections.Generic;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Data
{
    public interface IVideoRepository
    {
        IEnumerable<VideoItem> GetAll();
        VideoItem? GetById(int id);
        VideoItem? GetByFilePath(string filePath);
        int Insert(VideoItem item);
        bool Update(VideoItem item);
        bool Delete(int id);
        IEnumerable<VideoItem> Search(string query);
    }
}
