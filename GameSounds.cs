using System.Media;
using System.IO;
using System.Text;

namespace ArchersAdventure;

internal enum GameSound { Bow, Pickup, Bat, Sword, Spell }

internal static class GameSounds
{
    private static readonly SoundPlayer Bow = Create(GameSound.Bow);
    private static readonly SoundPlayer Pickup = Create(GameSound.Pickup);
    private static readonly SoundPlayer Bat = Create(GameSound.Bat);
    private static readonly SoundPlayer Sword = Create(GameSound.Sword);
    private static readonly SoundPlayer Spell = Create(GameSound.Spell);

    public static void Play(GameSound sound) =>
        (sound switch
        {
            GameSound.Bow => Bow,
            GameSound.Pickup => Pickup,
            GameSound.Bat => Bat,
            GameSound.Sword => Sword,
            GameSound.Spell => Spell,
            _ => throw new ArgumentOutOfRangeException(nameof(sound))
        }).Play();

    private static SoundPlayer Create(GameSound sound)
    {
        const int rate = 22050;
        const double duration = 0.18;
        var samples = (int)(rate * duration);
        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            var random = new Random(7);
            var phase = 0.0;
            for (var i = 0; i < samples; i++)
            {
                var time = i / (double)rate;
                var frequency = sound switch
                {
                    GameSound.Bow => 210.0,
                    GameSound.Pickup => 550 + time * 1500,
                    GameSound.Sword => 700 - time * 2800,
                    GameSound.Spell => 330 + time * 2200,
                    _ => 1100 - time * 2400
                };
                phase += Math.Tau * frequency / rate;
                var envelope = Math.Min(1, time * 100) * Math.Exp(-time * (sound == GameSound.Bow ? 25 : 10));
                var tone = Math.Sin(phase);
                if (sound is GameSound.Bow or GameSound.Sword)
                {
                    tone = 0.65 * tone + 0.35 * (random.NextDouble() * 2 - 1);
                }

                writer.Write((short)(tone * envelope * short.MaxValue * 0.35));
            }
        }

        stream.Position = 0;
        var player = new SoundPlayer(stream);
        player.Load();
        return player;
    }
}
