# Ontwikkelen

Dit vraagt de .NET 8-SDK en de submodule: `git submodule update --init`.

## Release en DEV

| | Release | DEV |
|---|---|---|
| Voor | Iedereen | Alleen deze pc |
| Bouwen | Tag pushen, GitHub bouwt | `.\publish-dev.ps1` |
| Overlays erin | De release in `external/vibeRacingOverlays` | De werkmap `..\vibeRacingOverlays\app`, als die er is |
| Instellingen | `%APPDATA%\vibeRacingDashboards` | `%APPDATA%\vibeRacingDashboards-dev` |

Een gewone build (`dotnet run -c Release --project src/vibeRacingDashboards`) is ook een DEV-versie.

## Testen

```powershell
dotnet run -c Release --project tests/vibeRacingDashboards.Tests
```

- Alle dashboards als afbeelding: `vibeRacingDashboards.exe --snapshot MAP`.
- Na een wijziging aan een pagina: `--previews src\vibeRacingDashboards\Previews` maakt de plaatjes van de lijst opnieuw.
- `--data MAP` gebruikt een andere map voor de instellingen, `--demo` begint met een nagemaakte race.
- `--update-feed BESTAND` toont de melding van een nieuwe versie, ook in een DEV-versie. In het bestand: `{ "tag_name": "v2099.1.1", "html_url": "https://github.com/c4seum/vibeRacingDashboards/releases" }`.

## Een release maken

1. Zet de submodule op de release van de overlay die erin moet: `git -C external/vibeRacingOverlays checkout v2026.52.1`. Een versie die geen release is, wordt geweigerd.
2. Vraag het volgende nummer op (jaar.week.versie): `..\vibeRacingOverlays\app\tools\next-version.ps1 -Root .`
3. Zet in `CHANGELOG.md` de kop met dat nummer en de datum onder `## [Unreleased]`.
4. Draai de tests, commit en push.
5. `git tag v2026.52.1` en `git push origin v2026.52.1`. GitHub bouwt de installer en de zip.

Het logo (`assets`, `app.ico`) is getekend met `make-logos.ps1`, samen met die van vibeRacingOverlays en vibeRacingHub.
