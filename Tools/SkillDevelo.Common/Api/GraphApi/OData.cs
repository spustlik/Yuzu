using System.ComponentModel;
using System.Reflection;
using System.Text.Json.Serialization;

namespace SkillDevelo.Common.Api.GraphApi.OData
{
    //missing, copy from Json
    //[Description("@odata.type: microsoft.graph.user")]
    public class UserData : EntityBase
    {
    }

    public class MailData : EntityBase
    {

    }
    public class GroupData : EntityBase
    {

    }
    public class TeamData : EntityBase
    {

    }
    public class ChatData : EntityBase { }
    public class MessageData : EntityBase { }
    //-----


    public abstract class EntityBase
    {
        [JsonPropertyName("@odata.type")] public string? ODataType { get; set; } //not always sent by MS, possibly not needed
        protected EntityBase()
        {
            var descr = this.GetType().GetCustomAttribute<DescriptionAttribute>();
            if (descr != null && descr.Description.StartsWith("@odata.type"))
            {
                var s = descr.Description.Substring("@odata.type".Length).Trim().TrimStart(':').Trim();
                ODataType = s;
            }
        }
    }
    public class EntityList<TValue> : EntityBase
    {
        [JsonPropertyName("@odata.context")] 
        public string? ODataContext { get; set; } 
        [JsonPropertyName("@odata.count")]
        public int? Count { get; set; } //sometimes null, probably count only in this data, not total
        [JsonPropertyName("@odata.nextLink")]
        public string? NextUrl { get; set; } //if paged

        [JsonPropertyName("value")]
        public required TValue Value { get; set; }
    }



    [Description("@odata.type: microsoft.graph.attendee")]
    public class AttendeeData : EntityBase
    {
        [JsonPropertyName("emailAddress")] public EmailAddressData? EmailAddress { get; set; }
    }
    [Description("@odata.type: microsoft.graph.itemBody")]
    public class ItemBodyData : EntityBase
    {
        [JsonPropertyName("contentType")] public string? ContentType { get; set; }
        [JsonPropertyName("content")] public string? Content { get; set; }
    }
    [Description("@odata.type: microsoft.graph.dateTimeTimeZone")]
    public class DateTimeTimeZoneData : EntityBase
    {
        [JsonPropertyName("dateTime")] public DateTime DateTime { get; set; }
        [JsonPropertyName("timeZone")] public string? TimeZone { get; set; }
    }
    [Description("@odata.type: microsoft.graph.location")]
    public class LocationData : EntityBase
    {
        [JsonPropertyName("displayName")] public string? DisplayName { get; set; }
        [JsonPropertyName("emailAddress")] public string? LocationEmailAddress { get; set; }
        [JsonPropertyName("uri")] public string? LocationUri { get; set; }
        [JsonPropertyName("type")] public string? LocationType { get; set; }
        [JsonPropertyName("uniqueId")] public string? UniqueId { get; set; }
        [JsonPropertyName("uniqueIdType")] public string? UniqueIdType { get; set; }
    }
    [Description("@odata.type: microsoft.graph.onlineMeetingInfo")]
    public class OnlineMeetingInfoData : EntityBase
    {
        [JsonPropertyName("conferenceId")] public string? ConferenceId { get; set; }
        [JsonPropertyName("joinUrl")] public string? JoinUrl { get; set; }
        [JsonPropertyName("quickDial")] public string? QuickDial { get; set; }
        [JsonPropertyName("tollFreeNumber")] public string? TollFreeNumber { get; set; }
        [JsonPropertyName("tollFreeNumbers")] public string? TollFreeNumbers { get; set; }
    }

    [Description("@odata.type: microsoft.graph.recipient")]
    public class RecipientData : EntityBase
    {
        [JsonPropertyName("emailAddress")] public EmailAddressData? EmailAddress { get; set; }
    }

    [Description("@odata.type: microsoft.graph.emailAddress")]
    public class EmailAddressData : EntityBase
    {
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("address")] public string? Address { get; set; }
    }

    [Description("@odata.type: microsoft.graph.patternedRecurrence")]
    public class PatternedRecurrenceData : EntityBase
    {
        [JsonPropertyName("pattern")] public RecurrencePatternData? Pattern { get; set; }
        [JsonPropertyName("range")] public ReccurenceRangeData? Range { get; set; }
    }

    public class RecurrencePatternData : EntityBase
    {
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("interval")] public int Interval { get; set; }
        [JsonPropertyName("month")] public int Month { get; set; }
        [JsonPropertyName("dayOfMonth")] public int DayOfMonth { get; set; }
        [JsonPropertyName("daysOfWeek")] public string[] DaysOfWeek { get; set; } = [];
        [JsonPropertyName("firstDayOfWeek")] public string? FirstDayOfWeek { get; set; }
        [JsonPropertyName("index")] public string? Index { get; set; }
    }

    public class ReccurenceRangeData : EntityBase
    {
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("startDate")] public DateTime StartDate { get; set; }
        [JsonPropertyName("endDate")] public DateTime EndDate { get; set; }
        [JsonPropertyName("recurrenceTimeZone")] public string? RecurrenceTimeZone { get; set; }
        [JsonPropertyName("numberOfOccurrences")] public int NumberOfOccurrences { get; set; }
    }

    [Description("@odata.type: microsoft.graph.responseStatus")]
    public class ResponseStatusData : EntityBase
    {
        [JsonPropertyName("response")] public string? Response { get; set; }
        [JsonPropertyName("time")] public DateTime Time { get; set; }
    }

    [Description("@odata.type: microsoft.graph.attachment")]
    public class AttachmentData : EntityBase
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("contentType")] public string? ContentType { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("size")] public int Size { get; set; }
    }

    [Description("@odata.type: microsoft.graph.event")]
    public class EventData : EntityBase
    {
        [JsonPropertyName("allowNewTimeProposals")] public bool AllowNewTimeProposals { get; set; }
        [JsonPropertyName("attendees")] public AttendeeData[] Attendees { get; set; } = [];
        [JsonPropertyName("body")] public ItemBodyData? Body { get; set; }
        [JsonPropertyName("bodyPreview")] public string? BodyPreview { get; set; }
        [JsonPropertyName("cancelledOccurrences")] public string[] CancelledOccurrences { get; set; } = [];
        [JsonPropertyName("categories")] public string[] Categories { get; set; } = [];
        [JsonPropertyName("changeKey")] public string? ChangeKey { get; set; }
        [JsonPropertyName("createdDateTime")] public DateTime CreatedDateTime { get; set; }
        [JsonPropertyName("end")] public DateTimeTimeZoneData? End { get; set; }
        [JsonPropertyName("hasAttachments")] public bool HasAttachments { get; set; }
        [JsonPropertyName("hideAttendees")] public bool HideAttendees { get; set; }
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("importance")] public string? Importance { get; set; }
        [JsonPropertyName("isAllDay")] public bool IsAllDay { get; set; }
        [JsonPropertyName("isCancelled")] public bool IsCancelled { get; set; }
        [JsonPropertyName("isDraft")] public bool IsDraft { get; set; }
        [JsonPropertyName("isOnlineMeeting")] public bool IsOnlineMeeting { get; set; }
        [JsonPropertyName("isOrganizer")] public bool IsOrganizer { get; set; }
        [JsonPropertyName("isReminderOn")] public bool IsReminderOn { get; set; }
        [JsonPropertyName("lastModifiedDateTime")] public DateTime LastModifiedDateTime { get; set; }
        [JsonPropertyName("location")] public LocationData? Location { get; set; }
        [JsonPropertyName("locations")] public LocationData[] Locations { get; set; } = [];
        [JsonPropertyName("onlineMeeting")] public OnlineMeetingInfoData? OnlineMeeting { get; set; }
        [JsonPropertyName("onlineMeetingProvider")] public string? OnlineMeetingProvider { get; set; }
        [JsonPropertyName("onlineMeetingUrl")] public string? OnlineMeetingUrl { get; set; }
        [JsonPropertyName("organizer")] public RecipientData? Organizer { get; set; }
        [JsonPropertyName("originalEndTimeZone")] public string? OriginalEndTimeZone { get; set; }
        [JsonPropertyName("originalStart")] public DateTime OriginalStart { get; set; }
        [JsonPropertyName("originalStartTimeZone")] public string? OriginalStartTimeZone { get; set; }
        [JsonPropertyName("recurrence")] public PatternedRecurrenceData? Recurrence { get; set; }
        [JsonPropertyName("reminderMinutesBeforeStart")] public int ReminderMinutesBeforeStart { get; set; }
        [JsonPropertyName("responseRequested")] public bool ResponseRequested { get; set; }
        [JsonPropertyName("responseStatus")] public ResponseStatusData? ResponseStatus { get; set; }
        [JsonPropertyName("sensitivity")] public string? Sensitivity { get; set; }
        [JsonPropertyName("seriesMasterId")] public string? SeriesMasterId { get; set; }
        [JsonPropertyName("showAs")] public string? ShowAs { get; set; }
        [JsonPropertyName("start")] public DateTimeTimeZoneData? Start { get; set; }
        [JsonPropertyName("subject")] public string? Subject { get; set; }
        [JsonPropertyName("type")] public string? Type { get; set; }
        [JsonPropertyName("webLink")] public string? WebLink { get; set; }
        [JsonPropertyName("attachments")] public AttachmentData[] Attachments { get; set; } = [];
        [JsonPropertyName("calendar")] public CalendarData? Calendar { get; set; }
        [JsonPropertyName("exceptionOccurrences")] public EventData[] ExceptionOccurrences { get; set; } = [];
        [JsonPropertyName("extensions")] public ExtensionData[] Extensions { get; set; } = [];
        [JsonPropertyName("instances")] public EventData[] Instances { get; set; } = [];
        [JsonPropertyName("singleValueExtendedProperties")] public SingleValueLegacyExtendedProperty[] SingleValueExtendedProperties { get; set; } = [];
        [JsonPropertyName("multiValueExtendedProperties")] public MultiValueLegacyExtendedProperty[] MultiValueExtendedProperties { get; set; } = [];
    }

    [Description("@odata.type: microsoft.graph.singleValueLegacyExtendedProperty")]
    public class SingleValueLegacyExtendedProperty
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("value")] public string? Value { get; set; }
    }
    [Description("@odata.type: microsoft.graph.multiValueLegacyExtendedProperty")]
    public class MultiValueLegacyExtendedProperty
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("value")] public string[] Value { get; set; } = [];
    }

    [Description("@odata.type: microsoft.graph.extension")]
    public class ExtensionData : EntityBase
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("extensionName")] public string? ExtensionName { get; set; }
    }

    [Description("@odata.type: microsoft.graph.calendar")]
    public class CalendarData : EntityBase
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("name")] public string? Name { get; set; }
        [JsonPropertyName("color")] public string? Color { get; set; }
        [JsonPropertyName("changeKey")] public string? ChangeKey { get; set; }
        [JsonPropertyName("canShare")] public bool CanShare { get; set; }
        [JsonPropertyName("canViewPrivateItems")] public bool CanViewPrivateItems { get; set; }
        [JsonPropertyName("canEdit")] public bool CanEdit { get; set; }
        [JsonPropertyName("allowedOnlineMeetingProviders")] public string[] AllowedOnlineMeetingProviders { get; set; } = [];
        [JsonPropertyName("defaultOnlineMeetingProvider")] public string? DefaultOnlineMeetingProvider { get; set; }
        [JsonPropertyName("hexColor")] public string? HexColor { get; set; }
        [JsonPropertyName("isDefaultCalendar")] public bool IsDefaultCalendar { get; set; }
        [JsonPropertyName("isRemovable")] public bool IsRemovable { get; set; }
        [JsonPropertyName("isTallyingResponses")] public bool IsTallyingResponses { get; set; }
        [JsonPropertyName("owner")] public EmailAddressData? Owner { get; set; }
    }
}
