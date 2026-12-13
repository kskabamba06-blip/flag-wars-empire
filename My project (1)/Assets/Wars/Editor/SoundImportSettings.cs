using UnityEditor;
using UnityEngine;

namespace Wars.EditorTools
{
    /// <summary>Songs stay packed until they are played. Short sounds are unpacked at the start, so that they play at once.</summary>
    public class SoundImportSettings : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Sounds/")) return;
            bool song = assetPath.Contains("calm") || assetPath.Contains("battle");
            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = song;
            var s = importer.defaultSampleSettings;
            s.loadType = song ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = song ? 0.45f : 0.6f;
            s.preloadAudioData = true;
            importer.defaultSampleSettings = s;
        }
    }
}
