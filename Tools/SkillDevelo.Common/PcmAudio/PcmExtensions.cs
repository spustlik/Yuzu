namespace SkillDevelo.Common.PcmAudio
{
    public static class PcmExtensions
    {
        /// <summary>
        /// returns audio data multiplied by scale 
        /// if scale is null, it is computed from min and max value
        /// </summary>
        /// <returns></returns>
        public static PcmAudio16Se GetEqualized(this PcmAudio16Se pcm, double scale = 0)
        {
            var e = new PcmEqualizer();
            if (scale == 0)
                scale = e.GetScaleToMax(pcm);
            return e.GetScaled(pcm, scale);
        }
        public static PcmAudio16Se Resample(this PcmAudio16Se pcm, int newSampleRate, bool useAverage = false)
        {
            var r = new PcmResampler() { UseAverageOfSamples = useAverage };
            return r.Resample(pcm, newSampleRate);
        }
        public static IEnumerable<PcmAudioAnalyzer.AudioAnalysis> Analyze(this PcmAudio16Se pcm)
        {
            var a = new PcmAudioAnalyzer();
            return a.GetAnalysis(pcm);
        }
    }
}
