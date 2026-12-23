# vibeRacingDashboards: notities voor Claude

Dashboards voor iRacing op extra schermen. De gebruiker (c4seum) spreekt **Nederlands**: antwoord in het Nederlands. Het plan en de gemaakte keuzes staan in `vibeRacingHub/docs/plan.md`.

## Opbouw
- `src/vibeRacingDashboards`: programma én bibliotheek.
  - `DashboardModule.cs`: alle dashboards, vensters en instellingen. De enige ingang voor een ander programma (de Hub). `Program.cs` is daar een dun venster omheen.
  - `DashboardList.cs`: de lijst met kaarten. Neemt kleuren en stijlen (`Bg`, `Card`, `PrimaryButton`, ...) van het programma eromheen; los laadt `Program.cs` die van de overlay. De plaatjes komen uit `Previews` (maken met `--previews MAP`).
  - `Pages.cs`: welke dashboards er zijn en hun indeling. `Tiles.cs`: alle tegels met hun instellingen. `Tile.cs`: titel, plaats en tekenen van één tegel.
  - `Parts.cs`: eigen widgets voor wat de overlay niet heeft, gemaakt van dezelfde bouwstenen (`Panels`). `LapLog.cs`: je eigen ronden, alleen in het geheugen.
- `external/vibeRacingOverlays`: submodule met de widgets en de telemetrie. Een DEV-versie gebruikt de werkmap van de overlay (`../vibeRacingOverlays/app`), een release altijd de submodule. In de Hub wijst `OverlaysSource` naar de kopie van de Hub: nooit twee kopieën in één programma.
- **Een tegel is een widget van de overlay.** Zoek daar eerst; maak alleen een eigen deel in `Parts.cs` als het niet bestaat. Stijlen: Klasse en Focus, met de regels uit `WIDGET-STYLE.md` van de overlay.
- Een tegel tekent alleen opnieuw als het beeld verandert. Geef grote tabellen een hoge `Every`. De processor tekent (`SoftwareOnly`), zodat de videokaart voor iRacing blijft.
- Code en commentaar in het Engels. **Teksten op het scherm in het Engels: kort en gewoon, geen reclametaal en niet als een AI** (gebruiker, 23-12-2026).
- Draai na elke wijziging `dotnet run -c Release --project tests/vibeRacingDashboards.Tests` en bekijk `vibeRacingDashboards.exe --snapshot MAP`. Test een echt venster met `--data MAP`, dan blijven de instellingen van de gebruiker onaangeraakt.

## Vaste grenzen
- **Zo min mogelijk FPS-verlies is de belangrijkste eis** (gebruiker, 23-12-2026) en gaat boven uiterlijk en gemak.
- **Werkt altijd zonder Hub** en kent de Hub niet.
- Verbeteringen aan telemetrie of rekenwerk gaan in de repository van de overlay. Bewerk nooit bestanden in de submodule.
- Gebruik `SourceMode.IRacing` buiten de demo: `Auto` levert zonder iRacing een nagemaakte race. De demo staat altijd zichtbaar op het dashboard.
- **Geen namen of customer-ID's** van rijders tonen of bewaren: startnummer, positie en klasse.
- **Track Thirty Two ONE was inspiratie, geen bron.** Hun licentie verbiedt hergebruik van formules, scripts, indelingen en beelden. Open hun bestanden niet en neem niets letterlijk over. Dat geldt ook voor andere apps.

## Repository
- Openbaar sinds 23-12-2026 (gebruiker). Alles wat je commit is voor iedereen te lezen.
- **Release en DEV** (gebruiker, 23-12-2026): anderen installeren de release, de gebruiker rijdt met DEV. Versies zijn `vJAAR.WEEK.VERSIE`. Een release bevat alleen releases. Zie `docs/ontwikkelen.md`.
- Zet elke zichtbare wijziging in `CHANGELOG.md` onder Unreleased (Engels).
- Commits als `c4seum <c4seum@users.noreply.github.com>`, nooit met een persoonlijk e-mailadres. Eén commit per afgeronde wijziging. Push of tag alleen als de gebruiker daarom vraagt.
- Geen persoonsgegevens, geheimen of beelden van andere apps committen.
