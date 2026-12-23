using System;
using System.IO;
using System.Text;
using NumberDrop.Config;
using UnityEngine;

namespace NumberDrop.Editor
{
    public static class ProceduralPuzzleSfxGenerator
    {
        public const int SampleRate = 44100;

        // C-Major Pentatonic concert pitches (A4 = 440 Hz)
        private const double NoteC3 = 130.8128;
        private const double NoteC4 = 261.6256;
        private const double NoteD4 = 293.6648;
        private const double NoteE4 = 329.6276;
        private const double NoteG4 = 391.9954;
        private const double NoteC5 = 523.2511;
        private const double NoteD5 = 587.3295;
        private const double NoteE5 = 659.2551;
        private const double NoteG5 = 783.9909;
        private const double NoteA5 = 880.0000;
        private const double NoteC6 = 1046.5023;
        private const double NoteE6 = 1318.5102;

        public static byte[] GenerateWav(SfxCue cue)
        {
            double[] mix = SynthesizeSamples(cue, out double targetPeak, out double lowPassHz);
            ApplyMasterPolish(mix, lowPassHz, targetPeak);
            return EncodePcm16MonoWav(mix, SampleRate);
        }

        private static double[] SynthesizeSamples(SfxCue cue, out double targetPeak, out double lowPassHz)
        {
            uint seed = 0x517CC1B7u ^ ((uint)cue + 1u) * 2654435761u;
            lowPassHz = 8200.0;

            switch (cue)
            {
                case SfxCue.UiPress:
                {
                    // Soft silky woodblock bubble tap for buttons & subtle column hover ticks
                    targetPeak = 0.56;
                    lowPassHz = 6400.0;
                    double[] buf = Allocate(0.068);
                    AddWoodTap(buf, 0.0, 660.0, 0.24, 0.055, 0.72, 0.14, 2200.0, ref seed);
                    AddMarimbaNote(buf, 0.0, NoteE5, 0.055, 0.22, 0.16, 0.02, ref seed);
                    return buf;
                }

                case SfxCue.DropStart:
                {
                    // Light airy glide + muted downward wooden pluck
                    targetPeak = 0.58;
                    lowPassHz = 5600.0;
                    double[] buf = Allocate(0.135);
                    AddAirSwoosh(buf, 0.0, 0.115, 2400.0, 720.0, 0.24, ref seed);
                    AddWoodTap(buf, 0.004, NoteG5, 0.32, 0.080, 0.42, 0.06, 1800.0, ref seed);
                    AddMarimbaNote(buf, 0.012, NoteE5, 0.105, 0.34, 0.18, 0.02, ref seed);
                    return buf;
                }

                case SfxCue.Landing:
                {
                    // Cushioned warm wooden tile settle
                    targetPeak = 0.68;
                    lowPassHz = 3600.0;
                    double[] buf = Allocate(0.115);
                    AddWoodTap(buf, 0.0, 196.0, 0.58, 0.095, 0.85, 0.22, 1100.0, ref seed);
                    AddWoodTap(buf, 0.003, 465.0, 0.28, 0.042, 0.34, 0.08, 1600.0, ref seed);
                    return buf;
                }

                case SfxCue.Merge:
                {
                    // Exact C5 (523.25 Hz) warm rosewood marimba pop — x1 base of the ascending combo scale
                    targetPeak = 0.76;
                    lowPassHz = 7600.0;
                    double[] buf = Allocate(0.250);
                    AddMarimbaNote(buf, 0.0, NoteC5, 0.235, 0.86, 0.26, 0.09, ref seed);
                    AddCelestaBell(buf, 0.005, NoteC5 * 2.0, 0.155, 0.14, 0.14);
                    AddWoodTap(buf, 0.0, 420.0, 0.22, 0.036, 0.16, 0.05, 1700.0, ref seed);
                    return buf;
                }

                case SfxCue.Cascade:
                {
                    // Exact C5 (523.25 Hz) brighter celesta-marimba hybrid — pitched cleanly across pentatonic notes x2..x8!
                    targetPeak = 0.78;
                    lowPassHz = 8800.0;
                    double[] buf = Allocate(0.285);
                    AddMarimbaNote(buf, 0.0, NoteC5, 0.255, 0.72, 0.34, 0.07, ref seed);
                    AddCelestaBell(buf, 0.004, NoteC5, 0.270, 0.42, 0.28);
                    AddCelestaBell(buf, 0.014, NoteC5 * 2.0, 0.190, 0.16, 0.16);
                    return buf;
                }

                case SfxCue.MergeBig:
                {
                    // Lush staggered C-Major celesta bloom for big multi-merges & x4+ combos
                    targetPeak = 0.78;
                    lowPassHz = 9000.0;
                    double[] buf = Allocate(0.460);
                    AddMarimbaNote(buf, 0.000, NoteC5, 0.340, 0.48, 0.26, 0.05, ref seed);
                    AddCelestaBell(buf, 0.022, NoteE5, 0.360, 0.42, 0.24);
                    AddCelestaBell(buf, 0.044, NoteG5, 0.380, 0.46, 0.26);
                    AddCelestaBell(buf, 0.072, NoteC6, 0.370, 0.50, 0.28);
                    return buf;
                }

                case SfxCue.Invalid:
                {
                    // Soft double muted wooden bump (friendly full-column cue, never a harsh buzzer)
                    targetPeak = 0.60;
                    lowPassHz = 2400.0;
                    double[] buf = Allocate(0.160);
                    AddWoodTap(buf, 0.000, 188.0, 0.25, 0.065, 0.72, 0.12, 950.0, ref seed);
                    AddWoodTap(buf, 0.056, 148.0, 0.22, 0.082, 0.64, 0.10, 820.0, ref seed);
                    return buf;
                }

                case SfxCue.Undo:
                {
                    // Dreamy 3-note descending rewind ripple (G5 -> E5 -> C5)
                    targetPeak = 0.70;
                    lowPassHz = 7200.0;
                    double[] buf = Allocate(0.300);
                    AddAirSwoosh(buf, 0.0, 0.180, 780.0, 2100.0, 0.14, ref seed);
                    AddMarimbaNote(buf, 0.000, NoteG5, 0.155, 0.52, 0.22, 0.04, ref seed);
                    AddMarimbaNote(buf, 0.056, NoteE5, 0.175, 0.56, 0.20, 0.04, ref seed);
                    AddCelestaBell(buf, 0.112, NoteC5, 0.180, 0.58, 0.18);
                    return buf;
                }

                case SfxCue.Restart:
                {
                    // Fresh rising 3-note marimba sweep (C5 -> E5 -> G5)
                    targetPeak = 0.70;
                    lowPassHz = 7800.0;
                    double[] buf = Allocate(0.310);
                    AddMarimbaNote(buf, 0.000, NoteC5, 0.165, 0.52, 0.22, 0.05, ref seed);
                    AddMarimbaNote(buf, 0.054, NoteE5, 0.175, 0.56, 0.24, 0.05, ref seed);
                    AddCelestaBell(buf, 0.108, NoteG5, 0.195, 0.62, 0.22);
                    return buf;
                }

                case SfxCue.GameOver:
                {
                    // Gentle, unhurried felt-piano 4-note resolution (G4 -> E4 -> D4 -> C4 + warm C3 cushion)
                    targetPeak = 0.72;
                    lowPassHz = 5200.0;
                    double[] buf = Allocate(0.920);
                    AddFeltPianoNote(buf, 0.000, NoteG4, 0.340, 0.58);
                    AddFeltPianoNote(buf, 0.145, NoteE4, 0.350, 0.54);
                    AddFeltPianoNote(buf, 0.290, NoteD4, 0.360, 0.50);
                    AddFeltPianoNote(buf, 0.435, NoteC4, 0.460, 0.64);
                    AddFeltPianoNote(buf, 0.435, NoteC3, 0.460, 0.34);
                    AddFeltPianoNote(buf, 0.445, NoteG4, 0.420, 0.16);
                    return buf;
                }

                case SfxCue.NewRecord:
                {
                    // Sparkling pentatonic fanfare (C5 -> E5 -> G5 -> A5 -> C6 + delicate E6 bloom)
                    targetPeak = 0.80;
                    lowPassHz = 9200.0;
                    double[] buf = Allocate(0.720);
                    AddMarimbaNote(buf, 0.000, NoteC5, 0.260, 0.48, 0.24, 0.05, ref seed);
                    AddMarimbaNote(buf, 0.068, NoteE5, 0.270, 0.50, 0.26, 0.05, ref seed);
                    AddCelestaBell(buf, 0.136, NoteG5, 0.320, 0.52, 0.26);
                    AddCelestaBell(buf, 0.204, NoteA5, 0.340, 0.54, 0.26);
                    AddCelestaBell(buf, 0.278, NoteC6, 0.420, 0.68, 0.30);
                    AddMarimbaNote(buf, 0.278, NoteC5, 0.400, 0.36, 0.20, 0.03, ref seed);
                    AddCelestaBell(buf, 0.312, NoteE6, 0.380, 0.34, 0.22);
                    return buf;
                }

                case SfxCue.OverlayOpen:
                {
                    // Soft feather-light upward pair (C5 -> G5)
                    targetPeak = 0.58;
                    lowPassHz = 6800.0;
                    double[] buf = Allocate(0.175);
                    AddAirSwoosh(buf, 0.0, 0.110, 900.0, 2200.0, 0.12, ref seed);
                    AddMarimbaNote(buf, 0.000, NoteC5, 0.115, 0.46, 0.18, 0.03, ref seed);
                    AddCelestaBell(buf, 0.042, NoteG5, 0.125, 0.44, 0.18);
                    return buf;
                }

                case SfxCue.OverlayClose:
                {
                    // Soft airy settle downward (G5 -> C5)
                    targetPeak = 0.56;
                    lowPassHz = 6400.0;
                    double[] buf = Allocate(0.165);
                    AddAirSwoosh(buf, 0.0, 0.105, 2000.0, 820.0, 0.11, ref seed);
                    AddMarimbaNote(buf, 0.000, NoteG5, 0.105, 0.42, 0.18, 0.03, ref seed);
                    AddMarimbaNote(buf, 0.042, NoteC5, 0.115, 0.46, 0.16, 0.03, ref seed);
                    return buf;
                }

                case SfxCue.Confirm:
                {
                    // Warm, confident 2-note positive chime (C5 -> G5)
                    targetPeak = 0.68;
                    lowPassHz = 7800.0;
                    double[] buf = Allocate(0.225);
                    AddMarimbaNote(buf, 0.000, NoteC5, 0.155, 0.58, 0.24, 0.06, ref seed);
                    AddCelestaBell(buf, 0.052, NoteG5, 0.168, 0.60, 0.24);
                    return buf;
                }

                case SfxCue.Cancel:
                {
                    // Mellow gentle 2-note step down (E5 -> C5)
                    targetPeak = 0.58;
                    lowPassHz = 6200.0;
                    double[] buf = Allocate(0.165);
                    AddMarimbaNote(buf, 0.000, NoteE5, 0.105, 0.46, 0.18, 0.04, ref seed);
                    AddMarimbaNote(buf, 0.046, NoteC5, 0.115, 0.50, 0.16, 0.03, ref seed);
                    return buf;
                }

                default: // OptionChanged
                {
                    // Crisp kalimba toggle ping (A5 880 Hz with gentle tactile click)
                    targetPeak = 0.60;
                    lowPassHz = 7200.0;
                    double[] buf = Allocate(0.125);
                    AddWoodTap(buf, 0.0, 740.0, 0.18, 0.030, 0.28, 0.06, 2000.0, ref seed);
                    AddMarimbaNote(buf, 0.0, NoteA5, 0.118, 0.68, 0.22, 0.04, ref seed);
                    return buf;
                }
            }
        }

        private static double[] Allocate(double durationSec)
        {
            int count = Mathf.Max(64, Mathf.CeilToInt((float)(durationSec * SampleRate)));
            return new double[count];
        }

        private static void AddMarimbaNote(
            double[] buffer,
            double startSec,
            double freqHz,
            double durationSec,
            double amplitude,
            double brightness,
            double woodClick,
            ref uint seed)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt((float)(startSec * SampleRate)));
            int len = Mathf.Max(1, Mathf.RoundToInt((float)(durationSec * SampleRate)));
            int end = Math.Min(buffer.Length, start + len);
            double phase1 = 0.0;
            double phase2 = 0.0;
            double phase4 = 0.0;
            double lpNoise = 0.0;
            double lpAlpha = LowPassAlpha(1400.0);
            double tau1 = Math.Max(0.025, durationSec * 0.34);
            double tau2 = tau1 * 0.44;
            double tau4 = tau1 * 0.16;
            double attackSec = 0.0025;

            for (int i = start; i < end; i++)
            {
                double t = (i - start) / (double)SampleRate;
                double u = (i - start) / (double)Math.Max(1, len - 1);
                double attack = t < attackSec ? 0.5 - 0.5 * Math.Cos(Math.PI * t / attackSec) : 1.0;
                double tailFade = u > 0.84 ? Math.Cos((u - 0.84) / 0.16 * (Math.PI * 0.5)) : 1.0;
                double settle = 1.0 + 0.011 * Math.Exp(-t / 0.007);
                double instFreq = freqHz * settle;

                phase1 += 2.0 * Math.PI * instFreq / SampleRate;
                phase2 += 2.0 * Math.PI * (instFreq * 2.0) / SampleRate;
                phase4 += 2.0 * Math.PI * (instFreq * 3.98) / SampleRate;

                double env1 = Math.Exp(-t / tau1);
                double env2 = Math.Exp(-t / tau2);
                double env4 = Math.Exp(-t / tau4);

                double tone =
                    Math.Sin(phase1) * env1 +
                    (0.24 * brightness) * Math.Sin(phase2) * env2 +
                    (0.07 * brightness) * Math.Sin(phase4) * env4;

                double click = 0.0;
                if (woodClick > 0.0 && t < 0.016)
                {
                    lpNoise += lpAlpha * (NextWhite(ref seed) - lpNoise);
                    click = lpNoise * Math.Exp(-t / 0.0032) * woodClick;
                }

                buffer[i] += (tone + click) * attack * tailFade * amplitude;
            }
        }

        private static void AddCelestaBell(
            double[] buffer,
            double startSec,
            double freqHz,
            double durationSec,
            double amplitude,
            double shimmer)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt((float)(startSec * SampleRate)));
            int len = Mathf.Max(1, Mathf.RoundToInt((float)(durationSec * SampleRate)));
            int end = Math.Min(buffer.Length, start + len);
            double tau1 = Math.Max(0.040, durationSec * 0.42);
            double tau2 = tau1 * 0.52;
            double tau3 = tau1 * 0.26;
            double attackSec = 0.004;

            for (int i = start; i < end; i++)
            {
                double t = (i - start) / (double)SampleRate;
                double u = (i - start) / (double)Math.Max(1, len - 1);
                double attack = t < attackSec ? 0.5 - 0.5 * Math.Cos(Math.PI * t / attackSec) : 1.0;
                double tailFade = u > 0.82 ? Math.Cos((u - 0.82) / 0.18 * (Math.PI * 0.5)) : 1.0;

                double p1 = 2.0 * Math.PI * freqHz * t;
                double pDet = 2.0 * Math.PI * (freqHz * 1.0028) * t;
                double env1 = Math.Exp(-t / tau1);
                double env2 = Math.Exp(-t / tau2);
                double env3 = Math.Exp(-t / tau3);

                double sample =
                    (0.76 * Math.Sin(p1) + 0.24 * Math.Sin(pDet)) * env1 +
                    (0.24 * shimmer) * Math.Sin(p1 * 2.0) * env2 +
                    (0.08 * shimmer) * Math.Sin(p1 * 3.0) * env3;

                buffer[i] += sample * attack * tailFade * amplitude;
            }
        }

        private static void AddFeltPianoNote(
            double[] buffer,
            double startSec,
            double freqHz,
            double durationSec,
            double amplitude)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt((float)(startSec * SampleRate)));
            int len = Mathf.Max(1, Mathf.RoundToInt((float)(durationSec * SampleRate)));
            int end = Math.Min(buffer.Length, start + len);
            double tau1 = Math.Max(0.08, durationSec * 0.46);
            double tau2 = tau1 * 0.42;
            double tau3 = tau1 * 0.22;
            double attackSec = 0.006;

            for (int i = start; i < end; i++)
            {
                double t = (i - start) / (double)SampleRate;
                double u = (i - start) / (double)Math.Max(1, len - 1);
                double attack = t < attackSec ? 0.5 - 0.5 * Math.Cos(Math.PI * t / attackSec) : 1.0;
                double tailFade = u > 0.78 ? Math.Cos((u - 0.78) / 0.22 * (Math.PI * 0.5)) : 1.0;

                double p = 2.0 * Math.PI * freqHz * t;
                double sample =
                    Math.Sin(p) * Math.Exp(-t / tau1) +
                    0.18 * Math.Sin(p * 2.0 + 0.15) * Math.Exp(-t / tau2) +
                    0.045 * Math.Sin(p * 3.0) * Math.Exp(-t / tau3);

                buffer[i] += sample * attack * tailFade * amplitude;
            }
        }

        private static void AddWoodTap(
            double[] buffer,
            double startSec,
            double baseFreqHz,
            double pitchDropRatio,
            double durationSec,
            double amplitude,
            double noiseAmp,
            double noiseCutoffHz,
            ref uint seed)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt((float)(startSec * SampleRate)));
            int len = Mathf.Max(1, Mathf.RoundToInt((float)(durationSec * SampleRate)));
            int end = Math.Min(buffer.Length, start + len);
            double phase = 0.0;
            double lp = 0.0;
            double alpha = LowPassAlpha(noiseCutoffHz);
            double tauBody = Math.Max(0.008, durationSec * 0.28);
            double tauNoise = Math.Max(0.004, durationSec * 0.16);
            double attackSec = 0.0018;

            for (int i = start; i < end; i++)
            {
                double t = (i - start) / (double)SampleRate;
                double u = (i - start) / (double)Math.Max(1, len - 1);
                double attack = t < attackSec ? 0.5 - 0.5 * Math.Cos(Math.PI * t / attackSec) : 1.0;
                double tailFade = u > 0.80 ? Math.Cos((u - 0.80) / 0.20 * (Math.PI * 0.5)) : 1.0;

                double freq = baseFreqHz * (1.0 + pitchDropRatio * Math.Exp(-t / 0.011));
                phase += 2.0 * Math.PI * freq / SampleRate;
                double body = Math.Sin(phase) * Math.Exp(-t / tauBody);

                lp += alpha * (NextWhite(ref seed) - lp);
                double perc = lp * Math.Exp(-t / tauNoise) * noiseAmp;

                buffer[i] += (body + perc) * attack * tailFade * amplitude;
            }
        }

        private static void AddAirSwoosh(
            double[] buffer,
            double startSec,
            double durationSec,
            double startCutoffHz,
            double endCutoffHz,
            double amplitude,
            ref uint seed)
        {
            int start = Mathf.Max(0, Mathf.RoundToInt((float)(startSec * SampleRate)));
            int len = Mathf.Max(1, Mathf.RoundToInt((float)(durationSec * SampleRate)));
            int end = Math.Min(buffer.Length, start + len);
            double lp1 = 0.0;
            double lp2 = 0.0;
            double hp = 0.0;
            double hpAlpha = LowPassAlpha(260.0);

            for (int i = start; i < end; i++)
            {
                double u = (i - start) / (double)Math.Max(1, len - 1);
                double cutoff = startCutoffHz + (endCutoffHz - startCutoffHz) * u;
                double lpAlpha = LowPassAlpha(cutoff);
                double white = NextWhite(ref seed);
                lp1 += lpAlpha * (white - lp1);
                lp2 += lpAlpha * (lp1 - lp2);
                hp += hpAlpha * (lp2 - hp);
                double band = lp2 - hp;

                // Soft Hann window (zero clicks)
                double env = Math.Sin(Math.PI * u);
                env *= env;
                buffer[i] += band * env * amplitude;
            }
        }

        private static void ApplyMasterPolish(double[] buffer, double lowPassHz, double targetPeak)
        {
            if (buffer == null || buffer.Length == 0) return;

            // 1. Remove DC offset
            double sum = 0.0;
            for (int i = 0; i < buffer.Length; i++) sum += buffer[i];
            double mean = sum / buffer.Length;
            for (int i = 0; i < buffer.Length; i++) buffer[i] -= mean;

            // 2. Warm 1-pole low-pass filter to keep highs silky on mobile speakers
            double alpha = LowPassAlpha(lowPassHz);
            double state = 0.0;
            for (int i = 0; i < buffer.Length; i++)
            {
                state += alpha * (buffer[i] - state);
                buffer[i] = state;
            }

            // 3. Measure peak & normalize cleanly with soft-knee tanh safety ceiling
            double peak = 0.0;
            for (int i = 0; i < buffer.Length; i++)
            {
                double abs = Math.Abs(buffer[i]);
                if (abs > peak) peak = abs;
            }
            if (peak > 1e-6)
            {
                double gain = targetPeak / peak;
                for (int i = 0; i < buffer.Length; i++)
                {
                    double scaled = buffer[i] * gain;
                    buffer[i] = Math.Tanh(scaled * 1.15) / Math.Tanh(1.15);
                }
            }

            // 4. Safety edge fades (2 ms fade-in, 8 ms fade-out) for guaranteed zero pops
            int fadeIn = Math.Min(buffer.Length / 4, Mathf.RoundToInt(SampleRate * 0.002f));
            for (int i = 0; i < fadeIn; i++)
            {
                double u = i / (double)Math.Max(1, fadeIn);
                buffer[i] *= 0.5 - 0.5 * Math.Cos(Math.PI * u);
            }
            int fadeOut = Math.Min(buffer.Length / 3, Mathf.RoundToInt(SampleRate * 0.008f));
            for (int i = 0; i < fadeOut; i++)
            {
                int idx = buffer.Length - 1 - i;
                double u = i / (double)Math.Max(1, fadeOut);
                buffer[idx] *= 0.5 - 0.5 * Math.Cos(Math.PI * u);
            }
        }

        private static byte[] EncodePcm16MonoWav(double[] samples, int sampleRate)
        {
            int dataBytes = samples.Length * 2;
            using (MemoryStream stream = new MemoryStream(44 + dataBytes))
            using (BinaryWriter writer = new BinaryWriter(stream))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataBytes);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);               // PCM
                writer.Write((short)1);               // Mono
                writer.Write(sampleRate);
                writer.Write(sampleRate * 2);         // Byte rate
                writer.Write((short)2);               // Block align
                writer.Write((short)16);              // Bits per sample
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    double clamped = Math.Max(-0.98, Math.Min(0.98, samples[i]));
                    short pcm = (short)Math.Round(clamped * short.MaxValue);
                    writer.Write(pcm);
                }
                writer.Flush();
                return stream.ToArray();
            }
        }

        private static double LowPassAlpha(double cutoffHz)
        {
            double clamped = Math.Max(40.0, Math.Min(SampleRate * 0.45, cutoffHz));
            double dt = 1.0 / SampleRate;
            double rc = 1.0 / (2.0 * Math.PI * clamped);
            return dt / (rc + dt);
        }

        private static double NextWhite(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return ((state >> 8) / 16777215.0) * 2.0 - 1.0;
        }
    }
}
