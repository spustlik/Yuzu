using System.Globalization;

namespace Yuzu.Common.Misc
{
    public record GpsCoords(double latitude, double longitude)
    {
        public (string lat, string lon) ToStrings()
        {
            var lat = latitude.ToString(CultureInfo.InvariantCulture);
            var lon = longitude.ToString(CultureInfo.InvariantCulture);
            return (lat, lon);
        }
        public static GpsCoords FromStrings(string lat, string lon) => new GpsCoords(double.Parse(lat, CultureInfo.InvariantCulture), double.Parse(lon, CultureInfo.InvariantCulture));
    };

}
