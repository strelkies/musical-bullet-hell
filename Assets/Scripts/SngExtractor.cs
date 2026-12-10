using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

public class SngSongData
{
    public string songName;
    public string artist;
    public string extractedChartPath;
    public ArrayList extractedAudioPaths = new ArrayList(); // Holds all stem file paths
}

public static class SngExtractor
{
    private struct FileEntry
    {
        public string fileName;
        public ulong contentsLen;
        public ulong contentsIndex;
    }

    public static SngSongData ExtractSng(string sngFilePath)
    {
        if (!File.Exists(sngFilePath))
        {
            Debug.LogError("SNG file not found: " + sngFilePath);
            return null;
        }

        string safeFolderName = Path.GetFileNameWithoutExtension(sngFilePath);
        string outputDir = Path.Combine(Application.temporaryCachePath, "ExtractedSng", safeFolderName);
        Directory.CreateDirectory(outputDir);

        SngSongData result = new SngSongData();
        result.songName = safeFolderName;

        using (FileStream fs = new FileStream(sngFilePath, FileMode.Open, FileAccess.Read))
        using (BinaryReader reader = new BinaryReader(fs, Encoding.UTF8))
        {
            // Validate 6-byte "SNGPKG" identifier
            byte[] idBytes = reader.ReadBytes(6);
            string identifier = Encoding.ASCII.GetString(idBytes);
            if (identifier != "SNGPKG")
            {
                Debug.LogError("Invalid .sng file header: " + identifier);
                return null;
            }

            uint version = reader.ReadUInt32();
            byte[] xorMask = reader.ReadBytes(16);

            // Read Metadata section
            ulong metadataLen = reader.ReadUInt64();
            ulong metadataCount = reader.ReadUInt64();

            ulong m = 0;
            while (m != metadataCount)
            {
                int keyLen = reader.ReadInt32();
                string key = Encoding.UTF8.GetString(reader.ReadBytes(keyLen));

                int valLen = reader.ReadInt32();
                string val = Encoding.UTF8.GetString(reader.ReadBytes(valLen));

                if (key == "name") result.songName = val;
                else if (key == "artist") result.artist = val;

                m++;
            }

            // Read FileIndex section
            ulong fileMetaLen = reader.ReadUInt64();
            ulong fileCount = reader.ReadUInt64();

            ArrayList entries = new ArrayList();
            ulong f = 0;
            while (f != fileCount)
            {
                byte nameLen = reader.ReadByte();
                string fileName = Encoding.UTF8.GetString(reader.ReadBytes(nameLen));
                ulong contentsLen = reader.ReadUInt64();
                ulong contentsIndex = reader.ReadUInt64();

                FileEntry entry = new FileEntry();
                entry.fileName = fileName;
                entry.contentsLen = contentsLen;
                entry.contentsIndex = contentsIndex;
                entries.Add(entry);

                f++;
            }

            // extract notes.chart and primary audio file
            int idx = 0;
            while (idx != entries.Count)
            {
                FileEntry entry = (FileEntry)entries[idx];
                string lowerName = entry.fileName.ToLowerInvariant();

                bool isChart = (lowerName == "notes.chart");
                bool isAudio = IsSupportedAudio(lowerName);

                if (isChart || isAudio)
                {
                    string outPath = Path.Combine(outputDir, Path.GetFileName(entry.fileName));
                    ExtractAndUnmaskFile(fs, outPath, (long)entry.contentsIndex, (long)entry.contentsLen, xorMask);

                    if (isChart)
                    {
                        result.extractedChartPath = outPath;
                    }
                    else if (isAudio)
                    {
                        result.extractedAudioPaths.Add(outPath);
                    }
                }

                idx++;
            }
        }

        if (string.IsNullOrEmpty(result.extractedChartPath))
        {
            Debug.LogWarning("No notes.chart found inside .sng package (may contain notes.mid instead): " + sngFilePath);
            return null;
        }

        return result;
    }

    private static bool IsSupportedAudio(string lowerFileName)
    {
        string[] validStems =
        {
            "song.opus", "guitar.opus", "bass.opus", "rhythm.opus", "keys.opus",
            "drums.opus", "drums_1.opus", "drums_2.opus", "drums_3.opus", "drums_4.opus",
            "vocals.opus", "vocals_1.opus", "vocals_2.opus", "crowd.opus",
            "song.ogg", "guitar.ogg", "bass.ogg", "rhythm.ogg", "keys.ogg",
            "drums.ogg", "drums_1.ogg", "drums_2.ogg", "drums_3.ogg", "drums_4.ogg",
            "vocals.ogg", "vocals_1.ogg", "vocals_2.ogg", "crowd.ogg",
            "song.mp3", "guitar.mp3", "song.wav", "guitar.wav"
        };

        int i = 0;
        while (i != validStems.Length)
        {
            if (lowerFileName == validStems[i]) return true;
            i++;
        }
        return false;
    }

    private static void ExtractAndUnmaskFile(FileStream sourceStream, string destinationPath, long offset, long length, byte[] xorMask)
    {
        sourceStream.Seek(offset, SeekOrigin.Begin);

        using (FileStream outStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write))
        {
            const int bufferSize = 65536; // 64 KB chunks to avoid large memory spikes on audio files
            byte[] buffer = new byte[bufferSize];
            long totalRead = 0;

            while (totalRead != length)
            {
                long remaining = length - totalRead;
                int toRead = (remaining > bufferSize) ? bufferSize : (int)remaining;
                int bytesRead = sourceStream.Read(buffer, 0, toRead);
                if (bytesRead == 0) break;

                int i = 0;
                while (i != bytesRead)
                {
                    long fileByteIndex = totalRead + i;
                    byte xorKey = (byte)(xorMask[fileByteIndex % 16] ^ (fileByteIndex & 0xFF));
                    buffer[i] = (byte)(buffer[i] ^ xorKey);
                    i++;
                }

                outStream.Write(buffer, 0, bytesRead);
                totalRead += bytesRead;
            }
        }
    }
}
