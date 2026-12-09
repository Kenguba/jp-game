using UnityEngine;

namespace FDSGAME.Core
{
    /// <summary>
    /// Pronunciation hook. V1 ships a placeholder implementation; swapping in
    /// recorded audio clips or a Japanese TTS plugin only means providing a
    /// different IPronunciationPlayer, no call-site changes.
    /// </summary>
    public interface IPronunciationPlayer
    {
        void Play(KanaEntry entry);
    }

    /// <summary>
    /// Placeholder: logs the target and pulses a speaker icon via UIManager.
    /// Replace with clip-based playback (Resources/Audio/Kana/{romaji}.mp3)
    /// once recordings exist.
    /// </summary>
    public class PlaceholderPronunciation : IPronunciationPlayer
    {
        public void Play(KanaEntry entry)
        {
            Debug.Log($"[Pronunciation] play '{entry.Romaji}' ({entry.Glyph})");
            // TODO(audio): AudioSource.PlayOneShot(clip for entry.Romaji)
        }
    }
}
