using SkillDevelo.Common.Api.GraphApi.OData;

namespace SkillDevelo.Common.Api.GraphApi
{
    public static class GraphApiExtensions
    {
        public static Paged<TR> ToPaged<TR>(this EntityList<TR[]> list, GraphApiClient client)
        {
            return new Paged<TR>(client, list);
        }
        public static async Task<Paged<TR>?> GetNextAsync<TR>(this Paged<TR> paged)
        {
            var list = await paged.Client.GetNextOData(paged.Data);
            return list?.ToPaged(paged.Client);
        }
        public static async Task<TR[]> GetAllData<TR>(this Task<Paged<TR>> pagedTask)
        {
            var all = new List<TR>();
            var r = await pagedTask;
            while (r != null && r.Data != null)
            {
                all.AddRange(r.Data.Value);
                var x = await r.Client.GetNextOData(r.Data);
                r = x?.ToPaged(r.Client);
            }
            return all.ToArray();
        }

        public static async Task<TR[]> GetAllData<TR>(this Task<EntityList<TR[]>> data, GraphApiClient client)
        {
            var all = new List<TR>();
            var r = await data;
            while (r != null)
            {
                all.AddRange(r.Value);
                r = await client.GetNextOData(r);
            }
            return all.ToArray();
        }

        private static string RESPONSE = "response";
        private static string RESPONSECONTENT = "responseContent";
        public static async Task AddErrorAsync(this HttpRequestException ex, HttpResponseMessage response)
        {
            ex.Data[RESPONSE] = response;
            if (response.Content.Headers.ContentLength > 0)
            {
                var content = await response.Content.ReadAsStringAsync();
                ex.Data[RESPONSECONTENT] = content;
            }
        }

        public static (HttpResponseMessage response, string? content) GetErrorDetail(this HttpRequestException ex)
        {
            return (
                response: (HttpResponseMessage)ex.Data[RESPONSE]!,
                content: (string)ex.Data[RESPONSECONTENT]!
                );
        }
    }

}
