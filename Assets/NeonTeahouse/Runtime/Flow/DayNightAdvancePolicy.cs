using NeonTeahouse.Content;

namespace NeonTeahouse.Flow
{
    // The gate belongs to the incoming night; phase and journal guards remain in the flow.
    public static class DayNightAdvancePolicy
    {
        public static bool CanAdvance(
            Day1Content content, Day1Snapshot snapshot, bool hasNextContent)
        {
            return CanAdvance(content, snapshot, hasNextContent, content?.gate);
        }

        public static bool CanAdvance(
            Day1Content content, Day1Snapshot snapshot, bool hasNextContent, GateContent incomingGate)
        {
            return content != null &&
                content.backroom != null &&
                incomingGate != null &&
                snapshot != null &&
                hasNextContent;
        }
    }
}
