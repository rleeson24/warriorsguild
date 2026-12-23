namespace WarriorsGuild.Models
{
    public class ProfileViewModel
    {
        public bool ReadOnly { get; internal set; }
        public string? ProfileId { get; }
        public string? FullName { get; internal set; }
        public string? AvatarSrc { get; internal set; }
        public DateTime? PhotoUploaded { get; internal set; }
        public string? ProofOfCompletionUrl { get; }
        public string? FavoriteVerse { get; internal set; }
        public string? Hobbies { get; internal set; }
        public string? InterestingFact { get; internal set; }
        public string? FavoriteMovie { get; internal set; }

        public ProfileViewModel( Boolean readOnly, string? id )
        {
            ReadOnly = readOnly;
            ProfileId = id;
            ProofOfCompletionUrl = "/api/rankstatus/proofofcompletion";
        }
    }
}
