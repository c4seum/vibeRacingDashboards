# vibeRacingDashboard

Dashboards voor iRacing op een extra scherm. Elk dashboard heeft een eigen venster of een eigen scherm.

> **Status:** in aanbouw. Alles werkt met een nagemaakte race; het is nog niet tijdens een echte race getest. Er is nog geen installer.

| Dashboard | Wat staat erop |
|---|---|
| **Raceoverzicht** | Stand, duel, brandstof, kaart, sectoren, pedalen, banden en instellingen op één groot scherm |
| **Stand** | Alle klassen met tijden en verschillen, en wie er om je heen rijdt |
| **Strategie** | Brandstof, verbruik per ronde en waar je na een stop terugkomt |
| **Baan en verkeer** | De baan met alle auto's, vlaggen en sneller verkeer |
| **Auto** | Gas en rem, banden, instellingen en sectoren |
| **Rijden** | Klein scherm bij je stuur, wisselt zelf tussen race, kwalificatie en pit |

Auto's staan er met startnummer, positie en klasse, nooit met een naam.

## Starten

Dit vraagt de .NET 8-SDK en de submodule:

```powershell
git submodule update --init
```

```powershell
dotnet run -c Release --project src/vibeRacingDashboard
```

- **Lijst:** open of sluit een dashboard en kies het scherm. De volgende keer komen de dashboards die open stonden vanzelf terug; de lijst staat dan geminimaliseerd in de taakbalk.
- **Sluiten:** sluit je de lijst, dan sluiten alle dashboards.
- **Op een dashboard:** rechtsklik voor het menu, `F11` of dubbelklik voor volledig scherm. Bij Rijden kiezen `0` tot `3` een vaste pagina.
- **Demo:** vink in de lijst de nagemaakte race aan, of start met `-- --demo`.
- **Kaart:** die komt na je eerste schone ronde op een circuit en wordt bewaard.
- **Banden:** iRacing meet slijtage en temperatuur alleen in de pit. Het blok zegt van welke ronde de cijfers zijn.

## Met vibeRacingHub

[vibeRacingHub](https://github.com/c4seum/vibeRacingHub) toont dezelfde lijst op een tabblad, met dezelfde instellingen, en leest iRacing dan één keer uit voor overlays en dashboards samen. Dit programma heeft de Hub niet nodig.

## Testen

```powershell
dotnet run -c Release --project tests/vibeRacingDashboard.Tests
```

Alle dashboards als afbeelding: `vibeRacingDashboard.exe --snapshot MAP`. Met `--data MAP` gebruikt het programma een andere map voor zijn instellingen.

vibeRacingDashboard is een onafhankelijk hobbyproject en hoort niet bij iRacing.
