namespace SkillDevelo.Common.PcmAudio
{
    /*
     * Format: Signed 16-bit PCM
     * Channels: Mono (1 channel)
     * Sample Rate: Configurable (16,000 Hz, 24,000 Hz, 32,000 Hz, or 48,000 Hz)
     * Chunk Duration: 100ms
     * Endianness: Little-endian (standard for x86/ARM systems)
    */
    public class PcmAudio16Se
    {
        public int SampleRate { get; set; } //probably in bytes
        public short[] Audio { get; private set; } //short-Int16, signed 2byte 
        public static double SampleToMs(long index, int sampleRate, int sampleSize = sizeof(short)) => (1000.0 * index / sampleSize) / sampleRate;
        public static double MsToSample(double ms, int sampleRate, int sampleSize = sizeof(short)) => (sampleSize * sampleRate * ms / 1000.0);
        public double GetMsDuration(long index) => SampleToMs(index, SampleRate);
        public long GetIndexFromMs(long ms) => (long)MsToSample(ms, SampleRate);
        public double DurationMs => GetMsDuration(Audio.Length);
        public static int DEFAULT_SILENCE_TRESHOLD = 4;
        public bool IsSilence(int? treshold = null)
        {
            if (treshold == null)
                treshold = DEFAULT_SILENCE_TRESHOLD;
            return Audio.All(v => IsSilenceValue(v, treshold.GetValueOrDefault()));
        }

        public static bool IsSilenceValue(short v, int treshold) => Math.Abs(v) <= treshold;
        public PcmAudio16Se(int sampleRate, short[] audio)
        {
            SampleRate = sampleRate;
            Audio = audio;
        }
        public static PcmAudio16Se FromBytes(int sampleRate, byte[] data)
        {
            if (data.Length % 2 != 0)
                throw new ArgumentException("Audio PCM16 Data length must be multiplier of 2");
            var result = new short[data.Length / 2];
            for (int i = 0; i < result.Length; i++)
            {
                short w = BitConverter.ToInt16(data, i * 2);
                result[i] = w;
            }
            return new PcmAudio16Se(sampleRate, result);
        }
        public static PcmAudio16Se Empty(int sampleRate, double durationMs)
        {
            var length = (int)MsToSample(durationMs, sampleRate);
            var audio = new short[length];
            return new PcmAudio16Se(sampleRate, audio);
        }
        public byte[] ToBytes()
        {
            var copy = Audio;
            var result = new byte[copy.Length * 2];
            for (int i = 0; i < copy.Length; i++)
            {
                var bytes = BitConverter.GetBytes(copy[i]);
                result[i * 2] = bytes[0];
                result[i * 2 + 1] = bytes[1];
            }
            return result;
        }
        public void Append(PcmAudio16Se another)
        {
            if (SampleRate != another.SampleRate)
                throw new InvalidOperationException("Cannot add audio with different sample rate");
            var audio = new short[Audio.Length + another.Audio.Length];
            Array.Copy(Audio, audio, Audio.Length);
            Array.Copy(another.Audio, 0, audio, Audio.Length, another.Audio.Length);
            Audio = audio;
        }

        public IEnumerable<short[]> GetChunks(int chunkSize)
        {
            for (int i = 0; i < Audio.Length / chunkSize; i++)
            {
                var chunkData = Audio.Skip(i * chunkSize).Take(chunkSize).ToArray();
                yield return chunkData;
            }
        }
        public (short min, short max)[] GetChunksMinMax(int chunkSize)
        {
            var values = new List<(short min, short max)>();
            foreach (var chunk in GetChunks(chunkSize))
            {
                var ag = chunk.Aggregate(
                    (min: short.MaxValue, max: short.MinValue),
                    (ac, value) => (min: Math.Min(ac.min, value), max: Math.Max(ac.max, value)));
                values.Add(ag);
            }
            return values.ToArray();
        }

        public PcmAudio16Se GetRange(int start, int end)
        {
            var audio = Audio.Skip(start).Take(end-start).ToArray();
            return new PcmAudio16Se(SampleRate, audio);
        }

    }
}
