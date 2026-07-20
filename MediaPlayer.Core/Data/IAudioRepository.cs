using System.Collections.Generic;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Data
{
    public interface IAudioRepository
    {
        IEnumerable<AudioItem> GetAll();
        AudioItem? GetById(int id);
        AudioItem? GetByFilePath(string filePath);
        int Insert(AudioItem item);
        bool Update(AudioItem item);
        bool Delete(int id);
        IEnumerable<AudioItem> Search(string query);
    }
}
