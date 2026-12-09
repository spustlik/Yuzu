namespace SkillDevelo.Common.PcmAudio
{
    /// <summary>
    /// creates analysis of silence
    /// </summary>
    public class PcmAudioAnalyzer
    {
        public record AudioAnalysis(int Start, TimeSpan StartTime, bool IsSilence, TimeSpan Duration, int Count);

        public IEnumerable<AudioAnalysis> GetAnalysis(PcmAudio16Se pcm)
        {
            var result = new List<AudioAnalysis>();
            for (var i = 0; i < pcm.Audio.Length; i++)
            {
                bool isSilence = PcmAudio16Se.IsSilenceValue(pcm.Audio[i], PcmAudio16Se.DEFAULT_SILENCE_TRESHOLD);
                var last = result.LastOrDefault();
                if (last == null || last.IsSilence != isSilence)
                {
                    last = new AudioAnalysis(i, TimeSpan.FromMilliseconds(pcm.GetMsDuration(i)), isSilence, default, default);
                    result.Add(last);
                }
                //record cannot be changed, must be replaced
                var li = result.IndexOf(last);
                result[li] = new AudioAnalysis(last.Start, last.StartTime, last.IsSilence, TimeSpan.FromMilliseconds(pcm.GetMsDuration(last.Count)), i - last.Start);
            }
            return result;
        }
    }
    public static class AnaylysisExtension
    {
        public static int GetEnd(this PcmAudioAnalyzer.AudioAnalysis analysis)
        {
            return analysis.Start + analysis.Count;
        }
    }
}
