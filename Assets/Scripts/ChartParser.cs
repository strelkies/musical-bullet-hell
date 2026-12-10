using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

public class ChartParser
{
    private struct TempoEvent
    {
        public int tick;
        public float bpm;
    }

    private struct TimeSigEvent
    {
        public int tick;
        public int numerator;
        public int denominator;
    }


    public static List<ChartNote> ParseChart(string filePath, string diffSection = "[ExpertSingle]")
    {
        string[] lines = File.ReadAllLines(filePath);
        int resolution = 192;
        List<TempoEvent> tempoEvents = new List<TempoEvent>();
        List<TimeSigEvent> timeSigEvents = new List<TimeSigEvent>();
        List<ChartNote> notes = new List<ChartNote>();

        string currSection = "";

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                currSection = line;
                continue;
            }

            if (currSection == "[Song]" && line.StartsWith("Resolution"))
            {
                string[] parts = line.Split("=");
                resolution = int.Parse(parts[1].Trim());
            }
            else if (currSection == "[SyncTrack]")
            {
                // Format: 0 = B 120000
                Match match = Regex.Match(line, @"^(\d+)\s*=\s*B\s*(\d+)");
                if (match.Success)
                {
                    tempoEvents.Add(new TempoEvent
                    {
                        tick = int.Parse(match.Groups[1].Value),
                        bpm = int.Parse(match.Groups[2].Value) / 1000f
                    });
                }

                Match tsMatch = Regex.Match(line, @"^(\d+)\s*=\s*TS\s*(\d+)(?:\s+(\d+))?");
                if (tsMatch.Success)
                {
                    int num = int.Parse(tsMatch.Groups[2].Value);
                    int denomExp = tsMatch.Groups[3].Success ? int.Parse(tsMatch.Groups[3].Value) : 2;
                    int denom = (int)Math.Pow(2, denomExp);

                    timeSigEvents.Add(new TimeSigEvent
                    {
                        tick = int.Parse(tsMatch.Groups[1].Value),
                                      numerator = num,
                                      denominator = denom
                    });
                }
            }
            else if (currSection == diffSection)
            {
                // Format: 768 = N 0 0
                Match match = Regex.Match(line, @"^(\d+)\s*=\s*N\s*(\d+)\s*(\d+)");
                if (match.Success)
                {
                    int lane = int.Parse(match.Groups[2].Value);
                    // ignore "mutating" flags, include open notes
                    if (lane >= 0 && lane <= 4 || lane == 7)
                    {
                        notes.Add(new ChartNote
                        {
                            tick = int.Parse(match.Groups[1].Value),
                            lane = lane,
                            duration = int.Parse(match.Groups[3].Value) // Converted below
                        });
                    }
                }
            }
        }
        
        ConvertTickstoTime(notes, tempoEvents, resolution);
        AssignMeasures(notes, timeSigEvents, resolution);
        return notes;
    }

    private static void AssignMeasures(List<ChartNote> notes, List<TimeSigEvent> timeSigs, int resolution)
    {
        if (timeSigs.Count == 0)
        {
            timeSigs.Add(new TimeSigEvent { tick = 0, numerator = 4, denominator = 4 });
        }

        int tsIndex = 0;
        int lastTick = 0;
        double accumulatedMeasures = 0.0;

        int i = 0;
        while (i != notes.Count)
        {
            ChartNote note = notes[i];

            while (tsIndex + 1 != timeSigs.Count && timeSigs[tsIndex + 1].tick <= note.tick)
            {
                int nextTick = timeSigs[tsIndex + 1].tick;
                double ticksPerMeasure = resolution * timeSigs[tsIndex].numerator * (4.0 / timeSigs[tsIndex].denominator);
                accumulatedMeasures += (nextTick - lastTick) / ticksPerMeasure;
                lastTick = nextTick;
                tsIndex++;
            }

            double currentTicksPerMeasure = resolution * timeSigs[tsIndex].numerator * (4.0 / timeSigs[tsIndex].denominator);
            double exactMeasure = accumulatedMeasures + ((note.tick - lastTick) / currentTicksPerMeasure);
            note.measureIndex = (int)Math.Floor(exactMeasure);

            i++;
        }
    }

    private static void ConvertTickstoTime(List<ChartNote> notes, List<TempoEvent> tempos, int resolution)
    {
        if (tempos.Count == 0) tempos.Add(new TempoEvent { tick = 0, bpm = 120.0f});

        int tempoIndex = 0;
        float currBPM = tempos[0].bpm;
        int lastTick = 0;
        float accumulatedTime = 0f;

        foreach (ChartNote note in notes)
        {
            while (tempoIndex + 1 < tempos.Count && tempos[tempoIndex + 1].tick <= note.tick)
            {
                int nextTempoTick = tempos[tempoIndex + 1].tick;
                accumulatedTime += ((nextTempoTick - lastTick) / (float)resolution) * (60f / currBPM);
                lastTick = nextTempoTick;
                tempoIndex++;
                currBPM = tempos[tempoIndex].bpm;
            }

            float noteTime = accumulatedTime + ((note.tick - lastTick) / (float)resolution) * (60f / currBPM);
            note.timeInSeconds = noteTime;
            note.duration = (note.duration / (float)resolution) * (60 / currBPM);
        }
    }
}
