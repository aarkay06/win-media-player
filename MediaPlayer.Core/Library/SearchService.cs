using System;
using System.Collections.Generic;
using MediaPlayer.Core.Data;
using MediaPlayer.Core.Models;

namespace MediaPlayer.Core.Library
{
    public interface ISearchService
    {
        IEnumerable<AudioItem> SearchAudio(string query);
        IEnumerable<VideoItem> SearchVideos(string query);
    }

    public class SearchService : ISearchService
    {
        private readonly IAudioRepository _audioRepo;
        private readonly IVideoRepository _videoRepo;

        public SearchService(IAudioRepository audioRepo, IVideoRepository videoRepo)
        {
            _audioRepo = audioRepo ?? throw new ArgumentNullException(nameof(audioRepo));
            _videoRepo = videoRepo ?? throw new ArgumentNullException(nameof(videoRepo));
        }

        public IEnumerable<AudioItem> SearchAudio(string query)
        {
            return _audioRepo.Search(query);
        }

        public IEnumerable<VideoItem> SearchVideos(string query)
        {
            return _videoRepo.Search(query);
        }
    }
}
