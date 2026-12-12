using Impostor.Api.Innersloth;

namespace Impostor.Api.Net.Messages.C2S
{
    public static class Message17ReportPlayerC2S
    {
        public const byte NoneReasonByte = 0xFF;

        public static void Serialize(IMessageWriter writer, int gameCode, int reportedClientId, ReportReasons reason)
        {
            writer.StartMessage(MessageFlags.ReportPlayer);
            writer.Write(gameCode);
            writer.WritePacked(reportedClientId);
            writer.Write((byte)reason);
            writer.EndMessage();
        }

        public static void Deserialize(IMessageReader reader, out int gameCode, out int reportedClientId, out ReportReasons reason)
        {
            gameCode = reader.ReadInt32();
            reportedClientId = reader.ReadPackedInt32();

            var rawReason = reader.ReadByte();
            reason = rawReason == NoneReasonByte ? ReportReasons.None : (ReportReasons)rawReason;
        }
    }
}
