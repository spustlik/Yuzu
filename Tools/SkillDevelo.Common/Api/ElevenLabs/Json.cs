using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.ElevenLabs
{
    public class ElevenLabsTtsRequest
    {
        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyName("model_id")]
        public string ModelId { get; set; }

        [JsonPropertyName("previous_request_ids")]
        public string[] PreviousRequestIds { get; set; }

        [JsonPropertyName("language_code")]
        public string LanguageCode { get; set; }

        [JsonPropertyName("apply_text_normalization")]
        public string ApplyTextNormalization { get; set; }

        [JsonPropertyName("voice_settings")]
        public ElevenLabsVoiceSettings VoiceSettings { get; set; }

        [JsonPropertyName("pronunciation_dictionary_locators")]
        public PronunciationDictionaryLocator[] PronunciationDictionaryLocators { get; set; }
    }

    public class ElevenLabsVoiceSettings
    {
        [JsonPropertyName("stability")]
        public double Stability { get; set; }

        [JsonPropertyName("similarity_boost")]
        public double SimilarityBoost { get; set; }

        [JsonPropertyName("style")]
        public double Style { get; set; }

        [JsonPropertyName("use_speaker_boost")]
        public bool UseSpeakerBoost { get; set; }

        [JsonPropertyName("speed")]
        public double Speed { get; set; }
    }

    public class PronunciationDictionaryLocator
    {
        [JsonPropertyName("pronunciation_dictionary_id")]
        public string PronunciationDictionaryId { get; set; }

        // omitted when null so ElevenLabs falls back to the latest dictionary version
        [JsonPropertyName("version_id")]
        public string VersionId { get; set; }
    }

    public class PronunciationDictionaryResponse
    {
        public string Id { get; set; }
        public string VersionId { get; set; }
        public string Name { get; set; }
        public int VersionRulesNum { get; set; }
    }
    public enum SingleUseTokenType
    {
        realtime_scribe,
        batch_scribe,
        tts_websocket
    }

    public class SingleUseTokenResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; }
    }

    public class ResponseError
    {
        public const string INVALID_API_KEY_ERROR = "invalid api key";
        public const string SERVICE_UNAVAILABLE_ERROR = "service_unavailable";

        [JsonPropertyName("elevenlabsError ")]
        public string Error { get; set; }
    }
}
