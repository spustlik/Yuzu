using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.ElevenLabs
{
    public class WssMessageBase
    {
        public string message_type { get; set; }
    }
    public class WssInputAudioChunk : WssMessageBase
    {
        public const string type = "input_audio_chunk";
        public new string message_type { get; } = type;
        public string audio_base_64 { get; set; }
        public bool commit { get; set; }//Whether to commit the transcription after this chunk.
        public int sample_rate { get; set; } //Sample rate of the audio in Hz.
        public string? previous_text { get; set; } //Send text context to the model. Can only be sent alongside the first audio chunk.If sent in a subsequent chunk, an error will be returned.

    }

    public class WssEventSessionStarted : WssMessageBase
    {
        public const string type = "session_started";
        [JsonPropertyName("session_id")] public string Session_id { get; set; }            // Required, string; jedinečný identifikátor relace
        [JsonPropertyName("config")] public SessionConfig Config { get; set; }                        // Required, object; konfigurace relace

    }

    public abstract class WssEventTextBase : WssMessageBase
    {
        [JsonPropertyName("text")] public string Text { get; set; }
    }
    public class WssEventPartialTranscript : WssEventTextBase
    {
        public const string type = "partial_transcript";
    }
    public class WssEventCommitedTranscript : WssEventTextBase
    {
        public const string type = "committed_transcript";
    }

    //Zpráva se vrací při povolení parametru include_timestamps.
    public class WssEventCommitedTranscriptWithTimestamps : WssEventTextBase
    {
        public const string type = "committed_transcript_with_timestamps";
        [JsonPropertyName("language_code")] public string Language_code { get; set; }                              // Detekovaný jazyk, pokud je povolen
        [JsonPropertyName("words")] public WordWithTimestamp[] Words { get; set; }

    }

    //Upravená verze potvrzeného přepisu, která se vrací při použití parametru transcript_edit.
    public class WssEventEditedTranscript : WssEventTextBase
    {
        public const string type = "edited_transcript";
        [JsonPropertyName("edited_text")] public string Edited_text { get; set; }              // Upravený text
    }



    //Zpráva se posílá pouze při použití parametru entity_detection.
    public class WssEventCommittedTranscriptEntities : WssEventTextBase
    {
        public const string type = "committed_transcript_entities";
        [JsonPropertyName("entities")] public TranscriptEntity[] Entities { get; set; }
    }
    public class WssEventScribeWarning : WssMessageBase
    {
        public const string type = "warning";
        [JsonPropertyName("warning")] public string Warning { get; set; }        // Text upozornění
    }
    public class WssEventScribeError : WssMessageBase
    {
        //public const string type = "error";
        [JsonPropertyName("error")] public string Error { get; set; }
    }
    public enum ScribeErrorType
    {
        error,
        auth_error,
        quota_exceeded,
        throttled,
        commit_throttled,
        unaccepted_terms,
        rate_limited,
        queue_overflow,
        resource_exhausted,
        session_time_limit_exceeded,
        input_error,
        invalid_request,
        chunk_size_exceeded,
        insufficient_audio_activity,
        transcriber_error,
    }
    public class SessionConfig
    {
        [JsonPropertyName("sample_rate")] public int Sample_rate { get; set; }            // Optional; Vzorkovací frekvence zvuku v Hz
        [JsonPropertyName("audio_format")] public SessionAudioFormat Audio_format { get; set; } // Optional; Výchozí hodnota: "pcm_16000"
        [JsonPropertyName("language_code")] public string Language_code { get; set; }           // Optional; Kód jazyka ISO 639-1 nebo ISO 639-3
        [JsonPropertyName("commit_strategy")] public string Commit_strategy { get; set; }           // Optional; Strategie potvrzování přepisu: "manual", "vad"
        [JsonPropertyName("vad_silence_threshold_secs")] public double Vad_silence_threshold_secs { get; set; } // Optional; Hranice ticha v sekundách
        [JsonPropertyName("vad_threshold")] public double Vad_threshold { get; set; }           // Optional; Práh detekce hlasové aktivity
        [JsonPropertyName("min_speech_duration_ms")] public double Min_speech_duration_ms { get; set; }  // Optional; Minimální délka řeči v ms
        [JsonPropertyName("min_silence_duration_ms")] public double Min_silence_duration_ms { get; set; } // Optional; Minimální délka ticha v ms
        [JsonPropertyName("model_id")] public string Model_id { get; set; }                // Optional; ID modelu pro transkripci
        [JsonPropertyName("enable_logging")] public bool Enable_logging { get; set; }         // Optional; false aktivuje Zero Retention Mode
        [JsonPropertyName("include_timestamps")] public bool Include_timestamps { get; set; }     // Optional; Zahrnutí časových značek jednotlivých slov
        [JsonPropertyName("include_language_detection")] public bool Include_language_detection { get; set; } // Optional; Zahrnutí detekce jazyka do přepisu
        [JsonPropertyName("keyterms")] public string[] Keyterms { get; set; }              // Optional; Seznam výrazů, na které je model zaměřen
        [JsonPropertyName("no_verbatim")] public bool No_verbatim { get; set; }             // Optional; Odstranění výplňkových slov a neplynulostí
    }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SessionAudioFormat
    {
        pcm_8000,
        pcm_16000,
        pcm_22050,
        pcm_24000,
        pcm_44100,
        pcm_48000,
        ulaw_8000,
    }
    public class WordWithTimestamp
    {
        [JsonPropertyName("text")] public string Text { get; set; }
        [JsonPropertyName("start")] public double StartTimeSec { get; set; }
        [JsonPropertyName("end")] public double EndTimeSec { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; } //word|spacing
        [JsonPropertyName("speaker_id")] public string? Speaker_id { get; set; }
        [JsonPropertyName("logprob")] public double Logprob { get; set; }//Confidence score for this word.

        [JsonPropertyName("characters")] public string[] Characters { get; set; } // meaned as actors?
    }
    public class TranscriptEntity
    {
        [JsonPropertyName("text")] public string Text { get; set; }
        [JsonPropertyName("type")] public string Type { get; set; } //The type of entity detected (e.g., ‘credit_card’, ‘email_address’, ‘person_name’).
        [JsonPropertyName("start_char")] public int StartIndex { get; set; } //Start character position in the transcript text.
        [JsonPropertyName("end_char")] public int EndIndex { get; set; }

    }
    public class WssInitArgs
    {
        public string model_id { get; set; }
        public string? audio_format { get; set; }
        public string? token { get; set; }
        public string? language_code { get; set; } // ISO 639-1: cs (dvoupísmenný kód, nejpoužívanější,  ISO 639-3: ces(třípísmenný kód)
        public string? secondary_languages { get; set; }
        public string? commit_strategy { get; set; } //Commit strategy for speech segmentation. ‘manual’ requires explicit commits, ‘vad’ automatically segments speech using silence detection, ‘turn_prediction’ additionally commits as soon as the model predicts the speaker has finished their turn(only for models that predict turns, where it is the default).{get;set;} //manual,vad,turn_prediction, 
        public double? vad_threshold { get; set; } //VAD sensitivity threshold for detecting speech activity.Lower values are more sensitive to speech.
        public double? vad_silence_threshold_secs { get; set; } // Duration of silence in seconds required to trigger a commit when VAD commit strategy is enabled.Longer values result in fewer commits but longer segments.
        public double? min_speech_duration_ms { get; set; } //Minimum duration of speech in milliseconds required to be considered valid speech by VAD.
        public double? min_silence_duration_ms { get; set; } //Minimum duration of silence in milliseconds required to be considered a speech break by VAD.
        public bool? include_timestamps { get; set; } // Defaults to false Enable word/character-level timestamps in a delayed committed_transcript_with_timestamps message. When enabled, you’ll receive an additional message with timestamps after each commit. Default: false.
        public bool? include_language_detection { get; set; } //Defaults to false Enable language detection in a delayed committed_transcript_with_timestamps message. When enabled, you’ll receive an additional message with detected language_code after each commit.Default: false.
        public string? keyterms { get; set; } //List of keyterms to bias the model towards.Maximum 50 keyterms.Adds a 20% premium to the base transcription cost.
        public bool? no_verbatim { get; set; } // Defaults to false If true, removes filler words, false starts and disfluencies from the transcript.
        public string? entity_detection { get; set; } //Detect entities on committed transcripts.Can be ‘all’, a single entity type or category, or a list of types/categories (‘pii’, ‘phi’, ‘pci’, ‘other’, ‘offensive_language’). When enabled, detected entities are delivered in a separate ‘committed_transcript_entities’ event with their text, type, and character positions.
        public string? transcript_edit { get; set; } // Natural - language instruction applied to each committed transcript(max 2000 characters). The edited text is delivered in a separate ‘edited_transcript’ event containing the committed text and the edited text.Cannot be combined with entity_detection. Adds a 30% premium to the base transcription cost, billed for at least 10 seconds of audio per committed transcript.
        public bool? filter_background_audio { get; set; } // Defaults to false{get;set;} //Enable background speech filtering to reduce false activations from nearby conversations and ambient noise.When enabled without an explicit vad_threshold, a lower default threshold is applied.Cannot be combined with include_timestamps.
        public int? keepalive_interval_ms { get; set; } // 500-10000 Opt-in keepalive interval in milliseconds (500-10000). While the audio being streamed contains no speech, the server sends a partial_transcript about this often, so clients that enforce a read timeout on incoming frames do not drop the connection during long pauses. The keepalive has empty text (text: ""), or repeats the latest partial text if the current segment is not committed yet. Keepalives are only sent after the transcription models have processed silent audio, so audio must keep streaming. Cadence is rounded to the audio processing granularity (about one second). Disabled by default.
        public bool? enable_logging { get; set; } // Defaults to true When enable_logging is set to false zero retention mode will be used for the request. This will mean history features are unavailable for this request, including request stitching.Zero retention mode may only be used by enterprise customers.
    }
}
