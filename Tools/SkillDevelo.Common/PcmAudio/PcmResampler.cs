namespace SkillDevelo.Common.PcmAudio
{
    /// <summary>
    /// resamples pcm data to new sampleRate
    /// </summary>
    public class PcmResampler
    {
        public bool UseAverageOfSamples { get; set; }
        public PcmAudio16Se Resample(PcmAudio16Se pcm, int newSampleRate)
        {
            var newSamples = PcmAudio16Se.MsToSample(pcm.DurationMs, newSampleRate);
            newSamples = Math.Floor(newSamples);
            var newAudio = new short[(long)newSamples];
            if (newSampleRate == pcm.SampleRate)
            {
                Array.Copy(pcm.Audio, newAudio, newAudio.Length);
            }
            else
            {
                var sampleResampler = GetSampleResampler(pcm, newSampleRate);
                //44Khz -> 22Khz
                // 1,2,3,4,5,6,7,8,9,10 -> 1, 4, 7, 10
                //22Khz -> 44KHz
                // 1,2,3,4,5,6,7,8,9,10 -> 1, 1.5, 2, 2.5, 3
                for (int i = 0; i < newAudio.Length; i++)
                {
                    newAudio[i] = sampleResampler(i);
                }
            }
            return new PcmAudio16Se(newSampleRate, newAudio);
        }

        private Func<int, short> GetSampleResampler(PcmAudio16Se pcm, int newSampleRate)
        {
            if (!UseAverageOfSamples || pcm.SampleRate > newSampleRate) //avg not works
            {
                return (newIndex) =>
                {
                    var newTimeMs = PcmAudio16Se.SampleToMs(newIndex, newSampleRate);
                    var oldIndex = (int)PcmAudio16Se.MsToSample(newTimeMs, pcm.SampleRate);
                    return pcm.Audio[oldIndex];
                };
            }
            else
            {
                return (newIndex) =>
                {
                    var newStartMs = PcmAudio16Se.SampleToMs(newIndex, newSampleRate);
                    var oldStart = (int)PcmAudio16Se.MsToSample(newStartMs, pcm.SampleRate);
                    var newEndMs = PcmAudio16Se.SampleToMs(newIndex + 1, newSampleRate);
                    var oldEnd = (int)Math.Floor(PcmAudio16Se.MsToSample(newEndMs, pcm.SampleRate));
                    if (oldEnd == oldStart)
                        return pcm.Audio[oldStart];
                    var values = pcm.Audio.Skip(oldStart).Take(oldEnd - oldStart + 1).ToArray();
                    var avg = values.Average(a => a);
                    return (short)avg;
                };
            }
        }
    }
}
