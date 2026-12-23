# vibeRacingDashboard

Dashboards voor iRacing op een extra scherm. Elk dashboard heeft een eigen venster of een eigen scherm.

> **Status:** in aanbouw. Alles werkt met een nagemaakte race; het is nog niet tijdens een echte race getest. Er is nog geen installer.

| Dashboard | Wat staat erop |
|---|---|
| **Overview** | Stand per klasse, relative, kaart, brandstof, de auto voor en achter je, weer, banden en pedalen |
| **Standings** | Alle klassen met licentie, iRating, tijden, banden en pitstops, plus tempo en snelste ronden van je klasse |
| **Strategy** | Brandstof, verbruik per ronde, waar je na een stop terugkomt, tempo van je klasse en je eigen ronden |
| **Track** | Grote kaart, relative, radar, verkeer, vlaggen en bochtsnelheden |
| **Car** | Versnelling, snelheid, pedalen, delta, sectoren, banden, bochten en rondetijden |
| **Driving** | Klein scherm bij je stuur, wisselt zelf tussen race, kwalificatie en pit |

De teksten op de dashboards zijn Engels. De tegels zijn de widgets van vibeRacingOverlays, in de stijl **Klasse** of **Focus**; je kiest de stijl in de lijst. Auto's staan er met startnummer, positie, klasse en merk, nooit met een naam.

![Overview met de nagemaakte race](src/vibeRacingDashboard/Previews/overview.png)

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
- **Op een dashboard:** rechtsklik voor het menu, `F11` of dubbelklik voor volledig scherm. Bij Driving kiezen `0` tot `3` een vaste pagina.
- **Demo:** zet in de lijst `Demo race` aan, of start met `-- --demo`.
- **Kaart:** die komt na je eerste schone ronde op een circuit en wordt bewaard.
- **Banden:** iRacing meet slijtage en temperatuur alleen in de pit. De tegel zegt van welke ronde de cijfers zijn.

## Met vibeRacingHub

[vibeRacingHub](https://github.com/c4seum/vibeRacingHub) toont dezelfde lijst op een tabblad, met dezelfde instellingen, en leest iRacing dan één keer uit voor overlays en dashboards samen. Dit programma heeft de Hub niet nodig.

## Testen

```powershell
dotnet run -c Release --project tests/vibeRacingDashboard.Tests
```

Alle dashboards als afbeelding: `vibeRacingDashboard.exe --snapshot MAP`. Na een wijziging aan een pagina: `--previews src\vibeRacingDashboard\Previews` maakt de plaatjes van de lijst opnieuw. Met `--data MAP` gebruikt het programma een andere map voor zijn instellingen.

vibeRacingDashboard is een onafhankelijk hobbyproject en hoort niet bij iRacing.
