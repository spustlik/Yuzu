using SkillDevelo.Common.Api.GraphApi.OData;
using SkillDevelo.Common.Api.GraphApi.Beta;

namespace SkillDevelo.Common.Api.GraphApi
{
    public partial class GraphApiClient 
    {
        public BetaApi BetaServices { get; }
        public class BetaApi
        {
            private GraphApiClient api;

            public BetaApi(GraphApiClient graphApiClient)
            {
                this.api = graphApiClient;
            }
            public async Task<Paged<TeamData>> GetTeams()
            {
                await api.Demand("Team.ReadBasic.All");
                var r = await api.CallGetAsync<OData.EntityList<TeamData[]>>("βteams");
                return r.ToPaged(api);
            }
            public async Task<Paged<ChannelData>> GetChannels(string idTeam, bool all = false)
            {
                await api.Demand("Channel.ReadBasic.All");
                var endpoint = $"βteams/{idTeam}/channels";
                if (all) endpoint = $"βteams/{idTeam}/allChannels";
                var r = await api.CallGetAsync<OData.EntityList<ChannelData[]>>(endpoint);
                return r.ToPaged(api);
            }
            public async Task<ChannelData> GetChannel(string idTeam, string idChannel)
            {
                await api.Demand("Channel.ReadBasic.All");
                var r = await api.CallGetAsync<ChannelData>($"βteams/{idTeam}/channels{idChannel}");
                return r;
            }

            public async Task<Paged<MessageData>> GetChannelMessages(string idTeam, string idChannel)
            {
                await api.Demand("Channel.ReadBasic.All");
                var r = await api.CallGetAsync<OData.EntityList<MessageData[]>>($"βteams/{idTeam}/channels/{idChannel}/messages");
                return r.ToPaged(api);
            }

            public async Task<Paged<MemberData>> GetChatMembers(string idChat)
            {
                await api.Demand("ChatMember.Read.All", "Chat.Read.All");
                var r = await api.CallGetAsync<OData.EntityList<MemberData[]>>($"βchats/{idChat}/members");
                return r.ToPaged(api);
            }

            public async Task<Paged<MessageData>> GetChatMessages(string idChat)
            {
                await api.Demand("Chat.Read.All", "ChatMessage.Read.All");
                var r = await api.CallGetAsync<OData.EntityList<MessageData[]>>($"βchats/{idChat}/messages");
                return r.ToPaged(api);
            }

            /*
            public async Task SaveChatMessage(string idChat, MessageData msg)
            {
                //from Graph API explorer:
                //One of the following permissions is required to run the query. If possible, consent to the least privileged permission.
                // warn: on your behalf
                // ChatMessage.Send - Allows an app to send one-to-one and group chat messages in Microsoft Teams, on your behalf.	
                // Chat.ReadWrite - Allows an app to read and write your 1 on 1 or group chat messages in Microsoft Teams, on your behalf.	
                // Group.ReadWrite.All - Allows the app to create groups and read all group properties and memberships on your behalf. Additionally allows the app to manage your groups and to update group content for groups you are a member of.	

                //Chat.ReadWrite.WhereInstalled not working
                //await api.Demand("ChatMessage.Send"); not working - is delegated !
                await api.PostGraphApiAsync($"βchats/{idChat}/messages", msg);
            }
            */
        }

    }

}
