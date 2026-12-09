using SkillDevelo.Common.Api.GraphApi.OData;

namespace SkillDevelo.Common.Api.GraphApi
{
    public class Paged<TR>
    {
        public EntityList<TR[]> Data { get; }
        public GraphApiClient Client { get; }

        public Paged(GraphApiClient client, EntityList<TR[]> data)
        {
            Client = client;
            Data = data;
        }
    }

}

/*
 * Auth flow   Client Credentials(app-only, no user sign-in)
Token endpoint  login.microsoftonline.com/{tenantId}/oauth2/v2.0/ token
Scope https://graph.microsoft.com/.default
Base URL	https://graph.microsoft.com/v1.0/
Token caching	Cache the token and refresh only when expired — avoid fetching a new token on every call
Production tip	Use IHttpClientFactory instead of new HttpClient() to avoid socket exhaustion
Azure App Registration setup required:

Register an app in

*/

