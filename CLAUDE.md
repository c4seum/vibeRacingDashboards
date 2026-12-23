# vibeRacingDashboard: notities voor Claude

Dashboards voor iRacing op extra schermen. De gebruiker (c4seum) spreekt **Nederlands**: antwoord in het Nederlands. Het plan en de gemaakte keuzes staan in `vibeRacingHub/docs/plan.md`.

## Opbouw
- `src/vibeRacingDashboard`: programma én bibliotheek.
  - `DashboardModule.cs`: alle dashboards, vensters en instellingen. De enige ingang voor een ander programma (de Hub). `Program.cs` is daar een dun venster omheen.
  - `DashboardList.cs`: de lijst met kaarten. Neemt kleuren en stijlen (`Bg`, `Card`, `Fg`, ...) van het programma eromheen; `Look.xaml` levert ze als het los draait.
  - `Pages.cs`: welke dashboards er zijn en hun indeling. `Blocks*.cs`: de blokken. `Theme.cs`: alle kleuren van de dashboards.
- `external/vibeRacingOverlays`: submodule met de telemetrie (`vibeRacingOverlays.Data`). In de Hub wijst `OverlaysSource` naar de kopie van de Hub: nooit twee kopieën in één programma.
- Een blok leest zijn waarden in `Read` en tekent alleen opnieuw als die veranderen. Rond waarden af op wat je ziet, en geef grote tabellen een hoge `Every`.
- Code en commentaar in het Engels, teksten op het scherm in het Nederlands.
- Draai na elke wijziging `dotnet run -c Release --project tests/vibeRacingDashboard.Tests` en bekijk `vibeRacingDashboard.exe --snapshot MAP`. Test een echt venster met `--data MAP`, dan blijven de instellingen van de gebruiker onaangeraakt.

## Vaste grenzen
- **Zo min mogelijk FPS-verlies is de belangrijkste eis** (gebruiker, 23-12-2026) en gaat boven uiterlijk en gemak.
- **Werkt altijd zonder Hub** en kent de Hub niet.
- Verbeteringen aan telemetrie of rekenwerk gaan in de repository van de overlay. Bewerk nooit bestanden in de submodule.
- Gebruik `SourceMode.IRacing` buiten de demo: `Auto` levert zonder iRacing een nagemaakte race. De demo staat altijd zichtbaar op het dashboard.
- **Geen namen of customer-ID's** van rijders tonen of bewaren: startnummer, positie en klasse.
- **Track Thirty Two ONE was inspiratie, geen bron.** Hun licentie verbiedt hergebruik van formules, scripts, indelingen en beelden. Open hun bestanden niet en neem niets letterlijk over. Dat geldt ook voor andere apps.
- Neutrale kleuren tot de nieuwe stijl van vibeRacingOverlays er is.

## Repository
- Privé. Publiek maken beslist alleen de gebruiker.
- Commits als `c4seum <c4seum@users.noreply.github.com>`, nooit met een persoonlijk e-mailadres. Eén commit per afgeronde wijziging. Push of tag alleen als de gebruiker daarom vraagt.
- Geen persoonsgegevens, geheimen of beelden van andere apps committen.
