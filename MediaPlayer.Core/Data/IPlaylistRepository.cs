using System.Collections.Generic;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Data
{
    public interface IPlaylistRepository
    {
        IEnumerable<Playlist> GetAll();
        Playlist? GetById(int id);
        int Insert(Playlist playlist);
        bool Update(Playlist playlist);
        bool Delete(int id);
    }
}
