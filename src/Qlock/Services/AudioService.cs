using System.IO;
using System.Media;
using System.Text;
using Qlock.Models;

namespace Qlock.Services;

/// <summary>
/// Generates pleasant chime/alarm tones entirely in memory (no audio files
/// required) and plays them through System.Media.SoundPlayer.
/// </summary>
public class AudioService : IDisposable
{
    private const int SampleRate = 44100;

    private AppSettingsData _settings;
    private SoundPlayer? _loopPlayer;
    private MemoryStream? _loopStream;
    private OneShot? _lastOneShot;

    public AudioService(AppSettingsData settings)
    {
        _settings = settings;
    }

    public void UpdateSettings(AppSettingsData settings)
    {
        _settings = settings;
        Stop();
    }

    /// <summary>Plays a looping alarm melody (stopped explicitly by the UI).</summary>
    public void PlayAlarmLoop()
    {
        if (!_settings.SoundEnabled) return;

        Stop();

        var bytes = BuildAlarmWav();
        _loopStream = new MemoryStream(bytes);
        _loopPlayer = new SoundPlayer(_loopStream);
        _loopPlayer.PlayLooping();
    }

    /// <summary>Plays a short, one-shot notification chime (e.g. timer finished).</summary>
    public void PlayChime()
    {
        if (!_settings.SoundEnabled) return;

        var bytes = BuildChimeWav();
        var stream = new MemoryStream(bytes);
        var player = new SoundPlayer(stream);

        _lastOneShot?.Dispose();
        _lastOneShot = new OneShot(player, stream);
        player.Play();
    }

    public void Stop()
    {
        try
        {
            _loopPlayer?.Stop();
        }
        catch
        {
            // ignore
        }

        _loopPlayer?.Dispose();
        _loopPlayer = null;
        _loopStream?.Dispose();
        _loopStream = null;
    }

    public void Dispose()
    {
        Stop();
        _lastOneShot?.Dispose();
        _lastOneShot = null;
    }

    private byte[] BuildAlarmWav()
    {
        var segments = _settings.SoundTheme?.ToLowerInvariant() switch
        {
            "digital" => new List<(double Freq, double Duration, bool Square)>
            {
                (988, 0.12, true), (0, 0.03, true), (988, 0.12, true),
                (0, 0.03, true), (988, 0.12, true), (0, 0.20, true),
            },
            "classic" => new List<(double, double, bool)>
            {
                (523.25, 0.30, false), (659.25, 0.30, false),
                (783.99, 0.30, false), (1046.50, 0.50, false),
            },
            _ => new List<(double, double, bool)>
            {
                (659.25, 0.16, false), (0, 0.04, false), (783.99, 0.16, false),
                (0, 0.04, false), (987.77, 0.16, false), (0, 0.04, false),
                (1318.51, 0.40, false),
            },
        };

        return Synthesize(segments);
    }

    private byte[] BuildChimeWav()
    {
        var segments = new List<(double Freq, double Duration, bool Square)>
        {
            (880, 0.12, false), (0, 0.03, false), (1174.66, 0.20, false),
        };

        return Synthesize(segments);
    }

    private byte[] Synthesize(List<(double Freq, double Duration, bool Square)> segments)
    {
        double amplitude = Math.Clamp(_settings.Volume, 0, 100) / 100.0 * 0.55;
        var samples = new List<short>();

        foreach (var (freq, duration, square) in segments)
        {
            int count = (int)(SampleRate * duration);

            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double value;

                if (freq <= 0)
                {
                    value = 0;
                }
                else if (square)
                {
                    value = Math.Sin(2 * Math.PI * freq * t) >= 0 ? 1.0 : -1.0;
                }
                else
                {
                    value = Math.Sin(2 * Math.PI * freq * t);
                }

                // Short attack/release envelopes to avoid clicks.
                double attack = Math.Min(1.0, i / (SampleRate * 0.01));
                double release = Math.Min(1.0, (count - i) / (SampleRate * 0.02));
                value *= attack * release * amplitude;

                samples.Add((short)(Math.Clamp(value, -1.0, 1.0) * short.MaxValue));
            }
        }

        return BuildWav(samples);
    }

    private static byte[] BuildWav(List<short> samples)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        int dataSize = samples.Count * 2;

        writer.Write(Encoding.ASCII.GetBytes("RIFF"));
        writer.Write(36 + dataSize);
        writer.Write(Encoding.ASCII.GetBytes("WAVE"));
        writer.Write(Encoding.ASCII.GetBytes("fmt "));
        writer.Write(16);             // chunk size
        writer.Write((short)1);       // PCM format
        writer.Write((short)1);       // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2); // byte rate
        writer.Write((short)2);       // block align
        writer.Write((short)16);      // bits per sample
        writer.Write(Encoding.ASCII.GetBytes("data"));
        writer.Write(dataSize);

        foreach (var sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return stream.ToArray();
    }

    private sealed class OneShot : IDisposable
    {
        private readonly SoundPlayer _player;
        private readonly MemoryStream _stream;

        public OneShot(SoundPlayer player, MemoryStream stream)
        {
            _player = player;
            _stream = stream;
        }

        public void Dispose()
        {
            try
            {
                _player.Stop();
            }
            catch
            {
                // ignore
            }

            _player.Dispose();
            _stream.Dispose();
        }
    }
}
