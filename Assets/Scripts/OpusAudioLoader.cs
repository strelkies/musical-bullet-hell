using System.Collections;
using System.IO;
using UnityEngine;
using Concentus.Structs;
using Concentus.Oggfile;

public static class OpusAudioLoader
{
    public static AudioClip LoadOpusToAudioClip(string opusFilePath)
    {
        if (!File.Exists(opusFilePath))
        {
            Debug.LogError("Opus file not found: " + opusFilePath);
            return null;
        }

        const int sampleRate = 48000;
        const int channels = 2;

        ArrayList sampleChunks = new ArrayList();
        int totalSamples = 0;

        using (FileStream fileStream = new FileStream(opusFilePath, FileMode.Open, FileAccess.Read))
        {
            OpusDecoder decoder = new OpusDecoder(sampleRate, channels);
            OpusOggReadStream oggStream = new OpusOggReadStream(decoder, fileStream);

            while (oggStream.HasNextPacket)
            {
                short[] packet = oggStream.DecodeNextPacket();
                if (packet != null && packet.Length != 0)
                {
                    sampleChunks.Add(packet);
                    totalSamples += packet.Length;
                }
            }
        }

        if (totalSamples == 0)
        {
            Debug.LogError("Decoded 0 samples from Opus file: " + opusFilePath);
            return null;
        }

        // Convert 16-bit PCM shorts into normalized -1.0f to 1.0f floats for Unity
        float[] floatData = new float[totalSamples];
        int writeIndex = 0;
        int c = 0;

        while (c != sampleChunks.Count)
        {
            short[] chunk = (short[])sampleChunks[c];
            int s = 0;
            while (s != chunk.Length)
            {
                floatData[writeIndex] = chunk[s] / 32768f;
                writeIndex++;
                s++;
            }
            c++;
        }

        int frameCount = totalSamples / channels;
        string clipName = Path.GetFileNameWithoutExtension(opusFilePath);
        AudioClip clip = AudioClip.Create(clipName, frameCount, channels, sampleRate, false);
        clip.SetData(floatData, 0);

        return clip;
    }
}
