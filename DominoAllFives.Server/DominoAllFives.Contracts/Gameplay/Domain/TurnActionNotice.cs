using System.Runtime.Serialization;

namespace DominoAllFives.Contracts.Gameplay
{
    /// <summary>
    /// Reports a draw or pass without disclosing a drawn tile.
    /// </summary>
    [DataContract]
    public sealed class TurnActionNotice
    {
        /// <summary>
        /// Identifies the player associated with this record.
        /// </summary>
        [DataMember]
        public int PlayerId { get; set; }

        /// <summary>
        /// Distinguishes a passed turn from a draw.
        /// </summary>
        [DataMember]
        public bool IsPass { get; set; }

        /// <summary>
        /// Revision used to reconcile updates for the same match.
        /// </summary>
        [DataMember]
        public long Version { get; set; }
    }
}
