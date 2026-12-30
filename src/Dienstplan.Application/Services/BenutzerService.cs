using System.Security.Cryptography;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;

namespace Dienstplan.Application.Services;

public sealed class AktuelleSitzung
{
    public Benutzer? AktuellerBenutzer { get; private set; }
    public bool Angemeldet => AktuellerBenutzer is not null;
    public bool IstAdmin => AktuellerBenutzer?.Rolle == BenutzerRolle.Admin;

    public void Setze(Benutzer benutzer) => AktuellerBenutzer = benutzer;
    public void Abmelden() => AktuellerBenutzer = null;
}

public sealed class BenutzerService(IBenutzerRepository repo, AktuelleSitzung sitzung, IZeitgeber uhr)
{
    private const int Iterationen = 150_000;
    private const int SaltBytes = 32;
    private const int HashBytes = 32;

    public async Task InitialisiereAsync(CancellationToken ct = default)
    {
        if ((await repo.GetAllAsync(nurAktive: false, ct)).Count > 0)
            return;
        var (salt, hash) = ErzeugePasswort("12345678");
        await repo.AddAsync(new Benutzer
        {
            Benutzername = "Emilie",
            PasswortSalt = Convert.ToBase64String(salt),
            PasswortHash = Convert.ToBase64String(hash),
            Rolle = BenutzerRolle.Admin,
            Aktiv = true,
            ErstelltAm = uhr.Jetzt,
        }, ct);
    }

    public async Task<ServiceErgebnis> AnmeldenAsync(string benutzername, string passwort, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(benutzername) || string.IsNullOrEmpty(passwort))
            return ServiceErgebnis.Fehler("Benutzername und Passwort sind erforderlich.");

        var benutzer = await repo.GetByNameAsync(benutzername.Trim(), ct);
        if (benutzer is null || !benutzer.Aktiv)
            return ServiceErgebnis.Fehler("Benutzername oder Passwort ist falsch.");

        if (!PruefePasswort(passwort, benutzer))
            return ServiceErgebnis.Fehler("Benutzername oder Passwort ist falsch.");

        sitzung.Setze(benutzer);
        return ServiceErgebnis.Ok($"Angemeldet als {benutzer.Benutzername}.");
    }

    public void Abmelden() => sitzung.Abmelden();

    public async Task<List<Benutzer>> AlleAsync(CancellationToken ct = default) =>
        await repo.GetAllAsync(nurAktive: false, ct);

    public async Task<ServiceErgebnis> SpeichernAsync(Benutzer benutzer, string? neuesPasswort, CancellationToken ct = default)
    {
        if (!sitzung.IstAdmin)
            return ServiceErgebnis.Fehler("Nur Administratoren dürfen Benutzer verwalten.");

        benutzer.Benutzername = benutzer.Benutzername.Trim();
        var fehler = benutzer.Validiere().ToList();
        if (fehler.Count == 0 && await repo.NameExistiertAsync(benutzer.Benutzername, benutzer.Id == 0 ? null : benutzer.Id, ct))
            fehler.Add($"Der Benutzername „{benutzer.Benutzername}“ ist bereits vergeben.");

        if (benutzer.Id == 0)
        {
            if (string.IsNullOrEmpty(neuesPasswort) || neuesPasswort.Length < 8)
                fehler.Add("Das Passwort muss mindestens 8 Zeichen lang sein.");
        }
        else if (neuesPasswort is { Length: > 0 } && neuesPasswort.Length < 8)
        {
            fehler.Add("Das neue Passwort muss mindestens 8 Zeichen lang sein.");
        }

        if (fehler.Count > 0)
            return ServiceErgebnis.Fehler(fehler);

        if (benutzer.Id == 0)
        {
            var (salt, hash) = ErzeugePasswort(neuesPasswort!);
            benutzer.PasswortSalt = Convert.ToBase64String(salt);
            benutzer.PasswortHash = Convert.ToBase64String(hash);
            benutzer.ErstelltAm = uhr.Jetzt;
            await repo.AddAsync(benutzer, ct);
        }
        else
        {
            var alt = await repo.GetAsync(benutzer.Id, ct);
            if (alt is null)
                return ServiceErgebnis.Fehler("Benutzer nicht gefunden.");
            alt.Benutzername = benutzer.Benutzername;
            alt.Rolle = benutzer.Rolle;
            alt.Aktiv = benutzer.Aktiv;
            alt.GeaendertAm = uhr.Jetzt;
            if (!string.IsNullOrEmpty(neuesPasswort))
            {
                var (salt, hash) = ErzeugePasswort(neuesPasswort);
                alt.PasswortSalt = Convert.ToBase64String(salt);
                alt.PasswortHash = Convert.ToBase64String(hash);
            }
            await repo.UpdateAsync(alt, ct);
            if (sitzung.AktuellerBenutzer?.Id == alt.Id)
                sitzung.Setze(alt);
        }
        return ServiceErgebnis.Ok("Benutzer gespeichert.");
    }

    public async Task<ServiceErgebnis> PasswortAendernAsync(int benutzerId, string neuesPasswort, string? neuesPasswortWiederholt = null, CancellationToken ct = default)
    {
        if (neuesPasswort.Length < 8)
            return ServiceErgebnis.Fehler("Das neue Passwort muss mindestens 8 Zeichen lang sein.");
        if (neuesPasswortWiederholt is not null && neuesPasswortWiederholt != neuesPasswort)
            return ServiceErgebnis.Fehler("Die beiden Passwörter stimmen nicht überein.");

        var benutzer = await repo.GetAsync(benutzerId, ct);
        if (benutzer is null)
            return ServiceErgebnis.Fehler("Benutzer nicht gefunden.");

        var (salt, hash) = ErzeugePasswort(neuesPasswort);
        benutzer.PasswortSalt = Convert.ToBase64String(salt);
        benutzer.PasswortHash = Convert.ToBase64String(hash);
        benutzer.GeaendertAm = uhr.Jetzt;
        await repo.UpdateAsync(benutzer, ct);
        if (sitzung.AktuellerBenutzer?.Id == benutzer.Id)
            sitzung.Setze(benutzer);
        return ServiceErgebnis.Ok("Passwort geändert.");
    }

    public async Task<ServiceErgebnis> LoeschenAsync(int id, CancellationToken ct = default)
    {
        if (!sitzung.IstAdmin)
            return ServiceErgebnis.Fehler("Nur Administratoren dürfen Benutzer löschen.");
        if (sitzung.AktuellerBenutzer?.Id == id)
            return ServiceErgebnis.Fehler("Der aktuell angemeldete Benutzer kann nicht gelöscht werden.");
        await repo.DeleteAsync(id, ct);
        return ServiceErgebnis.Ok("Benutzer gelöscht.");
    }

    private (byte[] Salt, byte[] Hash) ErzeugePasswort(string passwort)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        return (salt, HashPasswort(passwort, salt));
    }

    private bool PruefePasswort(string passwort, Benutzer benutzer)
    {
        try
        {
            var salt = Convert.FromBase64String(benutzer.PasswortSalt);
            var gespeicherterHash = Convert.FromBase64String(benutzer.PasswortHash);
            var pruefHash = HashPasswort(passwort, salt);
            return CryptographicOperations.FixedTimeEquals(pruefHash, gespeicherterHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] HashPasswort(string passwort, byte[] salt)
    {
        return Rfc2898DeriveBytes.Pbkdf2(passwort, salt, Iterationen, HashAlgorithmName.SHA256, HashBytes);
    }
}
