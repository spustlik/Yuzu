using System.Text.Json;
using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api
{
    /// <summary>
    /// DT wrap for json dates
    /// this is used because of explicit UTC handling
    /// usage: 
    /// o.myProp = Iso8601DateTime.FromLocal(new DateTime(...))
    /// var x = o.myProp.Local;
    /// </summary>
    [JsonConverter(typeof(Iso8601DateTimeConverter))]
    public sealed class Iso8601DateTime
    {
        private DateTime _utcDate;
        public static Iso8601DateTime FromJson(string jsonString)
        {
            //parse yyyy-MM-ddTHH:mm:ssZ, but kind is Local!
            if (!DateTime.TryParse(jsonString, out var dt))
                throw new ArgumentException($"Invalid Iso8601 datetime '{jsonString}'");
            return new Iso8601DateTime() { _utcDate = dt.ToUniversalTime() };
        }
        public static Iso8601DateTime FromLocal(DateTime localDate)
        {
            if (localDate.Kind != DateTimeKind.Local && localDate.Kind != DateTimeKind.Unspecified)
                throw new ArgumentException($"Date argument must be of Local or Unspecified Kind");
            var dt = localDate.ToUniversalTime();
            return new Iso8601DateTime() { _utcDate = dt };
        }
        public static Iso8601DateTime FromUtc(DateTime utcDate)
        {
            if (utcDate.Kind != DateTimeKind.Utc && utcDate.Kind != DateTimeKind.Unspecified)
                throw new ArgumentException($"Date argument must be of Utc or Unspecified Kind");
            var dt = utcDate.ToUniversalTime();
            return new Iso8601DateTime() { _utcDate = dt };
        }
        public string ToJson() => _utcDate.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ssZ");
        public DateTime Local => _utcDate.ToLocalTime();
        public DateTime Utc => _utcDate;
        public override string ToString() => _utcDate.ToString("R");
    }

    public sealed class Iso8601DateTimeConverter : JsonConverter<Iso8601DateTime>
    {
        public override Iso8601DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return Iso8601DateTime.FromJson(reader.GetString());
        }

        public override void Write(Utf8JsonWriter writer, Iso8601DateTime value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToJson());
        }
    }
}
