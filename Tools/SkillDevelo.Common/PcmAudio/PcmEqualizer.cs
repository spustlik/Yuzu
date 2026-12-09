namespace SkillDevelo.Common.PcmAudio
{
    /// <summary>
    /// scales data to max or any scale
    /// </summary>
    public class PcmEqualizer
    {
        public double GetScaleToMax(PcmAudio16Se pcm)
        {
            var min = pcm.Audio.Min();
            var max = pcm.Audio.Max();
            var scale = 1;
            if (min != 0 || max != 0) //div by 0
                scale = short.MaxValue / Math.Max(Math.Abs(min), Math.Abs(max));
            return scale;
        }
        //changes all samples with multiplying by scale
        public PcmAudio16Se GetScaled(PcmAudio16Se pcm, double scale)
        {
            var equalizedAudio = new short[pcm.Audio.Length];
            for (int i = 0; i < pcm.Audio.Length; i++)
            {
                equalizedAudio[i] = (short)(pcm.Audio[i] * scale);
            }
            return new PcmAudio16Se(pcm.SampleRate, equalizedAudio);
        }
    }
}
