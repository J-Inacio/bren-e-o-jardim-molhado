using UnityEditor;
using UnityEngine;

public class AudioImport : AssetPostprocessor
{
    public const string Folder = "Assets/_Project/Audio";

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(Folder)) return;
        var importer = (AudioImporter)assetImporter;
        importer.forceToMono = true;
        bool longClip = assetPath.Contains("musica_") || assetPath.Contains("chuva");
        AudioImporterSampleSettings s = importer.defaultSampleSettings;
        s.loadType = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = longClip ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
        s.quality = 0.6f;
        importer.defaultSampleSettings = s;
    }
}
