namespace LogBook.Core.Enums
{
    public enum LogStatusKoder : int
    {
        UnKnown = 0,
        ForkertPWUSR = 1,
        Udmeldt = 2,
        PWMail = 3,
        PWManglendeMail = 4,
        PWDupletMail = 5,
        NytMedlem = 6,
        StatusSkift = 7,
        NytBillede = 8,
        DataRedigeret = 9,
        OptagelsesAnsogning = 10,
        Indmeldelse = 11,
        StatusMail = 12,
        NyhedsbrevSendt = 13,
        EksternMailSendt = 14,
        EventOprettet = 15,
        EventRedigeret = 16,
        SaunaBookingOprettet = 17,
        SaunaBookingRedigeret = 18,
        SaunaBookingSlettet = 19,
        NyKommentar = 20,
        Backup = 21,
        NyFil = 22,
        FilHentet = 23,
        FilHentningFejlede = 24,
        FilSlettet = 25,
        NyMappe = 26,
        MappeSlettet = 27,
        PasswordReset = 28,
        FacebookLogin = 29,
        MedlemsImportStartet = 30,
        MedlemsImportAfsluttet = 31,
        MedlemsImportFejlede = 32,

        // Admin login events (Docs/Concepts/Authorization.md, section 8).
        LoginSucceeded = 33,
        LoginFailed = 34,
        LoginRejected = 35,
        LoginLockedOut = 36,
        Logout = 37,
        AdminChanged = 38
    }
}
