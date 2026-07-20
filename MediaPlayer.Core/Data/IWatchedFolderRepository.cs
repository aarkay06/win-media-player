using System.Collections.Generic;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Data
{
    public interface IWatchedFolderRepository
    {
        IEnumerable<WatchedFolder> GetAll();
        WatchedFolder? GetById(int id);
        WatchedFolder? GetByPath(string path);
        int Insert(WatchedFolder folder);
        bool Delete(int id);
    }
}
