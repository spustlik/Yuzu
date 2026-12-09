using SkillDevelo.Common.Api.GraphApi.OData;

namespace SkillDevelo.Common.Api.GraphApi
{
    public partial class GraphApiClient
    {
        public ServicesApi Services { get; }

        public class ServicesApi
        {
            private GraphApiClient api;

            public ServicesApi(GraphApiClient graphApiClient)
            {
                this.api = graphApiClient;
            }
            public async Task<Paged<UserData>> GetUsers()
            {
                await api.Demand("User.Read.All");
                var r = await api.CallGetAsync<OData.EntityList<UserData[]>>("users");
                return r.ToPaged(api);
            }

            private static string GetUserUrl(string idOrPrincipalName, string? suffix = null)
            {
                var url = $"users/{idOrPrincipalName}";
                if (idOrPrincipalName == "me")
                    url = $"me";
                if (!String.IsNullOrEmpty(suffix))
                    url = $"{url}/{suffix}";
                return url;
            }

            public async Task<UserData> GetUser(string idOrPrincipalName)
            {
                await api.Demand("User.Read.All");
                var url = GetUserUrl(idOrPrincipalName);
                var r = await api.CallGetAsync<UserData>(url);
                return r;
            }

            public async Task<Paged<MailData>> GetEmails(string idOrPrincipalName)
            {
                await api.Demand("Mail.Read");
                string url = GetUserUrl(idOrPrincipalName, "messages");
                var r = await api.CallGetAsync<OData.EntityList<MailData[]>>(url);
                return r.ToPaged(api);
            }

            public async Task<Paged<EventData>> GetEvents(string idOrPrincipalName, string? calendarId = null)
            {
                await api.Demand("Calendars.Read");
                var url = GetUserUrl(idOrPrincipalName, "events");
                if (!String.IsNullOrEmpty(calendarId))
                    url = GetUserUrl(idOrPrincipalName, $"calendars/{calendarId}/events");
                var r = await api.CallGetAsync<OData.EntityList<EventData[]>>(url);
                return r.ToPaged(api);
            }
            public async Task<Paged<CalendarData>> GetCalendars(string idOrPrincipalName)
            {
                await api.Demand("Calendars.Read");
                var url = GetUserUrl(idOrPrincipalName, "calendars");
                var r = await api.CallGetAsync<OData.EntityList<CalendarData[]>>(url);
                return r.ToPaged(api);
            }
            public async Task<Paged<EventData>> GetCalendarView(string idOrPrincipalName, DateTime start, DateTime end)
            {
                await api.Demand("Calendars.Read");
                var s = DateTimeToIso8601(start);
                var e = DateTimeToIso8601(end);
                var url = GetUserUrl(idOrPrincipalName, $"calendarView?startDateTime={s}&endDateTime={e}");
                var r = await api.CallGetAsync<OData.EntityList<EventData[]>>(url);
                return r.ToPaged(api);
            }

            public async Task<Paged<GroupData>> GetGroups()
            {
                await api.Demand("Group.Read.All");
                var r = await api.CallGetAsync<OData.EntityList<GroupData[]>>("groups");
                return r.ToPaged(api);
            }

            public async Task<Paged<TeamData>> GetTeams(string idOrPrincipalName)
            {
                await api.Demand("Team.ReadBasic.All");
                var url = GetUserUrl(idOrPrincipalName, "joinedTeams");
                var r = await api.CallGetAsync<OData.EntityList<TeamData[]>>(url);
                return r.ToPaged(api);
            }
            public async Task<ChatData> GetChat(string idOrPrincipalName, string idChat)
            {
                await api.Demand("Chat.Read.All");
                var url = GetUserUrl(idOrPrincipalName, $"chats/{idChat}");
                var r = await api.CallGetAsync<ChatData>(url);
                return r;
            }
            public async Task<Paged<ChatData>> GetChats(string idOrPrincipalName)
            {
                await api.Demand("Chat.Read.All");
                var url = GetUserUrl(idOrPrincipalName, "chats");
                var r = await api.CallGetAsync<OData.EntityList<ChatData[]>>(url);
                return r.ToPaged(api);
            }

            public async Task<Paged<MessageData>> GetChatMessages(string idOrPrincipalName, string chatId)
            {
                await api.Demand("Chat.Read.All"); //??
                var url = GetUserUrl(idOrPrincipalName, $"chats/{chatId}/messages");
                var r = await api.CallGetAsync<OData.EntityList<MessageData[]>>(url);
                return r.ToPaged(api);
            }

        }
    }
}
