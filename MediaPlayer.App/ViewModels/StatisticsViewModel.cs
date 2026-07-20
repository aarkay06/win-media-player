using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Linq;
using MediaPlayer.Core.Data;

namespace MediaPlayer.App.ViewModels
{
    public partial class StatisticsViewModel : ObservableObject
    {
        private readonly IAudioRepository _audioRepository;
        private readonly IVideoRepository _videoRepository;
        private readonly IPlaybackHistoryRepository _historyRepository;
        private readonly IPlaylistRepository _playlistRepository;
        private readonly IPlaylistItemRepository _playlistItemRepository;

        [ObservableProperty]
        private int _totalTracks;

        [ObservableProperty]
        private int _totalStreams;

        [ObservableProperty]
        private int _totalLikes;

        public StatisticsViewModel(
            IAudioRepository audioRepository,
            IVideoRepository videoRepository,
            IPlaybackHistoryRepository historyRepository,
            IPlaylistRepository playlistRepository,
            IPlaylistItemRepository playlistItemRepository)
        {
            _audioRepository = audioRepository ?? throw new ArgumentNullException(nameof(audioRepository));
            _videoRepository = videoRepository ?? throw new ArgumentNullException(nameof(videoRepository));
            _historyRepository = historyRepository ?? throw new ArgumentNullException(nameof(historyRepository));
            _playlistRepository = playlistRepository ?? throw new ArgumentNullException(nameof(playlistRepository));
            _playlistItemRepository = playlistItemRepository ?? throw new ArgumentNullException(nameof(playlistItemRepository));

            RefreshStatistics();
        }

        public void RefreshStatistics()
        {
            try
            {
                var audioList = _audioRepository.GetAll().ToList();
                var videoList = _videoRepository.GetAll().ToList();
                var historyList = _historyRepository.GetAll().ToList();
                var playlists = _playlistRepository.GetAll().ToList();

                // 1. Total Tracks
                TotalTracks = audioList.Count + videoList.Count;

                // 2. Total Streams (playback history items count)
                TotalStreams = historyList.Count;

                // 3. Total Likes: Count items in Favourites playlist, fallback to items with PlayCount > 0
                var favoritesPlaylist = playlists.FirstOrDefault(p => 
                    p.Name.Equals("Favorites", StringComparison.OrdinalIgnoreCase) || 
                    p.Name.Equals("Favourites", StringComparison.OrdinalIgnoreCase) || 
                    p.Name.Contains("Favorites") || 
                    p.Name.Contains("Favourites"));

                if (favoritesPlaylist != null)
                {
                    TotalLikes = _playlistItemRepository.GetByPlaylistId(favoritesPlaylist.Id).Count();
                }
                else
                {
                    // Fallback to tracks that have been played at least once
                    int playedAudio = audioList.Count(a => a.PlayCount > 0);
                    int playedVideo = videoList.Count(v => v.PlayCount > 0);
                    TotalLikes = playedAudio + playedVideo;
                }
            }
            catch
            {
                // Fallback on database failure
                TotalTracks = 0;
                TotalStreams = 0;
                TotalLikes = 0;
            }
        }
    }
}
