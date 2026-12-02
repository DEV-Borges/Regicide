using Plugin.Maui.Audio;

namespace Regicide.Services;

public enum SoundEffect
{
    CardSelect,
    Attack,
    ClubsCritical,
    Shield,
    EnemyCounterAttack,
    EnemyDefeated,
    ExactKill,
    Jester,
    Victory,
    Defeat,
    InvalidMove
}

public class SoundService
{
    private const string PrefKey = "kingskiller_sound_enabled";
    private const int SampleRate = 22050;

    private readonly Dictionary<SoundEffect, byte[]> _clips = [];
    private readonly HashSet<IAudioPlayer> _activePlayers = [];
    private readonly object _lock = new();

    public bool IsEnabled
    {
        get => Preferences.Default.Get(PrefKey, true);
        set => Preferences.Default.Set(PrefKey, value);
    }

    public SoundService()
    {
        _clips[SoundEffect.CardSelect] = BuildSequence([(720, 45, 0.25, Wave.Sine)]);
        _clips[SoundEffect.Attack] = BuildSequence([
            (320, 65, 0.45, Wave.Triangle),
            (190, 95, 0.50, Wave.NoiseHit)
        ]);
        _clips[SoundEffect.ClubsCritical] = BuildSequence([
            (440, 55, 0.45, Wave.Square),
            (260, 75, 0.55, Wave.NoiseHit),
            (160, 120, 0.55, Wave.NoiseHit)
        ]);
        _clips[SoundEffect.Shield] = BuildSequence([
            (587, 80, 0.35, Wave.Triangle),
            (880, 140, 0.35, Wave.Sine)
        ]);
        _clips[SoundEffect.EnemyCounterAttack] = BuildSequence([
            (150, 90, 0.55, Wave.Square),
            (95, 160, 0.55, Wave.NoiseHit)
        ]);
        _clips[SoundEffect.EnemyDefeated] = BuildSequence([
            (523, 85, 0.40, Wave.Triangle),
            (659, 85, 0.40, Wave.Triangle),
            (784, 180, 0.45, Wave.Sine)
        ]);
        _clips[SoundEffect.ExactKill] = BuildSequence([
            (523, 75, 0.40, Wave.Sine),
            (659, 75, 0.40, Wave.Sine),
            (784, 75, 0.42, Wave.Sine),
            (1046, 240, 0.48, Wave.Sine)
        ]);
        _clips[SoundEffect.Jester] = BuildSequence([
            (659, 70, 0.38, Wave.Triangle),
            (784, 70, 0.38, Wave.Triangle),
            (698, 70, 0.38, Wave.Triangle),
            (988, 170, 0.42, Wave.Sine)
        ]);
        _clips[SoundEffect.Victory] = BuildSequence([
            (523, 100, 0.42, Wave.Triangle),
            (659, 100, 0.42, Wave.Triangle),
            (784, 100, 0.45, Wave.Triangle),
            (1046, 320, 0.50, Wave.Sine)
        ]);
        _clips[SoundEffect.Defeat] = BuildSequence([
            (392, 150, 0.42, Wave.Triangle),
            (349, 150, 0.42, Wave.Triangle),
            (311, 160, 0.42, Wave.Triangle),
            (261, 320, 0.45, Wave.Sine)
        ]);
        _clips[SoundEffect.InvalidMove] = BuildSequence([
            (180, 75, 0.38, Wave.Square),
            (140, 110, 0.38, Wave.Square)
        ]);
    }

    public void Play(SoundEffect effect)
    {
        if (!IsEnabled || !_clips.TryGetValue(effect, out var wavBytes))
            return;

        try
        {
            var stream = new MemoryStream(wavBytes, writable: false);
            var player = AudioManager.Current.CreatePlayer(stream);
            player.Volume = 0.65;

            lock (_lock)
                _activePlayers.Add(player);

            player.PlaybackEnded += (_, _) =>
            {
                lock (_lock)
                    _activePlayers.Remove(player);

                player.Dispose();
                stream.Dispose();
            };

            player.Play();
        } catch
        {
            // Evita falhas caso o dispositivo esteja sem saída de áudio ativa
        }
    }

    private enum Wave
    { Sine, Square, Triangle, NoiseHit }

    private static byte[] BuildSequence((double Freq, int Ms, double Vol, Wave Wave)[] notes)
    {
        var samples = new List<short>();
        var rng = new Random(42);

        foreach (var (freq, ms, vol, wave) in notes)
        {
            int count = SampleRate * ms / 1000;
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / SampleRate;
                double progress = (double)i / count;
                // Envelope suave de ataque e decaimento para evitar estalos
                double env = Math.Min(1.0, i / 120.0) * (1.0 - progress * 0.85);

                double raw = wave switch
                {
                    Wave.Sine => Math.Sin(2 * Math.PI * freq * t),
                    Wave.Square => Math.Sin(2 * Math.PI * freq * t) >= 0 ? 0.8 : -0.8,
                    Wave.Triangle => 2.0 / Math.PI * Math.Asin(Math.Sin(2 * Math.PI * freq * t)),
                    Wave.NoiseHit => (Math.Sin(2 * Math.PI * freq * t) * 0.55) + ((rng.NextDouble() * 2 - 1) * 0.45),
                    _ => 0
                };

                short sample = (short)Math.Clamp(raw * vol * env * short.MaxValue, short.MinValue, short.MaxValue);
                samples.Add(sample);
            }
        }

        return EncodeWav(samples);
    }

    private static byte[] EncodeWav(List<short> samples)
    {
        int dataSize = samples.Count * 2;
        using var ms = new MemoryStream(44 + dataSize);
        using var bw = new BinaryWriter(ms);

        bw.Write("RIFF"u8);
        bw.Write(36 + dataSize);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);               // PCM chunk size
        bw.Write((short)1);         // PCM format
        bw.Write((short)1);         // Mono
        bw.Write(SampleRate);
        bw.Write(SampleRate * 2);   // Byte rate
        bw.Write((short)2);         // Block align
        bw.Write((short)16);        // Bits per sample
        bw.Write("data"u8);
        bw.Write(dataSize);

        foreach (short s in samples)
            bw.Write(s);

        return ms.ToArray();
    }
}