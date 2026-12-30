using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;

namespace Dienstplan.Tests.Integration;

public class BenutzerTests : IAsyncLifetime
{
    private readonly TestUmgebung _u = new();
    public Task InitializeAsync() => _u.InitializeAsync();
    public Task DisposeAsync() => _u.DisposeAsync();

    [Fact]
    public async Task EmilieIstDefaultAdminMitDefaultpasswort()
    {
        var svc = _u.Get<BenutzerService>();
        await svc.InitialisiereAsync();
        Assert.True((await svc.AnmeldenAsync("Emilie", "12345678")).Erfolg);
        Assert.True(_u.Get<AktuelleSitzung>().IstAdmin);
        Assert.False((await svc.AnmeldenAsync("Emilie", "falsch")).Erfolg);
    }

    [Fact]
    public async Task AdminKannPlanerAnlegenUndPasswortAendern()
    {
        var svc = _u.Get<BenutzerService>();
        await svc.InitialisiereAsync();
        Assert.True((await svc.AnmeldenAsync("Emilie", "12345678")).Erfolg);

        var r = await svc.SpeichernAsync(new Benutzer
        {
            Benutzername = "Planer1",
            Rolle = BenutzerRolle.Planer,
            Aktiv = true,
        }, "Planer123");
        Assert.True(r.Erfolg);

        svc.Abmelden();
        Assert.False((await svc.AnmeldenAsync("Planer1", "falsch")).Erfolg);
        Assert.True((await svc.AnmeldenAsync("Planer1", "Planer123")).Erfolg);
        Assert.False(_u.Get<AktuelleSitzung>().IstAdmin);

        Assert.False((await svc.SpeichernAsync(new Benutzer
        {
            Benutzername = "DarfNicht",
            Rolle = BenutzerRolle.Admin,
            Aktiv = true,
        }, "Admin1234")).Erfolg);
    }

    [Fact]
    public async Task PasswortWirdPBKDF2GespeichertUndKannGeaendertWerden()
    {
        var svc = _u.Get<BenutzerService>();
        await svc.InitialisiereAsync();
        await svc.AnmeldenAsync("Emilie", "12345678");

        var emilie = (await svc.AlleAsync()).Single(b => b.Benutzername == "Emilie");
        Assert.NotEmpty(emilie.PasswortHash);
        Assert.NotEqual("12345678", emilie.PasswortHash);

        Assert.True((await svc.PasswortAendernAsync(emilie.Id, "Neues1234", "Neues1234")).Erfolg);
        svc.Abmelden();
        Assert.False((await svc.AnmeldenAsync("Emilie", "12345678")).Erfolg);
        Assert.True((await svc.AnmeldenAsync("Emilie", "Neues1234")).Erfolg);
    }

    [Fact]
    public async Task AdminKannAktiveBenutzerLoeschenAberNichtSichSelbst()
    {
        var svc = _u.Get<BenutzerService>();
        await svc.InitialisiereAsync();
        await svc.AnmeldenAsync("Emilie", "12345678");
        var emilie = (await svc.AlleAsync()).Single(b => b.Benutzername == "Emilie");

        Assert.False((await svc.LoeschenAsync(emilie.Id)).Erfolg);
        await svc.SpeichernAsync(new Benutzer
        {
            Benutzername = "Planer2",
            Rolle = BenutzerRolle.Planer,
            Aktiv = true,
        }, "Planer123");
        var planer = (await svc.AlleAsync()).Single(b => b.Benutzername == "Planer2");
        Assert.True((await svc.LoeschenAsync(planer.Id)).Erfolg);
        Assert.DoesNotContain(await svc.AlleAsync(), b => b.Id == planer.Id);
    }
}
