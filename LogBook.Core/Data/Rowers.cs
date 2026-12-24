namespace LogBook.Core.Data
{
    using LogBook.Core.Enums;
    using System;
    using System.Collections.Generic;

    public partial class Rowers
    {
        public Rowers()
        {
            TripParticipants = new HashSet<TripParticipants>();
            Permissions = new HashSet<Permissions>();
            Boats = new HashSet<Boats>();
        }

        public long MemberNumber { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
        public DateTime UpdatedAt { get; set; }
        public DateTime CreatedAt { get; set; }
        public MedlemsStatus MemberStatus { get; set; }
        public DateTime? BirthDate { get; set; }
        public PrivatlivsNiveau PrivacyLevel { get; set; }
        public int EmailOptInLevel { get; set; }
        public string? Comment { get; set; }
        public string? EppLicenseNumber { get; set; }

        /// <summary>Name of the import source that created or last updated the row (e.g. "Conventus"); null for members created by hand.</summary>
        public string? ExternalSource { get; set; }

        /// <summary>The source system's own id for the member. Only ever written by the import.</summary>
        public string? ExternalId { get; set; }

        // Login columns (Docs/Concepts/Authorization.md, section 7). Never touched by the member import.

        /// <summary>PBKDF2 hash from PasswordHasher; replaces the plaintext Password. Null = cannot log in with the Local provider.</summary>
        public string? PasswordHash { get; set; }

        /// <summary>When the hash was last set. Invalidates admin cookies and reset tokens issued before it.</summary>
        public DateTime? PasswordSetAt { get; set; }

        /// <summary>"{issuer}|{sub}" from the OIDC identity provider, bound on the first SSO login.</summary>
        public string? ExternalLoginId { get; set; }

        /// <summary>Consecutive failed Local logins; reset on success.</summary>
        public int FailedLoginAttempts { get; set; }

        /// <summary>The account is locked for the Local provider until this time.</summary>
        public DateTime? LockedOutUntil { get; set; }

        public DateTime? LastLoginAt { get; set; }

        /// <summary>The Admins row, when the member has the Admin role.</summary>
        public virtual Admins? Admin { get; set; }

        public virtual ICollection<TripParticipants> TripParticipants { get; set; }
        public virtual ICollection<Permissions> Permissions { get; set; }
        public virtual ICollection<Boats> Boats { get; set; }
    }
}
