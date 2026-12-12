using Impostor.Api.Innersloth;

namespace Impostor.Api.Net.Messages.S2C
{
    public static class Message17ReportPlayerS2C
    {
        public static void Serialize(IMessageWriter writer, int reportedClientId, ReportReasons reason, ReportOutcome outcome, string playerName)
        {
            writer.StartMessage(MessageFlags.ReportPlayer);
            writer.WritePacked(reportedClientId);
            writer.Write((int)reason);
            writer.Write((byte)outcome);
            writer.Write(playerName);
            writer.EndMessage();
        }

        public static void Deserialize(IMessageReader reader, out int reportedClientId, out ReportReasons reason, out ReportOutcome outcome, out string playerName)
        {
            reportedClientId = reader.ReadPackedInt32();
            reason = (ReportReasons)reader.ReadInt32();
            outcome = (ReportOutcome)reader.ReadByte();
            playerName = reader.ReadString();
        }
    }
}
