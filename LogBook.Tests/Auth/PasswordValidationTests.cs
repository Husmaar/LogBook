#nullable enable
using LogBook.Core.Data;
using LogBook.Core.Validation;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>Docs/Concepts/Authorization.md, section 5.1.1.</summary>
    public sealed class PasswordValidationTests
    {
        private static readonly Rowers Peter = new()
        {
            FirstName = "Peter", LastName = "Jensen", Username = "pjensen", Email = "peter.jensen@example.dk",
        };

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("short")]
        [InlineData("elevenchars")]
        public void TooShort(string? password) =>
            Assert.Equal(PasswordValidation.PasswordTooShort, PasswordValidation.Validate(password, Peter, "Amager Ro- og Kajakklub"));

        [Theory]
        [InlineData("xxPETERxxxxxxx")]
        [InlineData("jensen-is-the-best")]
        [InlineData("my-pjensen-login")]
        [InlineData("kajakklub-forever")]
        [InlineData("amager2026rowing")]
        public void ContainsNameOrClub(string password) =>
            Assert.Equal(PasswordValidation.PasswordContainsName, PasswordValidation.Validate(password, Peter, "Amager Ro- og Kajakklub"));

        [Theory]
        [InlineData("correct horse battery")]
        [InlineData("twelve chars")]
        [InlineData("og-ro-is-fine-short-words-are-skipped")]
        public void Acceptable(string password) =>
            Assert.Null(PasswordValidation.Validate(password, Peter, "Amager Ro- og Kajakklub"));
    }
}
